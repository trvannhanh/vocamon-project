using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Tests.Policies;

public sealed class BattleRetryPolicyTests
{
    private static readonly DateTime OutcomeAtUtc =
        new(2026, 9, 7, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(BattleRetryOutcomes.Victory, 0, false)]
    [InlineData(BattleRetryOutcomes.Defeat, 30, false)]
    [InlineData(BattleRetryOutcomes.Abandoned, 60, false)]
    [InlineData(BattleRetryOutcomes.Expired, 0, false)]
    [InlineData(BattleRetryOutcomes.SystemFault, 0, true)]
    public void Outcome_ProducesAbsoluteRetryTimestamp(
        string outcome,
        int cooldownSeconds,
        bool refundRequired)
    {
        var result = BattleRetryPolicy.Decide(outcome, OutcomeAtUtc);

        Assert.Equal(OutcomeAtUtc.AddSeconds(cooldownSeconds), result.AvailableAtUtc);
        Assert.Equal(TimeSpan.FromSeconds(cooldownSeconds), result.Cooldown);
        Assert.Equal(refundRequired, result.RequiresStaminaRefund);
        Assert.Equal(BattleRetryPolicy.ContractVersion, result.PolicyVersion);
    }

    [Fact]
    public void DefeatOutcome_IsPersistedOnMatchAndProgress()
    {
        var match = new BattleSession { ChallengerUserId = 1, GymLeaderId = 2 };
        match.InitializeLifecycle(OutcomeAtUtc.AddMinutes(-1), BattleStatus.InProgress);
        match.TransitionTo(BattleStatus.Defeat, OutcomeAtUtc);
        var decision = match.RecordRetryOutcome(BattleRetryOutcomes.Defeat, OutcomeAtUtc);
        var progress = new UserGymProgress
        {
            UserId = 1,
            GymLeaderId = 2,
            Status = GymStatus.Unlocked
        };
        progress.RecordBattleOutcome(decision);

        Assert.Equal(BattleRetryOutcomes.Defeat, progress.LastBattleOutcomeCode);
        Assert.Equal(OutcomeAtUtc.AddSeconds(30), progress.RetryAvailableAtUtc);
        Assert.True(progress.IsOnCooldown(OutcomeAtUtc.AddSeconds(15)));
        Assert.False(progress.IsOnCooldown(OutcomeAtUtc.AddSeconds(30)));
    }

    [Fact]
    public void MatchOutcome_CannotBeRecordedTwice()
    {
        var match = new BattleSession { ChallengerUserId = 1 };
        match.InitializeLifecycle(OutcomeAtUtc.AddMinutes(-1), BattleStatus.InProgress);
        match.TransitionTo(BattleStatus.Defeat, OutcomeAtUtc);
        match.RecordRetryOutcome(BattleRetryOutcomes.Defeat, OutcomeAtUtc);

        Assert.Throws<InvalidOperationException>(() =>
            match.RecordRetryOutcome(BattleRetryOutcomes.Defeat, OutcomeAtUtc.AddSeconds(1)));
    }
}
