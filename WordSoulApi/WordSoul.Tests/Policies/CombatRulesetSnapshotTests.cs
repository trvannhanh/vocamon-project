using FluentAssertions;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Policies;

namespace WordSoul.Tests.Policies;

public sealed class CombatRulesetSnapshotTests
{
    [Fact]
    public void StandardSnapshot_HasStableCanonicalDigest()
    {
        var firstJson = CombatRulesetSnapshot.Standard.ToCanonicalJson();
        var secondJson = CombatRulesetSnapshot.FromJson(firstJson).ToCanonicalJson();

        secondJson.Should().Be(firstJson);
        CombatRulesetSnapshot.ComputeDigest(secondJson)
            .Should().Be(CombatRulesetSnapshot.ComputeDigest(firstJson))
            .And.Be("20d2d442fcf4cb1f58b8febae03106406246cbed062230175439f277f1df246b")
            .And.HaveLength(64);
    }

    [Fact]
    public void BattleSession_PinsRulesetExactlyOnce()
    {
        var session = new BattleSession();
        session.PinRuleset(CombatRulesetSnapshot.Standard);

        var repin = () => session.PinRuleset(
            CombatRulesetSnapshot.Standard with { Version = "v1.1.0", TurnTimeLimitMs = 8_000 });

        repin.Should().Throw<InvalidOperationException>().WithMessage("*immutable*");
        session.ReadVerifiedRuleset().Should().Be(CombatRulesetSnapshot.Standard);
    }

    [Theory]
    [InlineData("1.0.0")]
    [InlineData("v1.0")]
    [InlineData("v01.0.0")]
    public void InvalidSemVer_IsRejected(string version)
    {
        var invalid = CombatRulesetSnapshot.Standard with { Version = version };

        var action = invalid.Validate;

        action.Should().Throw<InvalidOperationException>().WithMessage("*SemVer*");
    }

    [Fact]
    public void SnapshotRoundCount_CannotExceedAbsoluteLimit()
    {
        var invalid = CombatRulesetSnapshot.Standard with { PveRoundCount = 21, MaxCombatTurns = 20 };

        var action = invalid.Validate;

        action.Should().Throw<InvalidOperationException>().WithMessage("*absolute combat turn limit*");
    }

    [Fact]
    public void Calculator_UsesPinnedTurnLimitInsteadOfGlobalDefault()
    {
        var eightSecondRules = CombatRulesetSnapshot.Standard with
        {
            Version = "v1.1.0",
            TurnTimeLimitMs = 8_000
        };

        var result = CombatCalculator.CalculateAttack(eightSecondRules, true, 8_000, 1, false);

        result.IsCorrect.Should().BeFalse();
        result.TimedOut.Should().BeTrue();
    }
}
