using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PhaseCSqlVerification;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.IntegrationTests.Services;

// SQLite verifies the harness assertions and fixture isolation, not SQL Server concurrency.
public sealed class PhaseCSqlVerificationTests
{
    [Theory]
    [InlineData("MSSQLLocalDB", "WordSoul")]
    [InlineData("MSSQLLocalDB", "WordSoul_PhaseC_test;Database=WordSoul")]
    [InlineData("MSSQLLocalDB", "WordSoul_PhaseC_test\n")]
    [InlineData("other;Server=production", "WordSoul_PhaseC_test")]
    public void ConnectionGuard_RejectsNonTestOrInjectedEndpoints(string instance, string database)
    {
        var action = () => Verification.ConnectionString(instance, database);
        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public async Task IsolatedFixtures_VerifyReplayAndDetectCorruptedClaimsOrProgress()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new WordSoulDbContext(new DbContextOptionsBuilder<WordSoulDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var first = await Verification.SeedAsync(db, Guid.NewGuid());
        var second = await Verification.SeedAsync(db, Guid.NewGuid());
        await Verification.ValidateFixtureAsync(db, first);
        var mixedFixture = () => Verification.ValidateFixtureAsync(db, first with { SessionId = second.SessionId });
        await mixedFixture.Should().ThrowAsync<InvalidOperationException>().WithMessage("FIXTURE_OWNERSHIP_INVALID");
        await Verification.VerifyPreservationAsync(db, first, 0);
        await Verification.VerifyPreservationAsync(db, second, 0);
        var item = await Verification.ItemAsync(db, first);
        item.CurrentStageIndex = 1;
        item.ConcurrencyToken = Guid.NewGuid();
        await db.SaveChangesAsync();
        var delivery = new SetMutationDeliveryService(db, Verification.LocalCache());
        foreach (var id in new[] { first.EventIds[1], first.EventIds[0], first.EventIds[1] })
            await delivery.DeliverAsync(id);
        await Verification.VerifyDeliveryAsync(db, first);
        await Verification.VerifyPreservationAsync(db, second, 0);

        db.SetMutationInboxClaims.Remove(await db.SetMutationInboxClaims.FirstAsync(c => c.EventId == first.EventIds[0]));
        await db.SaveChangesAsync();
        var missingClaim = () => Verification.VerifyDeliveryAsync(db, first);
        await missingClaim.Should().ThrowAsync<InvalidOperationException>().WithMessage("INBOX_CLAIMS_INVALID");
        (await Verification.ItemAsync(db, second)).Order = 99;
        await db.SaveChangesAsync();
        var changedOrder = () => Verification.VerifyPreservationAsync(db, second, 0);
        await changedOrder.Should().ThrowAsync<InvalidOperationException>().WithMessage("SESSION_PROGRESS_CHANGED");
    }
}
