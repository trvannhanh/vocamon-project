using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.IntegrationTests.Persistence;

[Trait("Suite", "M08BattleRetry")]
public sealed class BattleRetryPersistenceTests : IntegrationTestBase
{
    private static readonly DateTime StartedAtUtc =
        new(2026, 9, 7, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task TwoActivePveMatchesForSameUser_AreRejectedByDatabase()
    {
        var user = new User { Email = "single-active@example.test" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        _context.BattleSessions.Add(ActiveMatch(user.Id));
        await _context.SaveChangesAsync();
        _context.BattleSessions.Add(ActiveMatch(user.Id));

        await Assert.ThrowsAsync<DbUpdateException>(() => _context.SaveChangesAsync());
    }

    [Fact]
    public async Task TerminalPveMatch_ReleasesSingleActiveSlot()
    {
        var user = new User { Email = "retry-after-terminal@example.test" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        var first = ActiveMatch(user.Id);
        _context.BattleSessions.Add(first);
        await _context.SaveChangesAsync();
        first.TransitionTo(BattleStatus.Defeat, StartedAtUtc.AddMinutes(1));
        first.RecordRetryOutcome(BattleRetryOutcomes.Defeat, StartedAtUtc.AddMinutes(1));
        await _context.SaveChangesAsync();

        _context.BattleSessions.Add(ActiveMatch(user.Id));
        await _context.SaveChangesAsync();

        Assert.Equal(2, await _context.BattleSessions.CountAsync());
    }

    private static BattleSession ActiveMatch(int userId)
    {
        var match = new BattleSession
        {
            ChallengerUserId = userId,
            Type = BattleType.GymBattle
        };
        match.InitializeLifecycle(StartedAtUtc, BattleStatus.InProgress);
        return match;
    }
}
