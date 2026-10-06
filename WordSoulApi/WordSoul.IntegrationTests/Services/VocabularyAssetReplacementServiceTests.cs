using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Models;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.IntegrationTests.Services;

[Trait("Suite", "M02CrossFunctional")]
public sealed class VocabularyAssetReplacementServiceTests
{
    [Fact]
    public async Task FirstReplacement_CreatesBaselineAndNewRevision_PinsSessionAndUpdatesReferences()
    {
        await using var fixture = await Fixture.CreateAsync(withOldManagedAsset: true);
        var request = fixture.Request(LearningAssetKind.Audio);

        var result = await fixture.Service.ReplaceAsync(fixture.Vocabulary.Id, 99, request);

        result.Replayed.Should().BeFalse();
        result.RevisionVersion.Should().Be(2);
        result.QualityScore.Should().Be(50m, "replacing existing audio must not inflate quality");
        (await fixture.Context.VocabularyRevisions.OrderBy(item => item.Version).ToListAsync())
            .Select(item => item.Version).Should().Equal(1, 2);
        var latestRevision = await fixture.Context.VocabularyRevisions
            .OrderByDescending(item => item.Version).FirstAsync();
        latestRevision.Digest.Should().Be(
            VocabularyContentSnapshot.Deserialize(latestRevision.SnapshotJson)!.Digest());
        var sessionVocabulary = await fixture.Context.SessionVocabularies.SingleAsync();
        sessionVocabulary.ContentSnapshotJson.Should().Contain("old-audio.mp3");
        sessionVocabulary.ContentSnapshotJson.Should().NotContain("new-audio.mp3");
        var assets = await fixture.Context.LearningAssets.OrderBy(item => item.Uri).ToListAsync();
        assets.Single(item => item.Uri.Contains("old-audio")).ActiveReferenceCount.Should().Be(0);
        assets.Single(item => item.Uri.Contains("new-audio")).ActiveReferenceCount.Should().Be(1);
        fixture.Cache.RemovedKeys.Should().Contain([
            $"wordsoul:vocab:{fixture.Vocabulary.Id}",
            $"lesson_payload:{fixture.Set.Id}"]);
        (await fixture.Context.ActivityLogs.SingleAsync()).Action
            .Should().Be("ACT-M11-02-REPLACE");
        (await fixture.Context.VocabularyAssetReplacementAudits.SingleAsync()).EventCode
            .Should().Be("ACT-M11-02-REPLACE");
    }

    [Fact]
    public async Task AddingPreviouslyMissingAudio_IncreasesQualityOnce()
    {
        await using var fixture = await Fixture.CreateAsync();

        var result = await fixture.Service.ReplaceAsync(
            fixture.Vocabulary.Id, 99, fixture.Request(LearningAssetKind.Audio));

        result.QualityScore.Should().Be(75m);
    }

    [Fact]
    public async Task ExistingAssetWithInvalidReferenceCount_FailsClosed()
    {
        await using var fixture = await Fixture.CreateAsync(withOldManagedAsset: true);
        var oldAsset = await fixture.Context.LearningAssets
            .SingleAsync(item => item.Id == fixture.Vocabulary.PronunciationAssetId);
        oldAsset.ActiveReferenceCount = 0;
        await fixture.Context.SaveChangesAsync();

        var action = () => fixture.Service.ReplaceAsync(
            fixture.Vocabulary.Id, 99, fixture.Request(LearningAssetKind.Audio));

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("ASSET_REFERENCE_COUNT_INVALID");
    }

