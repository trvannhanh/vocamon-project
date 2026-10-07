using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.IntegrationTests.Services;

[Trait("Suite", "M02CrossFunctional")]
public sealed class VocabularyLifecycleServiceTests
{
    [Fact]
    public async Task ReplaceInSet_DeduplicatesMembershipWithoutArchivingSource()
    {
        await using var fixture = await LifecycleFixture.CreateAsync();

        var result = await fixture.Service.ReplaceInSetAsync(
            fixture.Source.Id, 8103, 99,
            new ReplaceVocabularyInSetDto(Guid.NewGuid(), 1, fixture.Target.Id));

        result.Action.Should().Be("REPLACE_IN_SET");
        (await fixture.Context.SetVocabularies.CountAsync()).Should().Be(1);
        (await fixture.Context.SetVocabularies.SingleAsync()).VocabularyId.Should().Be(fixture.Target.Id);
        var source = await fixture.Context.Vocabularies.SingleAsync(v => v.Id == fixture.Source.Id);
        source.RetirementStatus.Should().Be(VocabularyRetirementStatus.Active);
        source.LifecycleVersion.Should().Be(2);
    }

    [Fact]
    public async Task Restore_AfterDeprecation_ClearsReplacementPointer()
    {
        await using var fixture = await LifecycleFixture.CreateAsync();
        await fixture.Service.DeprecateAsync(fixture.Source.Id, 99,
            new VocabularyLifecycleMutationDto(Guid.NewGuid(), 1, fixture.Target.Id));

        var result = await fixture.Service.RestoreAsync(fixture.Source.Id, 99,
            new VocabularyLifecycleMutationDto(Guid.NewGuid(), 2));

        result.Action.Should().Be("RESTORE");
        var source = await fixture.Context.Vocabularies.SingleAsync(v => v.Id == fixture.Source.Id);
        source.RetirementStatus.Should().Be(VocabularyRetirementStatus.Active);
        source.ReplacementVocabularyId.Should().BeNull();
        source.RetiredAtUtc.Should().BeNull();
        source.LifecycleVersion.Should().Be(3);
        (await fixture.Context.VocabularyLifecycleOperations.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task ScanImpact_ActiveBattle_IsBlockingAndMutationLeavesSourceUntouched()
    {
        await using var fixture = await LifecycleFixture.CreateAsync();
        fixture.Context.BattleSessions.Add(new BattleSession
        {
            Id = 8110,
            ChallengerUserId = 8104
        });
        await fixture.Context.SaveChangesAsync();

        var impact = await fixture.Service.ScanImpactAsync(fixture.Source.Id);
        var action = () => fixture.Service.MergeAsync(fixture.Source.Id, 99,
            new VocabularyLifecycleMutationDto(Guid.NewGuid(), 1, fixture.Target.Id));

        impact.ActiveBattleCount.Should().Be(1);
        impact.Classification.Should().Be(VocabularyLifecyclePolicy.Blocked);
        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage(VocabularyLifecyclePolicy.Blocked);
        fixture.Context.ChangeTracker.Clear();
        var source = await fixture.Context.Vocabularies.SingleAsync(v => v.Id == fixture.Source.Id);
        source.RetirementStatus.Should().Be(VocabularyRetirementStatus.Active);
        source.LifecycleVersion.Should().Be(1);
        (await fixture.Context.VocabularyLifecycleOperations.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Merge_WithStaleExpectedVersion_IsRejectedWithoutWritingAudit()
    {
        await using var fixture = await LifecycleFixture.CreateAsync();

        var action = () => fixture.Service.MergeAsync(fixture.Source.Id, 99,
            new VocabularyLifecycleMutationDto(Guid.NewGuid(), 0, fixture.Target.Id));

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("VOCABULARY_LIFECYCLE_VERSION_CONFLICT");
        fixture.Context.ChangeTracker.Clear();
        var source = await fixture.Context.Vocabularies.SingleAsync(v => v.Id == fixture.Source.Id);
        source.RetirementStatus.Should().Be(VocabularyRetirementStatus.Active);
        (await fixture.Context.VocabularyLifecycleOperations.CountAsync()).Should().Be(0);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task ScanImpact_UsesPinnedRoundVocabularyReferences(bool usesSource, int expectedCount)
    {
        await using var fixture = await LifecycleFixture.CreateAsync();
        fixture.Context.BattleSessions.Add(new BattleSession
        {
            Id = 8110, ChallengerUserId = 8104,
            Rounds = [new BattleRound
            {
                RoundIndex = 0,
                VocabularyId = usesSource ? fixture.Source.Id : fixture.Target.Id
            }]
        });
        await fixture.Context.SaveChangesAsync();

        var impact = await fixture.Service.ScanImpactAsync(fixture.Source.Id);
        impact.ActiveBattleCount.Should().Be(expectedCount);
    }

    [Fact]
    public async Task Deprecate_TargetBelowQualityGate_IsRejected()
    {
        await using var fixture = await LifecycleFixture.CreateAsync();
        fixture.Target.QualityScore = 79m;
        await fixture.Context.SaveChangesAsync();

        var action = () => fixture.Service.DeprecateAsync(fixture.Source.Id, 99,
            new VocabularyLifecycleMutationDto(Guid.NewGuid(), 1, fixture.Target.Id));

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("SUBSTANDARD_REPLACEMENT_HEADWORD");
        fixture.Context.ChangeTracker.Clear();
        var source = await fixture.Context.Vocabularies.SingleAsync(v => v.Id == fixture.Source.Id);
        source.RetirementStatus.Should().Be(VocabularyRetirementStatus.Active);
        (await fixture.Context.VocabularyLifecycleOperations.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Merge_IsAtomic_PreservesHistoryAndDeduplicatesProgressAndMembership()
    {
        await using var fixture = await LifecycleFixture.CreateAsync();
        var source = fixture.Source;
        var target = fixture.Target;
        var operationId = Guid.NewGuid();
        var expectedVersion = source.LifecycleVersion;

        var result = await fixture.Service.MergeAsync(source.Id, 99,
            new VocabularyLifecycleMutationDto(operationId, expectedVersion, target.Id));
        var replay = await fixture.Service.MergeAsync(source.Id, 99,
            new VocabularyLifecycleMutationDto(operationId, expectedVersion, target.Id));

        result.Replayed.Should().BeFalse();
        replay.Replayed.Should().BeTrue();
        (await fixture.Context.SetVocabularies.CountAsync()).Should().Be(1);
        (await fixture.Context.SetVocabularies.SingleAsync()).VocabularyId.Should().Be(target.Id);
        var progress = await fixture.Context.UserVocabularyProgresses.SingleAsync();
        progress.VocabularyId.Should().Be(target.Id);
        progress.CorrectAttempt.Should().Be(7);
        progress.TotalAttempt.Should().Be(10);
        progress.NextReviewTime.Should().Be(fixture.EarlierReview);
        (await fixture.Context.SessionVocabularies.SingleAsync()).VocabularyId.Should().Be(source.Id,
            "session history is immutable and keeps the original vocabulary reference");
        var archived = await fixture.Context.Vocabularies.SingleAsync(v => v.Id == source.Id);
        archived.RetirementStatus.Should().Be(VocabularyRetirementStatus.Archived);
        archived.ReplacementVocabularyId.Should().Be(target.Id);
        (await fixture.Context.VocabularyVariants.SingleAsync()).VocabularyId.Should().Be(target.Id);
        (await fixture.Context.VocabularyLifecycleOperations.CountAsync()).Should().Be(1);
        fixture.Cache.RemovedKeys.Should().Equal(
            "lesson_payload:8103",
            "lesson_payload:8103");
    }

    [Fact]
    public async Task SameOperationId_WithDifferentPayload_IsRejected()
    {
        await using var fixture = await LifecycleFixture.CreateAsync();
        var operationId = Guid.NewGuid();
        await fixture.Service.DeprecateAsync(fixture.Source.Id, 99,
            new VocabularyLifecycleMutationDto(operationId, 1, fixture.Target.Id));

        var action = () => fixture.Service.DeprecateAsync(fixture.Source.Id, 99,
            new VocabularyLifecycleMutationDto(operationId, 2, fixture.Target.Id));

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("IDEMPOTENCY_CONFLICT");
    }

    [Fact]
    public async Task SameOperationId_FromDifferentActor_IsRejected()
    {
        await using var fixture = await LifecycleFixture.CreateAsync();
        var operationId = Guid.NewGuid();
        var request = new VocabularyLifecycleMutationDto(operationId, 1, fixture.Target.Id);
        await fixture.Service.DeprecateAsync(fixture.Source.Id, 99, request);

        var action = () => fixture.Service.DeprecateAsync(fixture.Source.Id, 100, request);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("IDEMPOTENCY_CONFLICT");
    }

    private sealed class LifecycleFixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        public WordSoulDbContext Context { get; }
        public VocabularyLifecycleService Service { get; }
        public RecordingDistributedCache Cache { get; }
        public Vocabulary Source { get; }
        public Vocabulary Target { get; }
        public DateTime EarlierReview { get; }

        private LifecycleFixture(
            SqliteConnection connection, WordSoulDbContext context,
            VocabularyLifecycleService service, RecordingDistributedCache cache, Vocabulary source,
            Vocabulary target, DateTime earlierReview)
        {
            _connection = connection;
            Context = context;
            Service = service;
            Cache = cache;
            Source = source;
            Target = target;
            EarlierReview = earlierReview;
        }

        public static async Task<LifecycleFixture> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var context = new WordSoulDbContext(new DbContextOptionsBuilder<WordSoulDbContext>()
                .UseSqlite(connection).Options);
            await context.Database.EnsureCreatedAsync();

            var source = new Vocabulary { Id = 8101, Word = "colour", CEFRLevel = CEFRLevel.A2 };
            var target = new Vocabulary
            {
                Id = 8102,
                Word = "color",
                CEFRLevel = CEFRLevel.B1,
                PublicationStatus = VocabularyPublicationStatus.Published,
                QualityScore = 95m,
                RightsCleared = true
            };
            var set = new VocabularySet { Id = 8103, Title = "Lifecycle test" };
            var user = new User { Id = 8104, Email = "lifecycle@example.test" };
            context.AddRange(source, target, set, user);
            context.SetVocabularies.AddRange(
                new SetVocabulary { VocabularySetId = set.Id, VocabularyId = source.Id, Order = 2 },
                new SetVocabulary { VocabularySetId = set.Id, VocabularyId = target.Id, Order = 1 });
            var earlier = DateTime.UtcNow.AddDays(1);
            context.UserVocabularyProgresses.AddRange(
                new UserVocabularyProgress
                {
                    UserId = user.Id, VocabularyId = source.Id,
                    CorrectAttempt = 3, TotalAttempt = 5, NextReviewTime = earlier
                },
                new UserVocabularyProgress
                {
                    UserId = user.Id, VocabularyId = target.Id,
                    CorrectAttempt = 4, TotalAttempt = 5, NextReviewTime = earlier.AddDays(3)
                });
            var session = new LearningSession { Id = 8105, UserId = user.Id, IsCompleted = true };
            context.LearningSessions.Add(session);
            context.SessionVocabularies.Add(new SessionVocabulary
            {
                LearningSessionId = session.Id,
                VocabularyId = source.Id
            });
            await context.SaveChangesAsync();

            var cache = new RecordingDistributedCache();
            return new LifecycleFixture(connection, context,
                new VocabularyLifecycleService(context, cache), cache, source, target, earlier);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    private sealed class RecordingDistributedCache : IDistributedCache
    {
        public List<string> RemovedKeys { get; } = [];

        public byte[]? Get(string key) => null;
        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromResult<byte[]?>(null);
        public void Refresh(string key) { }
        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;
        public void Remove(string key) => RemovedKeys.Add(key);
        public Task RemoveAsync(string key, CancellationToken token = default)
        {
            RemovedKeys.Add(key);
            return Task.CompletedTask;
        }
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) { }
        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) => Task.CompletedTask;
    }
}
