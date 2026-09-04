using FluentAssertions;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Policies;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Tests.Policies;

[Trait("Suite", "M06CrossFunctional")]
public sealed class LearningPetEffectBoundaryPolicyTests
{
    [Fact]
    public void ValidateCatalog_ApprovedAssistanceAndRewardEffects_AreAccepted()
    {
        var issues = LearningPetEffectBoundaryPolicy.ValidateCatalog(ApprovedCatalog());

        issues.Should().BeEmpty();
        LearningPetEffectBoundaryPolicy.AllowedEffectCodes.Should().BeEquivalentTo([
            PetContextSnapshotPolicy.LearningXpMultiplier,
            PetContextSnapshotPolicy.CatchRateBonus,
            PetContextSnapshotPolicy.SessionHintShield,
            PetContextSnapshotPolicy.WrongAnswerPenaltyShield
        ]);
    }

    [Theory]
    [InlineData("ANSWER_CORRECTNESS_OVERRIDE")]
    [InlineData("SRS_INTERVAL_MULTIPLIER")]
    [InlineData("MEMORY_STATE_PROMOTION")]
    [InlineData("PRONUNCIATION_SCORE_BONUS")]
    public void ValidateCatalog_AcademicTruthMutationEffect_IsRejected(string code)
    {
        var definition = Effect(code, "POINTS", 0m, 1m, 500, "NO_EFFECT", null);

        LearningPetEffectBoundaryPolicy.ValidateCatalog([definition])
            .Should().Contain("ACADEMIC_EFFECT_NOT_ALLOWED");
    }

    [Fact]
    public void ValidateCatalog_ApprovedCodeOutsideCapOrOrder_IsRejected()
    {
        var definition = Effect(
            PetContextSnapshotPolicy.CatchRateBonus,
            "RATIO_DELTA",
            0m,
            0.5m,
            50,
            "NO_EFFECT",
            null);

        LearningPetEffectBoundaryPolicy.ValidateCatalog([definition])
            .Should().Contain("ACADEMIC_EFFECT_BOUNDARY_MISMATCH");
    }

    [Fact]
    public void EnsureCompositionAllowed_UnknownAcademicEffect_FailsClosed()
    {
        var composition = new PetEffectCompositionDto
        {
            ConsumerModule = "M03",
            Effects = [new ComposedPetEffectDto
            {
                EffectCode = "ANSWER_CORRECTNESS_OVERRIDE",
                Unit = "POINTS",
                Value = 1m,
                MinimumValue = 0m,
                MaximumValue = 1m,
                ApplicationOrder = 500
            }]
        };

        var action = () => LearningPetEffectBoundaryPolicy.EnsureCompositionAllowed(composition);

        action.Should().Throw<PetEffectCompositionInvalidException>()
            .Which.IssueCodes.Should().Contain("ACADEMIC_EFFECT_NOT_ALLOWED");
    }

    private static IReadOnlyList<PetEffectDefinition> ApprovedCatalog() =>
    [
        Effect(PetContextSnapshotPolicy.LearningXpMultiplier, "MULTIPLIER", 1m, 1.4m, 100, "USE_BASELINE", 1m),
        Effect(PetContextSnapshotPolicy.CatchRateBonus, "RATIO_DELTA", 0m, 0.2m, 200, "NO_EFFECT", null),
        Effect(PetContextSnapshotPolicy.SessionHintShield, "COUNT", 0m, 1m, 300, "NO_EFFECT", null),
        Effect(PetContextSnapshotPolicy.WrongAnswerPenaltyShield, "COUNT", 0m, 1m, 400, "NO_EFFECT", null)
    ];

    private static PetEffectDefinition Effect(
        string code,
        string unit,
        decimal minimum,
        decimal maximum,
        int order,
        string missingBehavior,
        decimal? missingValue) => new()
        {
            Code = code,
            DisplayName = code,
            Description = "Test effect",
            ConsumerModule = "M03",
            Unit = unit,
            MinimumValue = minimum,
            MaximumValue = maximum,
            ApplicationOrder = order,
            MissingBehavior = missingBehavior,
            MissingValue = missingValue
        };
}
