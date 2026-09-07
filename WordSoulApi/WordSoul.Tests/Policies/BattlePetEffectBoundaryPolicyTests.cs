using FluentAssertions;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.DTOs.Battle;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Policies;

[Trait("Suite", "M06CrossFunctional")]
public sealed class BattlePetEffectBoundaryPolicyTests
{
    [Fact]
    public void ValidateCatalog_ApprovedCombatEffects_AreAccepted()
    {
        BattlePetEffectBoundaryPolicy.ValidateCatalog(ApprovedCatalog()).Should().BeEmpty();
    }

    [Theory]
    [InlineData("ANSWER_CORRECTNESS_OVERRIDE")]
    [InlineData("QUESTION_TIME_EXTENSION")]
    [InlineData("OPPONENT_TURN_SKIP")]
    [InlineData("QUESTION_CONTENT_REPLACE")]
    public void ValidateCatalog_CompetitiveOrAcademicOverride_IsRejected(string code)
    {
        BattlePetEffectBoundaryPolicy.ValidateCatalog([
            Effect(code, "COUNT", 0m, 1m, 500)
        ]).Should().Contain("BATTLE_EFFECT_NOT_ALLOWED");
    }

    [Fact]
    public void EnsureCompositionAllowed_PvpUsesTighterCap()
    {
        var composition = Composition(BattlePetEffectBoundaryPolicy.DamageMultiplier, "MULTIPLIER", 1.15m, 1m, 1.2m, 200);

        BattlePetEffectBoundaryPolicy.EnsureCompositionAllowed(composition, BattleType.GymBattle);
        var action = () => BattlePetEffectBoundaryPolicy.EnsureCompositionAllowed(composition, BattleType.PvP);

        action.Should().Throw<PetEffectCompositionInvalidException>()
            .Which.IssueCodes.Should().Contain("BATTLE_EFFECT_BOUNDARY_MISMATCH");
    }

    [Fact]
    public void EnsureCompositionAllowed_UnknownEffect_FailsClosed()
    {
        var action = () => BattlePetEffectBoundaryPolicy.EnsureCompositionAllowed(
            Composition("OPPONENT_TURN_SKIP", "COUNT", 1m, 0m, 1m, 500),
            BattleType.GymBattle);

        action.Should().Throw<PetEffectCompositionInvalidException>()
            .Which.IssueCodes.Should().Contain("BATTLE_EFFECT_NOT_ALLOWED");
    }

    [Fact]
    public void EnsureCompositionAllowed_DuplicateEffect_FailsClosed()
    {
        var effect = Effect(BattlePetEffectBoundaryPolicy.DamageMultiplier, "MULTIPLIER", 1.05m, 1m, 1.2m, 200);
        var action = () => BattlePetEffectBoundaryPolicy.EnsureCompositionAllowed(
            Composition(effect, effect), BattleType.PvP);

        action.Should().Throw<PetEffectCompositionInvalidException>()
            .Which.IssueCodes.Should().Contain("BATTLE_EFFECT_DUPLICATE");
    }

    [Fact]
    public void ApplyDamage_AppliesAttackBeforeDefenceWithoutChangingCorrectness()
    {
        var attacker = Composition(BattlePetEffectBoundaryPolicy.DamageMultiplier, "MULTIPLIER", 1.2m, 1m, 1.2m, 200);
        var defender = Composition(BattlePetEffectBoundaryPolicy.DamageReduction, "RATIO_DELTA", 0.2m, 0m, 0.2m, 300);

        BattlePetEffectBoundaryPolicy.ApplyDamage(50, 1.5, attacker, defender, BattleType.GymBattle)
            .Should().Be(72);
    }

    [Fact]
    public void EnsureRuntimeBalanceAllowed_IndividuallyValidButOverCombinedPvpCap_FailsClosed()
    {
        var composition = Composition(
            Effect(BattlePetEffectBoundaryPolicy.MaxHpMultiplier, "MULTIPLIER", 1.1m, 1m, 1.25m, 100),
            Effect(BattlePetEffectBoundaryPolicy.DamageMultiplier, "MULTIPLIER", 1.1m, 1m, 1.2m, 200),
            Effect(BattlePetEffectBoundaryPolicy.DamageReduction, "RATIO_DELTA", 0.1m, 0m, 0.2m, 300));

        BattlePetEffectBoundaryPolicy.EnsureCompositionAllowed(composition, BattleType.PvP);
        var action = () => BattlePetEffectBoundaryPolicy.EnsureRuntimeBalanceAllowed(composition, BattleType.PvP);

        action.Should().Throw<PetEffectCompositionInvalidException>()
            .Which.IssueCodes.Should().Contain("BATTLE_EFFECT_POWER_INDEX_EXCEEDED");
    }