    [Fact]
    public async Task ExactReplay_DoesNotCreateAnotherRevisionOrIncrementReference()
    {
        await using var fixture = await Fixture.CreateAsync();
        var request = fixture.Request(LearningAssetKind.Image);
        await fixture.Service.ReplaceAsync(fixture.Vocabulary.Id, 99, request);

        var replay = await fixture.Service.ReplaceAsync(fixture.Vocabulary.Id, 99, request);

        replay.Replayed.Should().BeTrue();
        (await fixture.Context.VocabularyRevisions.CountAsync()).Should().Be(2);
        (await fixture.Context.LearningAssets.SingleAsync(asset => asset.Id == request.NewAssetId))
            .ActiveReferenceCount.Should().Be(1);
        (await fixture.Context.VocabularyAssetReplacementOperations.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task SameOperationId_WithChangedPayload_IsRejected()
    {
        await using var fixture = await Fixture.CreateAsync();
        var request = fixture.Request(LearningAssetKind.Image);
        await fixture.Service.ReplaceAsync(fixture.Vocabulary.Id, 99, request);
        var changed = request with { ExpectedRevisionVersion = 2 };

        var action = () => fixture.Service.ReplaceAsync(fixture.Vocabulary.Id, 99, changed);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("IDEMPOTENCY_CONFLICT");
    }

    [Fact]
    public async Task MissingRights_IsRejectedWithoutMutation()
    {
        await using var fixture = await Fixture.CreateAsync();
        fixture.ImageAsset.RightsCleared = false;
        await fixture.Context.SaveChangesAsync();
        var request = fixture.Request(LearningAssetKind.Image);

        var action = () => fixture.Service.ReplaceAsync(fixture.Vocabulary.Id, 99, request);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("ASSET_RIGHTS_NOT_CLEARED");
        (await fixture.Context.VocabularyRevisions.CountAsync()).Should().Be(0);
        (await fixture.Context.VocabularyAssetReplacementOperations.CountAsync()).Should().Be(0);
        (await fixture.Context.VocabularyAssetReplacementAudits.SingleAsync()).EventCode
            .Should().Be("ACT-M11-02-REJECT_RIGHTS");
    }

    [Fact]
    public async Task MimeTypeForWrongAssetKind_IsRejected()
    {
        await using var fixture = await Fixture.CreateAsync();
        fixture.ImageAsset.MimeType = "audio/mpeg";
        await fixture.Context.SaveChangesAsync();
        var request = fixture.Request(LearningAssetKind.Image);

        var action = () => fixture.Service.ReplaceAsync(fixture.Vocabulary.Id, 99, request);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("ASSET_MIME_TYPE_MISMATCH");
        (await fixture.Context.VocabularyAssetReplacementAudits.SingleAsync()).EventCode
            .Should().Be("ACT-M11-02-REJECT_MIME");
    }

    [Fact]
    public async Task DraftReplacement_UpdatesDirectlyWithoutVocabularyRevision()
    {
        await using var fixture = await Fixture.CreateAsync(
            publicationStatus: VocabularyPublicationStatus.Draft);

        var result = await fixture.Service.ReplaceAsync(
            fixture.Vocabulary.Id, 99, fixture.Request(LearningAssetKind.Image));

        result.RevisionVersion.Should().Be(1);
        (await fixture.Context.VocabularyRevisions.CountAsync()).Should().Be(0);
        fixture.Vocabulary.ImageUrl.Should().Be(fixture.ImageAsset.Uri);
    }

    [Fact]
    public async Task RecalledVocabulary_IsNotMutable()
    {
        await using var fixture = await Fixture.CreateAsync(
            publicationStatus: VocabularyPublicationStatus.Recalled);

        var action = () => fixture.Service.ReplaceAsync(
            fixture.Vocabulary.Id, 99, fixture.Request(LearningAssetKind.Image));

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("VOCABULARY_ASSET_REPLACEMENT_NOT_ALLOWED");
    }

    [Fact]
    public async Task UndefinedAssetKind_IsRejected()
    {
        await using var fixture = await Fixture.CreateAsync();
        var request = new ReplaceVocabularyAssetDto(
            Guid.NewGuid(), 0, (LearningAssetKind)99, fixture.ImageAsset.Id);

        var action = () => fixture.Service.ReplaceAsync(fixture.Vocabulary.Id, 99, request);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("INVALID_ASSET_KIND");
    }

    [Fact]
    public async Task StaleRevision_IsRejectedWithoutWritingAudit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var request = fixture.Request(LearningAssetKind.Image) with { ExpectedRevisionVersion = 4 };

        var action = () => fixture.Service.ReplaceAsync(fixture.Vocabulary.Id, 99, request);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("VOCABULARY_ASSET_VERSION_CONFLICT");
        (await fixture.Context.VocabularyAssetReplacementOperations.CountAsync()).Should().Be(0);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly SqliteConnection connection;
        public WordSoulDbContext Context { get; }
        public VocabularyAssetReplacementService Service { get; }
        public RecordingCache Cache { get; }
        public Vocabulary Vocabulary { get; }
        public VocabularySet Set { get; }
        public LearningAsset AudioAsset { get; }
        public LearningAsset ImageAsset { get; }

        private Fixture(SqliteConnection connection, WordSoulDbContext context,
            VocabularyAssetReplacementService service, RecordingCache cache,
            Vocabulary vocabulary, VocabularySet set,
            LearningAsset audioAsset, LearningAsset imageAsset)
        {
            this.connection = connection;
            Context = context;
            Service = service;
            Cache = cache;
            Vocabulary = vocabulary;
            Set = set;
            AudioAsset = audioAsset;
            ImageAsset = imageAsset;
        }

        public static async Task<Fixture> CreateAsync(
            bool withOldManagedAsset = false,
            VocabularyPublicationStatus publicationStatus = VocabularyPublicationStatus.Published)
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var context = new WordSoulDbContext(new DbContextOptionsBuilder<WordSoulDbContext>()
                .UseSqlite(connection).Options);
            await context.Database.EnsureCreatedAsync();

            var oldId = withOldManagedAsset ? Guid.NewGuid() : (Guid?)null;
            var vocabulary = new Vocabulary
            {
                Id = 9201,
                Word = "durable",
                Meaning = "able to last",
                PronunciationUrl = withOldManagedAsset ? "https://assets.example/old-audio.mp3" : null,
                PronunciationAssetId = oldId,
                PublicationStatus = publicationStatus,
                QualityScore = 50m,
                RightsCleared = true
            };
            var set = new VocabularySet { Id = 9202, Title = "Asset lifecycle" };
            var user = new User { Id = 9203, Email = "asset@example.test" };
            var admin = new User { Id = 99, Email = "asset-admin@example.test", Role = UserRole.Admin };
            var session = new LearningSession { Id = 9204, UserId = user.Id, IsCompleted = false };
            context.AddRange(vocabulary, set, user, admin, session);
            context.SetVocabularies.Add(new SetVocabulary
            {
                VocabularyId = vocabulary.Id, VocabularySetId = set.Id
            });
            context.SessionVocabularies.Add(new SessionVocabulary
            {
                LearningSessionId = session.Id, VocabularyId = vocabulary.Id
            });
            var audioAsset = new LearningAsset
            {
                Id = Guid.NewGuid(), Kind = LearningAssetKind.Audio,
                Uri = "https://assets.example/new-audio.mp3",
                Sha256 = new string('b', 64), MimeType = "audio/mpeg",
                RightsCleared = true, LicenseType = "CC-BY-4.0",
                Attribution = "WordSoul test fixture"
            };
            var imageAsset = new LearningAsset
            {
                Id = Guid.NewGuid(), Kind = LearningAssetKind.Image,
                Uri = "https://assets.example/new-image.webp",
                Sha256 = new string('c', 64), MimeType = "image/webp",
                RightsCleared = true, LicenseType = "CC-BY-4.0",
                Attribution = "WordSoul test fixture"
            };
            context.LearningAssets.AddRange(audioAsset, imageAsset);
            if (oldId.HasValue)
                context.LearningAssets.Add(new LearningAsset
                {
                    Id = oldId.Value,
                    Kind = LearningAssetKind.Audio,
                    Uri = vocabulary.PronunciationUrl!,
                    Sha256 = new string('a', 64),
                    MimeType = "audio/mpeg",
                    RightsCleared = true,
                    LicenseType = "CC-BY-4.0",
                    ActiveReferenceCount = 1
                });
            await context.SaveChangesAsync();
            var cache = new RecordingCache();
            return new Fixture(connection, context,
                new VocabularyAssetReplacementService(context, cache), cache, vocabulary, set,
                audioAsset, imageAsset);
        }

        public ReplaceVocabularyAssetDto Request(LearningAssetKind kind) => new(
            Guid.NewGuid(),
            Vocabulary.AssetRevisionVersion,
            kind,
            kind == LearningAssetKind.Audio ? AudioAsset.Id : ImageAsset.Id);

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    private sealed class RecordingCache : IDistributedCache
    {
        public List<string> RemovedKeys { get; } = [];
        public byte[]? Get(string key) => null;
        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromResult<byte[]?>(null);
        public void Refresh(string key) { }
        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;
        public void Remove(string key) => RemovedKeys.Add(key);
        public Task RemoveAsync(string key, CancellationToken token = default)
        { RemovedKeys.Add(key); return Task.CompletedTask; }
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) { }
        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) => Task.CompletedTask;
    }
}
