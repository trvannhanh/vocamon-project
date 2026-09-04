using FluentAssertions;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Policies;

namespace WordSoul.Tests.Policies;

[Trait("Suite", "M06CrossFunctional")]
public sealed class PetEffectBalanceSimulationPolicyTests
{
    [Fact]
    public void Evaluate_NeutralLearningPveAndPvp_PassesRelease()
    {
        var result = PetEffectBalanceSimulationPolicy.Evaluate(
            Composition("M03"), Composition("M08"), Composition("M08"));

        result.ReleaseDecision.Should().Be("PASS");
        result.RollbackAction.Should().Be("NONE");
        result.Metrics.Should().HaveCount(4).And.OnlyContain(metric => metric.Passed);
        result.Metrics.Select(metric => metric.Scenario).Should().Contain(["LEARNING", "PVE", "PVP"]);
    }

    [Fact]
    public void Evaluate_AllowedButUnbalancedValues_BlockReleaseWithRollbackPlan()
    {
        var learning = Composition("M03",
            Effect("LEARNING_XP_MULTIPLIER", "MULTIPLIER", 1.4m, 1m, 1.4m, 100),
            Effect("CATCH_RATE_BONUS", "RATIO_DELTA", 0.2m, 0m, 0.2m, 200));
        var pve = Composition("M08",
            Effect(BattlePetEffectBoundaryPolicy.MaxHpMultiplier, "MULTIPLIER", 1.25m, 1m, 1.25m, 100),
            Effect(BattlePetEffectBoundaryPolicy.DamageMultiplier, "MULTIPLIER", 1.2m, 1m, 1.2m, 200),
            Effect(BattlePetEffectBoundaryPolicy.DamageReduction, "RATIO_DELTA", 0.2m, 0m, 0.2m, 300));
        var pvp = Composition("M08",
            Effect(BattlePetEffectBoundaryPolicy.MaxHpMultiplier, "MULTIPLIER", 1.1m, 1m, 1.25m, 100),
            Effect(BattlePetEffectBoundaryPolicy.DamageMultiplier, "MULTIPLIER", 1.1m, 1m, 1.2m, 200),
            Effect(BattlePetEffectBoundaryPolicy.DamageReduction, "RATIO_DELTA", 0.1m, 0m, 0.2m, 300));

        var result = PetEffectBalanceSimulationPolicy.Evaluate(learning, pve, pvp);

        result.ReleaseDecision.Should().Be("BLOCK_RELEASE");
        result.RollbackAction.Should().Be("EMERGENCY_DISABLE_RELEASE");
        result.BlockReasons.Should().Contain([
            "LEARNING_XP_MULTIPLIER_ABOVE_RELEASE_THRESHOLD",
            "LEARNING_CATCH_RATE_DELTA_ABOVE_RELEASE_THRESHOLD",
            "PVE_POWER_INDEX_ABOVE_RELEASE_THRESHOLD",
            "PVP_POWER_INDEX_ABOVE_RELEASE_THRESHOLD"
        ]);
    }

    private static PetEffectCompositionDto Composition(
        string module, params ComposedPetEffectDto[] effects) => new()
        {
            PolicyVersion = "PET-EFFECTS-TEST",
            ConsumerModule = module,
            Effects = effects
        };

    private static ComposedPetEffectDto Effect(
        string code, string unit, decimal value, decimal minimum, decimal maximum, int order) => new()
        {
            EffectCode = code,
            Unit = unit,
            Value = value,
            MinimumValue = minimum,
            MaximumValue = maximum,
            ApplicationOrder = order
        };
}