    [Fact]
    public void DescribeBalance_ExplainsSeparatePvpLimitAndDeterministicOrder()
    {
        var composition = Composition(
            Effect(BattlePetEffectBoundaryPolicy.DamageMultiplier, "MULTIPLIER", 1.05m, 1m, 1.2m, 200),
            Effect(BattlePetEffectBoundaryPolicy.MaxHpMultiplier, "MULTIPLIER", 1.05m, 1m, 1.25m, 100),
            Effect(BattlePetEffectBoundaryPolicy.DamageReduction, "RATIO_DELTA", 0.05m, 0m, 0.2m, 300));

        var explanation = BattlePetEffectBoundaryPolicy.DescribeBalance(composition, BattleType.PvP);

        explanation.PolicyVersion.Should().Be(BattlePetEffectBoundaryPolicy.BalancePolicyVersion);
        explanation.MatchMode.Should().Be("PVP");
        explanation.PowerIndex.Should().Be(1.1605m);
        explanation.MaximumPowerIndex.Should().Be(1.30m);
        explanation.IsWithinLimit.Should().BeTrue();
        explanation.EffectLimits.Select(limit => limit.ApplicationOrder).Should().BeInAscendingOrder();
        explanation.EffectLimits.Single(limit => limit.EffectCode == BattlePetEffectBoundaryPolicy.DamageReduction)
            .ModeMaximum.Should().Be(0.10m);
    }

    [Fact]
    public void ApplyDamage_ZeroBaseDamage_RemainsZeroWithEffects()
    {
        var effects = Composition(
            Effect(BattlePetEffectBoundaryPolicy.DamageMultiplier, "MULTIPLIER", 1.1m, 1m, 1.2m, 200));

        BattlePetEffectBoundaryPolicy.ApplyDamage(0, 2, effects, effects, BattleType.PvP)
            .Should().Be(0);
    }

    [Fact]
    public void PublicPetState_ExposesCombatSnapshotWithoutOwnershipIdentifiers()
    {
        var properties = typeof(PetStateDto).GetProperties()
            .Select(property => property.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        properties.Should().Contain([
            nameof(PetStateDto.PetEffectBoundaryPolicyVersion),
            nameof(PetStateDto.CombatEffects),
            nameof(PetStateDto.EffectBalance)
        ]);
        properties.Should().NotContain(["UserOwnedPetId", "GymLeaderPetId", "EffectSourceKey"]);

        typeof(BattleEffectBalanceDto).GetProperties().Select(property => property.Name)
            .Should().NotContain(["UserOwnedPetId", "GymLeaderPetId", "EffectSourceKey"]);
    }

    private static PetEffectCompositionDto Composition(
        string code, string unit, decimal value, decimal minimum, decimal maximum, int order) => new()
        {
            ConsumerModule = "M08",
            Effects = [new ComposedPetEffectDto
            {
                EffectCode = code,
                Unit = unit,
                Value = value,
                MinimumValue = minimum,
                MaximumValue = maximum,
                ApplicationOrder = order
            }]
        };

    private static PetEffectCompositionDto Composition(params ComposedPetEffectDto[] effects) => new()
    {
        ConsumerModule = "M08",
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

    private static IReadOnlyList<PetEffectDefinition> ApprovedCatalog() =>
    [
        Effect(BattlePetEffectBoundaryPolicy.MaxHpMultiplier, "MULTIPLIER", 1m, 1.25m, 100),
        Effect(BattlePetEffectBoundaryPolicy.DamageMultiplier, "MULTIPLIER", 1m, 1.2m, 200),
        Effect(BattlePetEffectBoundaryPolicy.DamageReduction, "RATIO_DELTA", 0m, 0.2m, 300)
    ];

    private static PetEffectDefinition Effect(
        string code, string unit, decimal minimum, decimal maximum, int order) => new()
        {
            Code = code,
            DisplayName = code,
            Description = "Test battle effect",
            ConsumerModule = "M08",
            Unit = unit,
            MinimumValue = minimum,
            MaximumValue = maximum,
            ApplicationOrder = order,
            MissingBehavior = "NO_EFFECT"
        };
}
