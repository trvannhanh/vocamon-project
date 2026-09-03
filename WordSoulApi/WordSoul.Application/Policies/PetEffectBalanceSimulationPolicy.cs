using WordSoul.Application.DTOs.Pet;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Policies;

public static class PetEffectBalanceSimulationPolicy
{
    public const string ContractVersion = "M06-PET-EFFECT-BALANCE-SIMULATION-1.0";

    public static PetEffectBalanceSimulationDto Evaluate(
        PetEffectCompositionDto learning,
        PetEffectCompositionDto pve,
        PetEffectCompositionDto pvp)
    {
        LearningPetEffectBoundaryPolicy.EnsureCompositionAllowed(learning);
        BattlePetEffectBoundaryPolicy.EnsureCompositionAllowed(pve, BattleType.GymBattle);
        BattlePetEffectBoundaryPolicy.EnsureCompositionAllowed(pvp, BattleType.PvP);

        var metrics = new List<PetEffectBalanceMetricDto>
        {
            Metric("LEARNING", "XP_MULTIPLIER", Value(learning, "LEARNING_XP_MULTIPLIER", 1m), 1.30m),
            Metric("LEARNING", "CATCH_RATE_DELTA", Value(learning, "CATCH_RATE_BONUS", 0m), 0.15m),
            Metric("PVE", "POWER_INDEX", PowerIndex(pve), 1.60m),
            Metric("PVP", "POWER_INDEX", PowerIndex(pvp), 1.30m)
        };
        var failures = metrics.Where(metric => !metric.Passed)
            .Select(metric => $"{metric.Scenario}_{metric.Metric}_ABOVE_RELEASE_THRESHOLD")
            .Order().ToList();
        return new PetEffectBalanceSimulationDto
        {
            ContractVersion = ContractVersion,
            PolicyVersion = learning.PolicyVersion,
            ReleaseDecision = failures.Count == 0 ? "PASS" : "BLOCK_RELEASE",
            RollbackAction = failures.Count == 0 ? "NONE" : "EMERGENCY_DISABLE_RELEASE",
            Metrics = metrics,
            BlockReasons = failures
        };
    }

    private static decimal PowerIndex(PetEffectCompositionDto composition)
    {
        var hp = Value(composition, BattlePetEffectBoundaryPolicy.MaxHpMultiplier, 1m);
        var damage = Value(composition, BattlePetEffectBoundaryPolicy.DamageMultiplier, 1m);
        var reduction = Value(composition, BattlePetEffectBoundaryPolicy.DamageReduction, 0m);
        return decimal.Round(hp * damage / (1m - reduction), 4, MidpointRounding.AwayFromZero);
    }

    private static PetEffectBalanceMetricDto Metric(string scenario, string metric, decimal value, decimal maximum) => new()
    {
        Scenario = scenario,
        Metric = metric,
        ObservedValue = value,
        MaximumReleaseValue = maximum,
        Passed = value <= maximum
    };

    private static decimal Value(PetEffectCompositionDto composition, string code, decimal fallback) =>
        composition.Effects.SingleOrDefault(effect => effect.EffectCode == code)?.Value ?? fallback;
}
