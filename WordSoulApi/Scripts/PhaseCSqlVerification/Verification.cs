using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;
using WordSoul.Application.Models;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace PhaseCSqlVerification;

public sealed record Fixture(Guid RunId, int UserId, int SetId, int VocabularyId, int SessionId,
    string SnapshotDigest, Guid[] EventIds, DateTime Due);

public static class Verification
{
    public static readonly string[] RequiredMigrations = [
        "20261007082611_FixSessionSnapshotAndFinalization",
        "20261007083332_AddSessionCompletionDeliveryRetry",
        "20261007093356_AddSetMutationRuntime"];

    public static string ConnectionString(string instance, string database)
    {
        Require(Regex.IsMatch(instance, @"\A[A-Za-z0-9_-]{1,128}\z"), "INVALID_LOCALDB_INSTANCE");
        Require(Regex.IsMatch(database, @"\AWordSoul_PhaseC_[A-Za-z0-9_]{1,112}\z"), "TEST_DATABASE_REQUIRED");
        return new SqlConnectionStringBuilder {
            DataSource = $"(localdb)\\{instance}", InitialCatalog = database,
            IntegratedSecurity = true, TrustServerCertificate = true,
            ApplicationName = "WordSoul Phase C SQL verification", ConnectTimeout = 15
        }.ConnectionString;
    }

    public static WordSoulDbContext Open(string connection) => new(
        new DbContextOptionsBuilder<WordSoulDbContext>().UseSqlServer(connection,
            sql => sql.CommandTimeout(20)).Options);

    public static async Task PreflightAsync(WordSoulDbContext db)
    {
        Require(await db.Database.CanConnectAsync(), "TEST_DATABASE_UNREACHABLE");
        var applied = (await db.Database.GetAppliedMigrationsAsync()).ToHashSet();
        Require(RequiredMigrations.All(applied.Contains), "PHASE_C_MIGRATIONS_MISSING");
        Require(!(await db.Database.GetPendingMigrationsAsync()).Any(), "PENDING_MIGRATIONS");
    }

    public static async Task<Fixture> SeedAsync(WordSoulDbContext db, Guid runId)
    {
        var suffix = runId.ToString("N");
        Require(!await db.Users.AnyAsync(u => u.Email == $"phasec-{suffix}@example.test"), "RUN_ALREADY_SEEDED");
        var user = new User { Email = $"phasec-{suffix}@example.test" };
        var vocabulary = new Vocabulary { Word = $"phasec-{suffix}", Meaning = "old canonical" };
        var set = new VocabularySet { Title = $"Phase C {suffix}", IsPublic = false, CreatedBy = user };
        var session = new LearningSession { User = user, VocabularySet = set };
        var due = new DateTime(2030, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        db.AddRange(user, vocabulary, set, session);
        db.SetVocabularies.Add(new() { VocabularySet = set, Vocabulary = vocabulary, Order = 3, OverrideMeaning = "old override" });
        db.SessionVocabularies.Add(new() { LearningSession = session, Vocabulary = vocabulary, Order = 3 });
        db.UserVocabularySets.Add(new() { User = user, VocabularySet = set });
        db.UserVocabularyProgresses.Add(new() { User = user, Vocabulary = vocabulary, NextReviewTime = due, Interval = 10 });
        await db.SaveChangesAsync();
        var fixture = new Fixture(runId, user.Id, set.Id, vocabulary.Id, session.Id, "", [], due);
        db.ChangeTracker.Clear();

        // An outer rollback must discard the pin and outbox together with the edit.
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            (await LinkAsync(db, fixture)).OverrideMeaning = "rolled back";
            await db.SaveChangesAsync();
            await tx.RollbackAsync();
        }
        db.ChangeTracker.Clear();
        Require((await ItemAsync(db, fixture)).ContentSnapshotJson is null, "ROLLBACK_PIN_PERSISTED");
        Require(!await db.SetMutationOutboxMessages.AnyAsync(m => m.VocabularySetId == set.Id), "ROLLBACK_EVENT_PERSISTED");
        Require((await db.VocabularySets.SingleAsync(s => s.Id == set.Id)).ContentVersion == 0, "ROLLBACK_VERSION_PERSISTED");
        Require((await LinkAsync(db, fixture)).OverrideMeaning == "old override", "ROLLBACK_EDIT_PERSISTED");

        var link = await LinkAsync(db, fixture);
        link.OverrideMeaning = "new override";
        link.Order = 10;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var pinned = await ItemAsync(db, fixture);
        var snapshot = VocabularyContentSnapshot.Deserialize(pinned.ContentSnapshotJson);
        Require(snapshot?.Meaning == "old override", "OLD_EFFECTIVE_CONTENT_NOT_PINNED");
        snapshot!.Validate(fixture.VocabularyId, pinned.ContentRevisionDigest);
        fixture = fixture with { SnapshotDigest = snapshot.Digest() };
        (await LinkAsync(db, fixture)).Order = 11;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var events = await db.SetMutationOutboxMessages.Where(m => m.VocabularySetId == set.Id)
            .OrderBy(m => m.ContentVersion).ToListAsync();
        Require(events.Count == 2 && events[0].ContentVersion == 1 && events[1].ContentVersion == 2, "ATOMIC_VERSIONS_INVALID");
        fixture = fixture with { EventIds = events.Select(m => m.EventId).ToArray() };
        await VerifyPreservationAsync(db, fixture, 0);
        return fixture;
    }

