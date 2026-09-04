using FluentAssertions;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M06CrossFunctional")]
public sealed class PetEffectCombinationPolicyTests
{
    [Fact]
    public void Compose_SameInputsInDifferentOrder_ReturnSameOrderedResult()
    {
        var first = Request([
            Contribution("CATCH_RATE_BONUS", "TYPE:WATER", 0.08m),
            Contribution("LEARNING_XP_MULTIPLIER", "TYPE:FIRE", 1.10m)
        ]);
        var second = Request(first.Contributions.Reverse().ToList());

        var firstResult = PetEffectCombinationPolicy.Compose(Catalog(), first);
        var secondResult = PetEffectCombinationPolicy.Compose(Catalog(), second);

        firstResult.Should().BeEquivalentTo(secondResult, options => options.WithStrictOrdering());
        firstResult.Effects.Select(x => x.EffectCode).Should().ContainInOrder(
            "LEARNING_XP_MULTIPLIER", "CATCH_RATE_BONUS");
    }

    [Fact]
    public void Compose_AdditiveValues_AppliesCatalogCap()
    {
        var request = Request([
            Contribution("CATCH_RATE_BONUS", "TYPE:WATER", 0.12m),
            Contribution("CATCH_RATE_BONUS", "TYPE:ELECTRIC", 0.15m)
        ]);

        var result = PetEffectCombinationPolicy.Compose(Catalog(), request);

        result.Effects.Single().Value.Should().Be(0.20m);
        result.Effects.Single().WasCapped.Should().BeTrue();
    }

    [Fact]
    public void Compose_Multipliers_AddOnlyBonusPortion()
    {
        var request = Request([
            Contribution("LEARNING_XP_MULTIPLIER", "TYPE:FIRE", 1.10m),
            Contribution("LEARNING_XP_MULTIPLIER", "RARITY:RARE", 1.20m)
        ]);

        var result = PetEffectCombinationPolicy.Compose(Catalog(), request);

        result.Effects.Single().Value.Should().Be(1.30m);
        result.Effects.Single().WasCapped.Should().BeFalse();
    }

    [Fact]
    public void Compose_ExactDuplicateSource_CountsOnce()
    {
        var request = Request([
            Contribution("CATCH_RATE_BONUS", "TYPE:WATER", 0.08m),
            Contribution("CATCH_RATE_BONUS", "TYPE:WATER", 0.08m)
        ]);

        var result = PetEffectCombinationPolicy.Compose(Catalog(), request);

        result.Effects.Single().Value.Should().Be(0.08m);
        result.Effects.Single().SourceKeys.Should().Equal("TYPE:WATER");
    }

    [Fact]
    public void Compose_DuplicateSourceWithDifferentValue_FailsClosed()
    {
        var request = Request([
            Contribution("CATCH_RATE_BONUS", "TYPE:WATER", 0.08m),
            Contribution("CATCH_RATE_BONUS", "TYPE:WATER", 0.10m)
        ]);

        var action = () => PetEffectCombinationPolicy.Compose(Catalog(), request);

        action.Should().Throw<PetEffectCompositionInvalidException>()
            .Which.IssueCodes.Should().Contain("DUPLICATE_SOURCE_CONFLICT");
    }

    [Fact]
    public void Compose_RequiredEffectWithoutContribution_UsesBaselineOrNeutral()
    {
        var request = Request([], ["LEARNING_XP_MULTIPLIER", "CATCH_RATE_BONUS"]);

        var result = PetEffectCombinationPolicy.Compose(Catalog(), request);

        result.Effects.Single(x => x.EffectCode == "LEARNING_XP_MULTIPLIER").Value.Should().Be(1m);
        result.Effects.Single(x => x.EffectCode == "CATCH_RATE_BONUS").Value.Should().Be(0m);
    }

    [Fact]
    public void Compose_MissingFailClosedEffect_IsRejected()
    {
        var request = new ComposePetEffectsRequestDto
        {
            ConsumerModule = "M11",
            RequiredEffectCodes = ["OBSERVABILITY_SHIELD"]
        };

        var action = () => PetEffectCombinationPolicy.Compose([
            Effect("OBSERVABILITY_SHIELD", "COUNT", 0m, 1m, 100, "FAIL_CLOSED", null, "M11")
        ], request);

        action.Should().Throw<PetEffectCompositionInvalidException>()
            .Which.IssueCodes.Should().Contain("MISSING_REQUIRED_EFFECT");
    }

    [Theory]
    [InlineData("UNKNOWN_EFFECT", "M03", "UNKNOWN_EFFECT_CODE")]
    [InlineData("LEARNING_XP_MULTIPLIER", "M08", "EFFECT_CONSUMER_MISMATCH")]
    public void Compose_InvalidTarget_IsRejected(string code, string module, string issue)
    {
        var request = Request([Contribution(code, "PET:1", 1.1m)]);
        request.ConsumerModule = module;

        var action = () => PetEffectCombinationPolicy.Compose(Catalog(), request);

        action.Should().Throw<PetEffectCompositionInvalidException>()
            .Which.IssueCodes.Should().Contain(issue);
    }

    [Fact]
    public void Compose_ContributionOutsideDefinitionRange_IsRejected()
    {
        var request = Request([Contribution("CATCH_RATE_BONUS", "TYPE:WATER", 0.25m)]);

        var action = () => PetEffectCombinationPolicy.Compose(Catalog(), request);

        action.Should().Throw<PetEffectCompositionInvalidException>()
            .Which.IssueCodes.Should().Contain("CONTRIBUTION_OUT_OF_RANGE");
    }

    private static ComposePetEffectsRequestDto Request(
        IReadOnlyList<PetEffectContributionDto> contributions,
        IReadOnlyList<string>? required = null) => new()
        {
            ConsumerModule = "M03",
            RequiredEffectCodes = required ?? [],
            Contributions = contributions
        };

    private static PetEffectContributionDto Contribution(string code, string source, decimal value) => new()
    {
        EffectCode = code,
        SourceKey = source,
        Value = value
    };

    private static IReadOnlyList<PetEffectDefinition> Catalog() =>
    [
        Effect("LEARNING_XP_MULTIPLIER", "MULTIPLIER", 1m, 1.4m, 100, "USE_BASELINE", 1m),
        Effect("CATCH_RATE_BONUS", "RATIO_DELTA", 0m, 0.2m, 200, "NO_EFFECT", null),
        Effect("SESSION_HINT_SHIELD", "COUNT", 0m, 1m, 300, "NO_EFFECT", null)
    ];

    private static PetEffectDefinition Effect(
        string code, string unit, decimal minimum, decimal maximum, int order,
        string missingBehavior, decimal? missingValue, string module = "M03") => new()
        {
            Code = code,
            DisplayName = code,
            Description = "Test effect",
            ConsumerModule = module,
            Unit = unit,
            MinimumValue = minimum,
            MaximumValue = maximum,
            ApplicationOrder = order,
            MissingBehavior = missingBehavior,
            MissingValue = missingValue
        };
}
