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

    [Fact]
    public async Task ActiveMatchWithoutQuestionContract_IsRejectedByDatabase()
    {
        var user = new User { Email = "missing-question-contract@example.test" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        _context.BattleSessions.Add(ActiveMatch(user.Id, pinQuestionContract: false));

        await Assert.ThrowsAsync<DbUpdateException>(() => _context.SaveChangesAsync());
    }

    private static BattleSession ActiveMatch(int userId, bool pinQuestionContract = true)
    {
        var match = new BattleSession
        {
            ChallengerUserId = userId,
            Type = BattleType.GymBattle
        };
        match.PinFormationSnapshot(new BattleFormationSnapshot(
            BattleFormationSnapshot.CurrentVersion,
            StartedAtUtc,
            BattleType.GymBattle,
            Enumerable.Range(0, 6).Select(index => new BattleFormationSnapshotUnit(
                index / 3 + 1, index % 3, index < 3 ? "USER_OWNED" : "GYM_CATALOG",
                index + 1, index + 1, index < 3 ? 1 : null,
                index < 3 ? "AVAILABLE" : "CATALOG_ACTIVE", null,
                1, 0, "COMMON", PetType.Hearth, null, $"Pet {index}", null, 1,
                100, 100, 10, "M06-PET-CONTEXT-SNAPSHOT-1.0", "M06-PET-COMBAT-STATS-1.0",
                index < 3 ? "M08-ASSET-VERIFICATION-CONTRACT-1.1" : null,
                index < 3 ? StartedAtUtc : null, index < 3 ? StartedAtUtc.AddSeconds(30) : null,
                "PET-EFFECTS-1.0.0", "M06-PET-EFFECT-COMBINATION-1.0",
                "M08-PET-EFFECT-BOUNDARY-1.0", "[]", false)).ToArray()));
        if (pinQuestionContract)
            match.PinQuestionSetContract(
                "M08-BATTLE-QUESTION-SET-1.0",
                new string('a', 64),
                "M03-TEXT-ANSWER-NORMALIZATION-1.0");
        match.InitializeLifecycle(StartedAtUtc, BattleStatus.InProgress);
        return match;
    }
}
