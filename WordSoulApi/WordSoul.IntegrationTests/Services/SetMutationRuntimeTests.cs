using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using WordSoul.Application.Models;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Persistence.Repositories;
using WordSoul.Infrastructure.Services;

namespace WordSoul.IntegrationTests.Services;

[Trait("Suite", "M02CrossFunctional")]
public sealed class SetMutationRuntimeTests
{
    [Fact]
    public async Task OverrideMutation_PinsLegacyEffectiveContentAndPreservesOrderAndSrs()
    {
        await using var f = await Fixture.CreateAsync();
        var link = await f.Db.SetVocabularies.SingleAsync();
        link.OverrideMeaning = "new override";
        link.Order = 20;
        await f.Db.SaveChangesAsync();
        f.Db.ChangeTracker.Clear();

        var item = await f.Db.SessionVocabularies.SingleAsync();
        var snapshot = VocabularyContentSnapshot.Deserialize(item.ContentSnapshotJson)!;
        snapshot.Meaning.Should().Be("old override");
        snapshot.Validate(item.VocabularyId, item.ContentRevisionDigest);
        item.Order.Should().Be(3);
        (await f.Db.UserVocabularyProgresses.SingleAsync()).NextReviewTime.Should().Be(f.Due);
        (await f.Db.SetMutationOutboxMessages.SingleAsync()).MutationType.Should().Be("ITEM_UPDATED");
        (await f.Db.VocabularySets.SingleAsync()).ContentVersion.Should().Be(1);
        f.Cache.Removed.Should().ContainSingle().Which.Should().Be("lesson_payload:2");

        var pinned = item.ContentSnapshotJson;
        (await f.Db.SetVocabularies.SingleAsync()).OverrideMeaning = "third meaning";
        await f.Db.SaveChangesAsync();
        (await f.Db.SessionVocabularies.SingleAsync()).ContentSnapshotJson.Should().Be(pinned);
        (await f.Db.VocabularySets.SingleAsync()).ContentVersion.Should().Be(2);
    }

    [Fact]
    public async Task OuterTransactionRollback_DiscardsMutationPinAndOutboxWithoutCacheEviction()
    {
        await using var f = await Fixture.CreateAsync();
        await using (var transaction = await f.Db.Database.BeginTransactionAsync())
        {
            (await f.Db.SetVocabularies.SingleAsync()).OverrideMeaning = "rolled back";
            await f.Db.SaveChangesAsync();
            f.Cache.Removed.Should().BeEmpty();
            await transaction.RollbackAsync();
        }
        f.Db.ChangeTracker.Clear();
        (await f.Db.SetMutationOutboxMessages.CountAsync()).Should().Be(0);
        (await f.Db.SessionVocabularies.SingleAsync()).ContentSnapshotJson.Should().BeNull();
        (await f.Db.VocabularySets.SingleAsync()).ContentVersion.Should().Be(0);
        (await f.Db.SetVocabularies.SingleAsync()).OverrideMeaning.Should().Be("old override");
    }

    [Fact]
    public async Task DatabaseFailure_RollsBackSnapshotAndEventAlongWithMutation()
    {
        await using var f = await Fixture.CreateAsync();
        (await f.Db.SetVocabularies.SingleAsync()).OverrideMeaning = "must not persist";
        f.Db.UserVocabularyProgresses.Add(new() { UserId = 999, VocabularyId = 1 });
        var action = () => f.Db.SaveChangesAsync();
        await action.Should().ThrowAsync<DbUpdateException>();
        (await f.Db.SetMutationOutboxMessages.CountAsync()).Should().Be(0);
        (await f.Db.SessionVocabularies.SingleAsync()).ContentSnapshotJson.Should().BeNull();
        (await f.Db.VocabularySets.SingleAsync()).ContentVersion.Should().Be(0);
        f.Cache.Removed.Should().BeEmpty();
    }

    [Fact]
    public async Task CanonicalMutation_PinsGlobalLegacyReviewWithoutAnySetMembership()
    {
        await using var f = await Fixture.CreateAsync();
        f.Db.SessionVocabularies.RemoveRange(await f.Db.SessionVocabularies.ToListAsync());
        f.Db.SetVocabularies.RemoveRange(await f.Db.SetVocabularies.ToListAsync());
        await f.Db.SaveChangesAsync();
        (await f.Db.LearningSessions.SingleAsync()).VocabularySetId = null;
        f.Db.SessionVocabularies.Add(new() { LearningSessionId = 4, VocabularyId = 1, ContentSnapshotJson = " " });
        await f.Db.SaveChangesAsync();
        f.Db.ChangeTracker.Clear();
        (await f.Db.Vocabularies.SingleAsync()).Meaning = "new canonical";
        await f.Db.SaveChangesAsync();
        var snapshot = VocabularyContentSnapshot.Deserialize((await f.Db.SessionVocabularies.SingleAsync()).ContentSnapshotJson)!;
        snapshot.Meaning.Should().Be("old canonical");
    }

