using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Policies;

public static class CombatCalculator
{
    public const string ContractVersion = "M08-STANDARD-MATCH-RULES-1.0";
    public const int TurnTimeLimitMs = 10_000;
    public const int RoundTransitionDelayMs = 2_500;
    public const int PveRoundCount = 10;
    public const int PvpRoundCount = 7;
    public const int MaxCombatTurns = 20;
    public const int StandardBaseAttack = 100;
    public const int BossCounterAttack = 30;
    public const double BaseCriticalChance = 0.10d;
    public const double CriticalMultiplier = 1.50d;
    public const double ComboBonusPerPriorCorrectAnswer = 0.10d;
    public const double MaximumComboBonus = 0.50d;

    public static int GetRoundCount(BattleType mode) => mode switch
    {
        BattleType.GymBattle => PveRoundCount,
        BattleType.PvP => PvpRoundCount,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unsupported match mode.")
    };

    public static int GetRoundCount(CombatRulesetSnapshot ruleset, BattleType mode)
    {
        ArgumentNullException.ThrowIfNull(ruleset);
        return ruleset.GetRoundCount(mode);
    }

    public static CombatAttackResult CalculateAttack(
        bool answerMatches,
        int authoritativeElapsedMs,
        int correctStreak,
        bool isCritical,
        int baseAttack = StandardBaseAttack) =>
        CalculateAttack(CombatRulesetSnapshot.Standard, answerMatches, authoritativeElapsedMs, correctStreak, isCritical, baseAttack);

    public static CombatAttackResult CalculateAttack(
        CombatRulesetSnapshot ruleset,
        bool answerMatches,
        int authoritativeElapsedMs,
        int correctStreak,
        bool isCritical,
        int? baseAttack = null)
    {
        ArgumentNullException.ThrowIfNull(ruleset);
        ruleset.Validate();
        var effectiveBaseAttack = baseAttack ?? ruleset.BaseAttack;
        if (effectiveBaseAttack <= 0)
            throw new ArgumentOutOfRangeException(nameof(baseAttack), "Base attack must be positive.");
        if (authoritativeElapsedMs < 0)
            throw new ArgumentOutOfRangeException(nameof(authoritativeElapsedMs), "Elapsed time cannot be negative.");

        var timedOut = authoritativeElapsedMs >= ruleset.TurnTimeLimitMs;
        var isCorrect = answerMatches && !timedOut;
        if (!isCorrect)
            return new(false, timedOut, 0, 0, 0, false, 1d, 1d, 1d);

        var boundedElapsedMs = Math.Min(authoritativeElapsedMs, ruleset.TurnTimeLimitMs);
        var speedMultiplier = 1d +
            ((ruleset.TurnTimeLimitMs - boundedElapsedMs) / (double)ruleset.TurnTimeLimitMs * 0.5d);
        var boundedStreak = Math.Max(1, correctStreak);
        var comboBonus = Math.Min(
            (boundedStreak - 1) * ruleset.ComboBonusPerPriorCorrectAnswer,
            ruleset.MaximumComboBonus);
        var comboMultiplier = 1d + comboBonus;
        var criticalMultiplier = isCritical ? ruleset.CriticalMultiplier : 1d;
        var damage = (int)Math.Round(
            effectiveBaseAttack * speedMultiplier * comboMultiplier * criticalMultiplier,
            MidpointRounding.AwayFromZero);
        var score = Math.Max(100, (int)Math.Round(
            1000d - boundedElapsedMs / (double)ruleset.TurnTimeLimitMs * 900d,
            MidpointRounding.AwayFromZero));

        return new(
            true,
            false,
            score,
            damage,
            boundedStreak,
            isCritical,
            speedMultiplier,
            comboMultiplier,
            criticalMultiplier);
    }

    public static bool IsCritical(double serverRoll)
        => IsCritical(CombatRulesetSnapshot.Standard, serverRoll);

    public static bool IsCritical(CombatRulesetSnapshot ruleset, double serverRoll)
    {
        ArgumentNullException.ThrowIfNull(ruleset);
        if (serverRoll is < 0d or >= 1d)
            throw new ArgumentOutOfRangeException(nameof(serverRoll), "Critical roll must be in [0, 1).");
        return serverRoll < ruleset.BaseCriticalChance;
    }

    public static CompetitiveDamageResult ResolveCompetitiveDamage(
        CombatAttackResult playerOne,
        CombatAttackResult playerTwo)
    {
        if (playerOne.Damage == playerTwo.Damage) return new(0, 0);
        return playerOne.Damage > playerTwo.Damage
            ? new(playerOne.Damage - playerTwo.Damage, 2)
            : new(playerTwo.Damage - playerOne.Damage, 1);
    }
}

public sealed record CombatAttackResult(
    bool IsCorrect,
    bool TimedOut,
    int Score,
    int Damage,
    int ComboCount,
    bool IsCritical,
    double SpeedMultiplier,
    double ComboMultiplier,
    double CriticalMultiplier);

public sealed record CompetitiveDamageResult(int Damage, int DamagedPlayer);
