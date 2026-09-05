using FluentAssertions;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Tests.Policies;

public sealed class MatchLifecycleStateMachineTests
{
    [Fact]
    public void ContractVersionAndTimeouts_MatchApprovedContract()
    {
        MatchLifecycleStateMachine.PolicyVersion.Should().Be("M08-MATCH-STATE-MACHINE-1.0");
        MatchLifecycleStateMachine.MatchTimeToLive.Should().Be(TimeSpan.FromMinutes(15));
        MatchLifecycleStateMachine.PvePauseTimeToLive.Should().Be(TimeSpan.FromMinutes(5));
        MatchLifecycleStateMachine.PvpPauseTimeToLive.Should().Be(TimeSpan.FromSeconds(30));
    }

    [Theory]
    [InlineData(BattleStatus.Victory)]
    [InlineData(BattleStatus.Defeat)]
    [InlineData(BattleStatus.Draw)]
    [InlineData(BattleStatus.Abandoned)]
    [InlineData(BattleStatus.Expired)]
    public void TerminalStates_CannotTransition(BattleStatus terminalState)
    {
        MatchLifecycleStateMachine.IsTerminal(terminalState).Should().BeTrue();
        Enum.GetValues<BattleStatus>()
            .Should().OnlyContain(next => !MatchLifecycleStateMachine.CanTransition(terminalState, next));
    }

    [Fact]
    public void ActiveMatch_CanPauseResumeAndFinish()
    {
        var match = NewMatch(BattleStatus.InProgress);
        var pausedAt = match.StartedAt.AddMinutes(2);

        match.TransitionTo(BattleStatus.Paused, pausedAt);
        match.TransitionTo(BattleStatus.InProgress, pausedAt.AddMinutes(1));
        match.TransitionTo(BattleStatus.Victory, pausedAt.AddMinutes(2));

        match.Status.Should().Be(BattleStatus.Victory);
        match.CompletedAt.Should().Be(pausedAt.AddMinutes(2));
    }

    [Fact]
    public void PausedMatch_ExpiresAfterFiveMinutes()
    {
        var match = NewMatch(BattleStatus.InProgress);
        var pausedAt = match.StartedAt.AddMinutes(1);
        match.TransitionTo(BattleStatus.Paused, pausedAt);

        match.ExpireIfDue(pausedAt.AddMinutes(5)).Should().BeTrue();
        match.Status.Should().Be(BattleStatus.Expired);
    }

    [Fact]
    public void PausedPvpMatch_ExpiresAfterThirtySeconds()
    {
        var match = NewMatch(BattleStatus.InProgress);
        match.Type = BattleType.PvP;
        var pausedAt = match.StartedAt.AddMinutes(1);
        match.TransitionTo(BattleStatus.Paused, pausedAt);

        match.ExpireIfDue(pausedAt.AddSeconds(30)).Should().BeTrue();
        match.Status.Should().Be(BattleStatus.Expired);
    }

    [Fact]
    public void AnyNonTerminalMatch_ExpiresAtAbsoluteFifteenMinuteDeadline()
    {
        var match = NewMatch(BattleStatus.InProgress);

        match.ExpireIfDue(match.StartedAt.AddMinutes(15)).Should().BeTrue();
        match.Status.Should().Be(BattleStatus.Expired);
    }

    [Fact]
    public void AnswerAfterVictory_CannotReopenOrMutateMatch()
    {
        var match = NewMatch(BattleStatus.InProgress);
        match.TransitionTo(BattleStatus.Victory, match.StartedAt.AddMinutes(1));

        var transition = () => match.TransitionTo(BattleStatus.InProgress, match.StartedAt.AddMinutes(2));

        transition.Should().Throw<InvalidOperationException>();
        match.Status.Should().Be(BattleStatus.Victory);
    }

    private static BattleSession NewMatch(BattleStatus initialState)
    {
        var match = new BattleSession();
        match.InitializeLifecycle(new DateTime(2026, 9, 5, 0, 0, 0, DateTimeKind.Utc), initialState);
        return match;
    }
}
