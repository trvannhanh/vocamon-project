using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.DTOs.Battle;
using WordSoul.Application.Exceptions;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Policies;

public static class BattlePetEffectBoundaryPolicy
{
    public const string ContractVersion = "M06-BATTLE-PET-EFFECT-BOUNDARY-1.0";
    public const string BalancePolicyVersion = "M08-BATTLE-EFFECT-BALANCE-1.0";
    public const string PowerIndexFormula = "HP_MULTIPLIER * DAMAGE_MULTIPLIER / (1 - DAMAGE_REDUCTION)";
    public const decimal PveMaximumPowerIndex = 1.60m;
    public const decimal PvpMaximumPowerIndex = 1.30m;
    public const string MaxHpMultiplier = "BATTLE_MAX_HP_MULTIPLIER";
    public const string DamageMultiplier = "BATTLE_DAMAGE_MULTIPLIER";
    public const string DamageReduction = "BATTLE_DAMAGE_REDUCTION";

    private static readonly IReadOnlyDictionary<string, Boundary> Boundaries =
        new Dictionary<string, Boundary>(StringComparer.Ordinal)
        {
            [MaxHpMultiplier] = new("MULTIPLIER", 1m, 1.25m, 100, 1.10m),
            [DamageMultiplier] = new("MULTIPLIER", 1m, 1.20m, 200, 1.10m),
            [DamageReduction] = new("RATIO_DELTA", 0m, 0.20m, 300, 0.10m)
        };

    public static IReadOnlyList<string> ValidateCatalog(IReadOnlyCollection<PetEffectDefinition> catalog)
    {
        var issues = new HashSet<string>(StringComparer.Ordinal);
        foreach (var effect in catalog.Where(x => x.ConsumerModule == "M08"))
        {
            if (!Boundaries.TryGetValue(effect.Code, out var boundary))
            {
                issues.Add("BATTLE_EFFECT_NOT_ALLOWED");
                continue;
            }

            if (effect.Unit != boundary.Unit || effect.MinimumValue != boundary.MinimumValue ||
                effect.MaximumValue != boundary.MaximumValue || effect.ApplicationOrder != boundary.Order ||
                effect.MissingBehavior != "NO_EFFECT" || effect.MissingValue is not null)
                issues.Add("BATTLE_EFFECT_BOUNDARY_MISMATCH");
        }

        return issues.Order().ToList();
    }

    public static void EnsureCompositionAllowed(PetEffectCompositionDto composition, BattleType mode)
    {
        var issues = new HashSet<string>(StringComparer.Ordinal);
        if (composition.ConsumerModule != "M08") issues.Add("BATTLE_EFFECT_CONSUMER_MISMATCH");
        if (composition.Effects.GroupBy(effect => effect.EffectCode, StringComparer.Ordinal).Any(group => group.Count() > 1))
            issues.Add("BATTLE_EFFECT_DUPLICATE");
        foreach (var effect in composition.Effects)
        {
            if (!Boundaries.TryGetValue(effect.EffectCode, out var boundary))
            {
                issues.Add("BATTLE_EFFECT_NOT_ALLOWED");
                continue;
            }

            var maximum = mode == BattleType.PvP ? boundary.PvpMaximum : boundary.MaximumValue;
            if (effect.Unit != boundary.Unit || effect.MinimumValue != boundary.MinimumValue ||
                effect.MaximumValue != boundary.MaximumValue || effect.ApplicationOrder != boundary.Order ||
                effect.Value < boundary.MinimumValue || effect.Value > maximum)
                issues.Add("BATTLE_EFFECT_BOUNDARY_MISMATCH");
        }

        if (issues.Count != 0) throw new PetEffectCompositionInvalidException(issues);
    }

    public static BattleEffectBalanceDto DescribeBalance(
        PetEffectCompositionDto composition,
        BattleType mode)
    {
        EnsureCompositionAllowed(composition, mode);
        var maximumPowerIndex = MaximumPowerIndex(mode);
        var powerIndex = CalculatePowerIndex(composition);
        return new BattleEffectBalanceDto
        {
            PolicyVersion = BalancePolicyVersion,
            MatchMode = mode == BattleType.PvP ? "PVP" : "PVE",
            PowerIndexFormula = PowerIndexFormula,
            PowerIndex = powerIndex,
            MaximumPowerIndex = maximumPowerIndex,
            IsWithinLimit = powerIndex <= maximumPowerIndex,
            EffectLimits = Boundaries.Select(pair => new BattleEffectLimitDto
            {
                EffectCode = pair.Key,
                Unit = pair.Value.Unit,
                AppliedValue = Value(composition, pair.Key, pair.Value.MinimumValue),
                ModeMaximum = mode == BattleType.PvP
                    ? pair.Value.PvpMaximum
                    : pair.Value.MaximumValue,
                ApplicationOrder = pair.Value.Order
            }).OrderBy(limit => limit.ApplicationOrder).ToList()
        };
    }

    public static void EnsureRuntimeBalanceAllowed(PetEffectCompositionDto composition, BattleType mode)
    {
        if (!DescribeBalance(composition, mode).IsWithinLimit)
            throw new PetEffectCompositionInvalidException(["BATTLE_EFFECT_POWER_INDEX_EXCEEDED"]);
    }

    public static decimal CalculatePowerIndex(PetEffectCompositionDto composition)
    {
        var hp = Value(composition, MaxHpMultiplier, 1m);
        var damage = Value(composition, DamageMultiplier, 1m);
        var reduction = Value(composition, DamageReduction, 0m);
        return decimal.Round(hp * damage / (1m - reduction), 4, MidpointRounding.AwayFromZero);
    }

    public static decimal MaximumPowerIndex(BattleType mode) =>
        mode == BattleType.PvP ? PvpMaximumPowerIndex : PveMaximumPowerIndex;

    public static int ApplyDamage(
        int baseDamage,
        double typeMultiplier,
        PetEffectCompositionDto attacker,
        PetEffectCompositionDto defender,
        BattleType mode)
    {
        EnsureRuntimeBalanceAllowed(attacker, mode);
        EnsureRuntimeBalanceAllowed(defender, mode);
        if (baseDamage <= 0) return 0;
        var attack = Value(attacker, DamageMultiplier, 1m);
        var reduction = Value(defender, DamageReduction, 0m);
        return Math.Max(1, (int)Math.Round(
            baseDamage * typeMultiplier * (double)attack * (1d - (double)reduction),
            MidpointRounding.AwayFromZero));
    }

    public static int ApplyMaxHp(int baseHp, PetEffectCompositionDto composition, BattleType mode)
    {
        EnsureRuntimeBalanceAllowed(composition, mode);
        return (int)Math.Round(
            baseHp * (double)Value(composition, MaxHpMultiplier, 1m),
            MidpointRounding.AwayFromZero);
    }

    private static decimal Value(PetEffectCompositionDto composition, string code, decimal fallback) =>
        composition.Effects.SingleOrDefault(x => x.EffectCode == code)?.Value ?? fallback;

    private sealed record Boundary(
        string Unit, decimal MinimumValue, decimal MaximumValue, int Order, decimal PvpMaximum);
}
