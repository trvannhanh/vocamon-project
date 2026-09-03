using FluentAssertions;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Tests.Services;

public sealed class PetEffectCatalogPolicyTests
{
    [Fact]
    public void Validate_CompleteCatalog_IsAccepted()
    {
        var issues = PetEffectCatalogPolicy.Validate([
            Effect("LEARNING_XP_MULTIPLIER", "M03", "MULTIPLIER", 1m, 1.4m, 100, "USE_BASELINE", 1m),
            Effect("SESSION_HINT_SHIELD", "M03", "COUNT", 0m, 1m, 300, "NO_EFFECT", null)
        ]);

        issues.Should().BeEmpty();
        PetEffectCatalogPolicy.ContractVersion.Should().Be("M06-PET-EFFECT-CATALOG-1.0");
    }

    [Fact]
    public void Validate_InvalidConsumerAndUnit_FailsClosed()
    {
        var effect = Effect("LEARNING_XP_MULTIPLIER", "UNKNOWN", "RANDOM", 1m, 2m, 100, "NO_EFFECT", null);

        PetEffectCatalogPolicy.Validate([effect]).Should().Contain([
            "INVALID_CONSUMER_MODULE", "INVALID_UNIT"
        ]);
    }

    [Fact]
    public void Validate_InvertedCap_IsRejected()
    {
        var effect = Effect("LEARNING_XP_MULTIPLIER", "M03", "MULTIPLIER", 2m, 1m, 100, "NO_EFFECT", null);

        PetEffectCatalogPolicy.Validate([effect]).Should().Contain("INVALID_VALUE_CAP");
    }

    [Fact]
    public void Validate_BaselineOutsideCap_IsRejected()
    {
        var effect = Effect("LEARNING_XP_MULTIPLIER", "M03", "MULTIPLIER", 1m, 1.4m, 100, "USE_BASELINE", 0m);

        PetEffectCatalogPolicy.Validate([effect]).Should().Contain("INVALID_MISSING_BASELINE");
    }

    [Fact]
    public void Validate_NonBaselineBehaviorCannotCarryMissingValue()
    {
        var effect = Effect("SESSION_HINT_SHIELD", "M03", "COUNT", 0m, 1m, 300, "FAIL_CLOSED", 0m);

        PetEffectCatalogPolicy.Validate([effect]).Should().Contain("UNEXPECTED_MISSING_VALUE");
    }

    [Fact]
    public void Validate_NoEffectRequiresNeutralInsideCap()
    {
        var effect = Effect("POINT_BONUS", "M03", "POINTS", 1m, 10m, 100, "NO_EFFECT", null);

        PetEffectCatalogPolicy.Validate([effect]).Should().Contain("INVALID_NO_EFFECT_NEUTRAL");
    }

    [Fact]
    public void Validate_DuplicateCodeAndOrder_AreRejected()
    {
        var first = Effect("SESSION_HINT_SHIELD", "M03", "COUNT", 0m, 1m, 300, "NO_EFFECT", null);
        var second = Effect("SESSION_HINT_SHIELD", "M03", "POINTS", 0m, 1m, 300, "NO_EFFECT", null);

        PetEffectCatalogPolicy.Validate([first, second]).Should().Contain([
            "DUPLICATE_EFFECT_CODE", "DUPLICATE_APPLICATION_ORDER"
        ]);
    }

    [Fact]
    public void Normalize_ProducesStableMachineValues()
    {
        var effect = Effect(" session_hint_shield ", " m03 ", " count ", 0m, 1m, 300, " no_effect ", null);
        effect.DisplayName = " Hint shield ";

        PetEffectCatalogPolicy.Normalize(effect);

        effect.Code.Should().Be("SESSION_HINT_SHIELD");
        effect.ConsumerModule.Should().Be("M03");
        effect.Unit.Should().Be("COUNT");
        effect.MissingBehavior.Should().Be("NO_EFFECT");
        effect.DisplayName.Should().Be("Hint shield");
    }

    private static PetEffectDefinition Effect(
        string code, string module, string unit, decimal minimum, decimal maximum,
        int order, string missing, decimal? missingValue) => new()
        {
            Code = code,
            DisplayName = "Effect",
            Description = "Effect description",
            ConsumerModule = module,
            Unit = unit,
            MinimumValue = minimum,
            MaximumValue = maximum,
            ApplicationOrder = order,
            MissingBehavior = missing,
            MissingValue = missingValue
        };
}
