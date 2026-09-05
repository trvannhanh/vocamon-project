using FluentAssertions;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Tests.Policies;

public sealed class CombatCalculatorTests
{
    [Fact]
    public void ContractConstants_KeepBothModesWithinAbsoluteTurnLimit()
    {
        CombatCalculator.ContractVersion.Should().Be("M08-STANDARD-MATCH-RULES-1.0");
        CombatCalculator.GetRoundCount(BattleType.GymBattle).Should().Be(10);
        CombatCalculator.GetRoundCount(BattleType.PvP).Should().Be(7);
        CombatCalculator.GetRoundCount(BattleType.GymBattle).Should().BeLessThanOrEqualTo(CombatCalculator.MaxCombatTurns);
        CombatCalculator.GetRoundCount(BattleType.PvP).Should().BeLessThanOrEqualTo(CombatCalculator.MaxCombatTurns);
    }

    [Fact]
    public void CorrectAnswer_AppliesLinearSpeedMultiplier()
    {
        var result = CombatCalculator.CalculateAttack(true, 2_000, 1, false);

        result.IsCorrect.Should().BeTrue();
        result.SpeedMultiplier.Should().BeApproximately(1.4d, 0.000001d);
        result.Damage.Should().Be(140);
    }

    [Theory]
    [InlineData(false, 2_000, false)]
    [InlineData(true, 10_000, true)]
    public void WrongOrTimedOutAnswer_DealsNoAttackDamage(bool answerMatches, int elapsedMs, bool timedOut)
    {
        var result = CombatCalculator.CalculateAttack(answerMatches, elapsedMs, 4, true);

        result.IsCorrect.Should().BeFalse();
        result.TimedOut.Should().Be(timedOut);
        result.Score.Should().Be(0);
        result.Damage.Should().Be(0);
        result.IsCritical.Should().BeFalse();
    }

    [Fact]
    public void Combo_UsesPriorCorrectAnswersAndCapsAtFiftyPercent()
    {
        var thirdCorrect = CombatCalculator.CalculateAttack(true, 5_000, 3, false);
        var longStreak = CombatCalculator.CalculateAttack(true, 5_000, 99, false);

        thirdCorrect.ComboMultiplier.Should().BeApproximately(1.2d, 0.000001d);
        thirdCorrect.Damage.Should().Be(150);
        longStreak.ComboMultiplier.Should().BeApproximately(1.5d, 0.000001d);
        longStreak.Damage.Should().Be(188);
    }

    [Fact]
    public void CriticalHit_UsesServerRollAndOnePointFiveMultiplier()
    {
        CombatCalculator.IsCritical(0.099999d).Should().BeTrue();
        CombatCalculator.IsCritical(0.10d).Should().BeFalse();

        var normal = CombatCalculator.CalculateAttack(true, 5_000, 1, false);
        var critical = CombatCalculator.CalculateAttack(true, 5_000, 1, true);

        critical.Damage.Should().Be(188);
        critical.Damage.Should().BeGreaterThan(normal.Damage);
    }

    [Fact]
    public void CompetitiveDamage_OnlyAppliesPositiveAttackDifference()
    {
        var stronger = CombatCalculator.CalculateAttack(true, 2_000, 1, false);
        var weaker = CombatCalculator.CalculateAttack(true, 6_000, 1, false);

        CombatCalculator.ResolveCompetitiveDamage(stronger, weaker)
            .Should().Be(new CompetitiveDamageResult(20, 2));
        CombatCalculator.ResolveCompetitiveDamage(stronger, stronger)
            .Should().Be(new CompetitiveDamageResult(0, 0));
    }

    [Fact]
    public void InvalidInputs_AreRejected()
    {
        var negativeElapsed = () => CombatCalculator.CalculateAttack(true, -1, 1, false);
        var invalidBaseAttack = () => CombatCalculator.CalculateAttack(true, 1, 1, false, 0);
        var invalidRoll = () => CombatCalculator.IsCritical(1d);

        negativeElapsed.Should().Throw<ArgumentOutOfRangeException>();
        invalidBaseAttack.Should().Throw<ArgumentOutOfRangeException>();
        invalidRoll.Should().Throw<ArgumentOutOfRangeException>();
    }
}