    [Fact]
    public async Task DeleteRepository_RecallsSetAndPreservesSessionsMembershipAndSrs()
    {
        await using var f = await Fixture.CreateAsync();
        await new VocabularySetRepository(f.Db).DeleteVocabularySetAsync(2);
        await f.Db.SaveChangesAsync();
        var set = await f.Db.VocabularySets.SingleAsync();
        set.IsActive.Should().BeFalse();
        set.IsPublic.Should().BeFalse();
        (await f.Db.LearningSessions.CountAsync()).Should().Be(1);
        (await f.Db.UserVocabularySets.CountAsync()).Should().Be(1);
        (await f.Db.UserVocabularyProgresses.CountAsync()).Should().Be(1);
        (await f.Db.SetMutationOutboxMessages.SingleAsync()).MutationType.Should().Be("SET_RECALLED");
    }

    [Fact]
    public async Task PhysicalSetDelete_IsRejectedWithoutHistoricalLoss()
    {
        await using var f = await Fixture.CreateAsync();
        f.Db.VocabularySets.Remove(await f.Db.VocabularySets.SingleAsync());
        var action = () => f.Db.SaveChangesAsync();
        await action.Should().ThrowAsync<InvalidOperationException>().WithMessage("VOCABULARY_SET_PHYSICAL_DELETE_FORBIDDEN");
        (await f.Db.VocabularySets.CountAsync()).Should().Be(1);
        (await f.Db.SessionVocabularies.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ReplayAndOutOfOrderDelivery_AdvanceEachConsumerOnceWithoutRegressingVersion()
    {
        await using var f = await Fixture.CreateAsync();
        (await f.Db.SetVocabularies.SingleAsync()).Order = 10;
        await f.Db.SaveChangesAsync();
        (await f.Db.SetVocabularies.SingleAsync()).Order = 11;
        await f.Db.SaveChangesAsync();
        var messages = await f.Db.SetMutationOutboxMessages.OrderBy(m => m.ContentVersion).ToListAsync();
        var service = new SetMutationDeliveryService(f.Db, f.Cache);
        await service.DeliverAsync(messages[1].EventId);
        await service.DeliverAsync(messages[0].EventId);
        await service.DeliverAsync(messages[1].EventId);
        (await f.Db.SetMutationInboxClaims.CountAsync()).Should().Be(4);
        var cursors = await f.Db.SetMutationConsumerCursors.ToListAsync();
        cursors.Should().HaveCount(2).And.OnlyContain(c => c.ContentVersion == 2 && c.LastEventId == messages[1].EventId);
        (await f.Db.UserVocabularyProgresses.SingleAsync()).NextReviewTime.Should().Be(f.Due);
        (await f.Db.SessionVocabularies.SingleAsync()).Order.Should().Be(3);
    }

    [Fact]
    public async Task CacheFailure_PersistsRetryAndDeliveryEventuallyAcknowledgesBothConsumers()
    {
        await using var f = await Fixture.CreateAsync();
        (await f.Db.SetVocabularies.SingleAsync()).Order = 10;
        await f.Db.SaveChangesAsync();
        var id = (await f.Db.SetMutationOutboxMessages.SingleAsync()).EventId;
        f.Cache.Fail = true;
        var service = new SetMutationDeliveryService(f.Db, f.Cache);
        var action = () => service.DeliverAsync(id);
        await action.Should().ThrowAsync<IOException>();
        var failed = await f.Db.SetMutationOutboxMessages.SingleAsync();
        failed.DeliveryFailureCount.Should().Be(1);
        failed.RetryAtUtc.Should().NotBeNull();
        (await f.Db.SetMutationInboxClaims.CountAsync()).Should().Be(0);
        f.Cache.Fail = false;
        await service.DeliverAsync(id);
        var delivered = await f.Db.SetMutationOutboxMessages.SingleAsync();
        delivered.M03DispatchedAtUtc.Should().NotBeNull();
        delivered.M04DispatchedAtUtc.Should().NotBeNull();
        delivered.RetryAtUtc.Should().BeNull();
    }

    [Fact]
    public async Task StaleSetWriter_IsRejectedWithoutSecondEventOrSnapshotChanges()
    {
        await using var f = await Fixture.CreateAsync();
        await using var stale = new WordSoulDbContext(new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseSqlite(f.Db.Database.GetDbConnection()).Options);
        var staleSet = await stale.VocabularySets.SingleAsync();
        (await f.Db.VocabularySets.SingleAsync()).Title = "first writer";
        await f.Db.SaveChangesAsync();
        staleSet.Title = "stale writer";
        var action = () => stale.SaveChangesAsync();
        await action.Should().ThrowAsync<DbUpdateConcurrencyException>();
        f.Db.ChangeTracker.Clear();
        (await f.Db.VocabularySets.SingleAsync()).Title.Should().Be("first writer");
        (await f.Db.SetMutationOutboxMessages.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task AddAndRemoveInOneSave_EmitOneVersionAndPreserveOldSessionContent()
    {
        await using var f = await Fixture.CreateAsync();
        f.Db.Vocabularies.Add(new() { Id = 5, Word = "pear", Meaning = "fruit" });
        await f.Db.SaveChangesAsync();
        f.Db.SetVocabularies.Remove(await f.Db.SetVocabularies.SingleAsync());
        f.Db.SetVocabularies.Add(new() { VocabularySetId = 2, VocabularyId = 5, Order = 1 });
        await f.Db.SaveChangesAsync();
        var message = await f.Db.SetMutationOutboxMessages.SingleAsync();
        message.ContentVersion.Should().Be(1);
        message.MutationType.Should().Be("ITEM_ADDED,ITEM_REMOVED");
        (await f.Db.SetVocabularies.SingleAsync()).VocabularyId.Should().Be(5);
        var pinned = await f.Db.SessionVocabularies.SingleAsync();
        pinned.VocabularyId.Should().Be(1);
        VocabularyContentSnapshot.Deserialize(pinned.ContentSnapshotJson)!.Meaning.Should().Be("old override");
    }

    [Fact]
    public async Task StateRead_PrivateSetRequiresMembershipOwnerOrAdministrator()
    {
        await using var f = await Fixture.CreateAsync();
        (await f.Db.VocabularySets.SingleAsync()).IsPublic = false;
        await f.Db.SaveChangesAsync();
        var service = new SetMutationStateService(f.Db);
        var stranger = () => service.GetAsync(2, 99, false);
        await stranger.Should().ThrowAsync<KeyNotFoundException>();
        (await service.GetAsync(2, 3, false)).ContentVersion.Should().Be(1);
        (await service.GetAsync(2, 99, true)).ContentVersion.Should().Be(1);
        var anonymous = () => service.GetAsync(2, 0, false);
        await anonymous.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    private sealed class Fixture(SqliteConnection connection, WordSoulDbContext db, Cache cache) : IAsyncDisposable
    {
        public WordSoulDbContext Db { get; } = db;
        public Cache Cache { get; } = cache;
        public DateTime Due { get; } = new(2030, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        public static async Task<Fixture> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var cache = new Cache();
            var db = new WordSoulDbContext(new DbContextOptionsBuilder<WordSoulDbContext>().UseSqlite(connection).Options, cache);
            await db.Database.EnsureCreatedAsync();
            var f = new Fixture(connection, db, cache);
            db.AddRange(new Vocabulary { Id = 1, Word = "apple", Meaning = "old canonical" },
                new VocabularySet { Id = 2, Title = "Mutation test" }, new User { Id = 3, Email = "mutation@example.test" });
            db.SetVocabularies.Add(new() { VocabularySetId = 2, VocabularyId = 1, Order = 3, OverrideMeaning = "old override" });
            db.LearningSessions.Add(new() { Id = 4, UserId = 3, VocabularySetId = 2 });
            db.SessionVocabularies.Add(new() { LearningSessionId = 4, VocabularyId = 1, Order = 3 });
            db.UserVocabularySets.Add(new() { UserId = 3, VocabularySetId = 2 });
            db.UserVocabularyProgresses.Add(new() { UserId = 3, VocabularyId = 1, NextReviewTime = f.Due, Interval = 10 });
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            return f;
        }
        public async ValueTask DisposeAsync() { await Db.DisposeAsync(); await connection.DisposeAsync(); }
    }

    private sealed class Cache : IDistributedCache
    {
        public bool Fail { get; set; }
        public List<string> Removed { get; } = [];
        public byte[]? Get(string key) => null;
        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromResult<byte[]?>(null);
        public void Refresh(string key) { }
        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;
        public void Remove(string key) { if (Fail) throw new IOException("Synthetic cache outage"); Removed.Add(key); }
        public Task RemoveAsync(string key, CancellationToken token = default) { Remove(key); return Task.CompletedTask; }
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) { }
        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) => Task.CompletedTask;
    }
}