    public static async Task VerifyPreservationAsync(WordSoulDbContext db, Fixture f, int stage)
    {
        db.ChangeTracker.Clear();
        var item = await ItemAsync(db, f);
        Require(item.CurrentStageIndex == stage && item.Order == 3 && !item.IsCompleted, "SESSION_PROGRESS_CHANGED");
        Require(item.ContentRevisionDigest == f.SnapshotDigest, "SNAPSHOT_DIGEST_CHANGED");
        var snapshot = VocabularyContentSnapshot.Deserialize(item.ContentSnapshotJson);
        Require(snapshot?.Meaning == "old override", "SNAPSHOT_CONTENT_CHANGED");
        snapshot!.Validate(f.VocabularyId, f.SnapshotDigest);
        var srs = await db.UserVocabularyProgresses.SingleAsync(p => p.UserId == f.UserId && p.VocabularyId == f.VocabularyId);
        Require(srs.NextReviewTime == f.Due && srs.Interval == 10 && srs.TotalAttempt == 0, "SRS_CHANGED");
        Require((await db.VocabularySets.SingleAsync(s => s.Id == f.SetId)).ContentVersion == 2, "SET_VERSION_CHANGED");
        Require(await db.UserVocabularySets.AnyAsync(m => m.UserId == f.UserId && m.VocabularySetId == f.SetId), "MEMBERSHIP_LOST");
    }

    public static async Task ValidateFixtureAsync(WordSoulDbContext db, Fixture f)
    {
        var suffix = f.RunId.ToString("N");
        Require(await db.Users.AnyAsync(u => u.Id == f.UserId && u.Email == $"phasec-{suffix}@example.test") &&
            await db.Vocabularies.AnyAsync(v => v.Id == f.VocabularyId && v.Word == $"phasec-{suffix}") &&
            await db.VocabularySets.AnyAsync(s => s.Id == f.SetId && s.Title == $"Phase C {suffix}" && s.CreatedById == f.UserId) &&
            await db.LearningSessions.AnyAsync(s => s.Id == f.SessionId && s.UserId == f.UserId && s.VocabularySetId == f.SetId),
            "FIXTURE_OWNERSHIP_INVALID");
        Require(f.EventIds.Distinct().Count() == 2 && await db.SetMutationOutboxMessages.CountAsync(m =>
            m.VocabularySetId == f.SetId && f.EventIds.Contains(m.EventId)) == 2, "FIXTURE_EVENTS_INVALID");
    }

    public static async Task VerifyDeliveryAsync(WordSoulDbContext db, Fixture f)
    {
        await VerifyPreservationAsync(db, f, 1);
        var messages = await db.SetMutationOutboxMessages.Where(m => m.VocabularySetId == f.SetId).ToListAsync();
        Require(messages.Count == 2 && messages.All(m => f.EventIds.Contains(m.EventId) &&
            m.M03DispatchedAtUtc != null && m.M04DispatchedAtUtc != null &&
            m.CacheInvalidatedAtUtc != null && m.RetryAtUtc == null), "OUTBOX_ACK_INVALID");
        var claims = await db.SetMutationInboxClaims.Where(c => f.EventIds.Contains(c.EventId)).ToListAsync();
        Require(claims.Count == 4 && f.EventIds.All(id => new[] { "M03", "M04" }
            .All(consumer => claims.Count(c => c.EventId == id && c.Consumer == consumer) == 1)), "INBOX_CLAIMS_INVALID");
        var cursors = await db.SetMutationConsumerCursors.Where(c => c.VocabularySetId == f.SetId).ToListAsync();
        Require(cursors.Count == 2 && cursors.All(c => c.ContentVersion == 2 && c.LastEventId == f.EventIds[1]) &&
            cursors.Select(c => c.Consumer).Order().SequenceEqual(new[] { "M03", "M04" }), "CURSOR_REGRESSED");
    }

    public static Task<SessionVocabulary> ItemAsync(WordSoulDbContext db, Fixture f) => db.SessionVocabularies
        .SingleAsync(i => i.LearningSessionId == f.SessionId && i.VocabularyId == f.VocabularyId);
    private static Task<SetVocabulary> LinkAsync(WordSoulDbContext db, Fixture f) => db.SetVocabularies
        .SingleAsync(i => i.VocabularySetId == f.SetId && i.VocabularyId == f.VocabularyId);

    public static IDistributedCache LocalCache() => new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
    public static bool Retryable(Exception error) => error is DbUpdateConcurrencyException ||
        error is SqlException sql && sql.Number is 1205 or 2601 or 2627 ||
        error.InnerException is not null && Retryable(error.InnerException);
    public static void Require(bool condition, string code)
    {
        if (!condition) throw new InvalidOperationException(code);
    }
}
