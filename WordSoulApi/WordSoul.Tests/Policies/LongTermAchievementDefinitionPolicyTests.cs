using FluentAssertions;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Policies;

[Trait("Suite", "M07CrossFunctional")]
public class LongTermAchievementDefinitionPolicyTests
{
    [Fact]
    public void Validate_AcceptsCompleteVersionedDefinition()
    {
        var definition = ValidDefinition();

        var validate = () => LongTermAchievementDefinitionPolicy.Validate(definition);

        validate.Should().NotThrow();
    }

    [Fact]
    public void Validate_RejectsSourceFromAnotherDomain()
    {
        var definition = ValidDefinition();
        definition.SourceEventType = "M06.PetAcquiredV1";

        var validate = () => LongTermAchievementDefinitionPolicy.Validate(definition);

        validate.Should().Throw<InvalidOperationException>()
            .WithMessage("*source and progress unit*");
    }

    [Fact]
    public void Validate_RejectsAmbiguousInlineReward()
    {
        var definition = ValidDefinition();
        definition.RewardXp = 100;

        var validate = () => LongTermAchievementDefinitionPolicy.Validate(definition);

        validate.Should().Throw<InvalidOperationException>()
            .WithMessage("*legacy reward amounts*");
    }

    [Fact]
    public void Validate_RejectsNonUtcOrReversedEffectivity()
    {
        var definition = ValidDefinition();
        definition.EffectiveUntilUtc = definition.EffectiveFromUtc!.Value.AddDays(-1);

        var validate = () => LongTermAchievementDefinitionPolicy.Validate(definition);

        validate.Should().Throw<InvalidOperationException>()
            .WithMessage("*after its start*");
    }

    [Fact]
    public void Validate_RequiresLearningValueAndOrderedTier()
    {
        var definition = ValidDefinition();
        definition.LearningValue = " ";
        definition.TierGroupCode = null;

        var validate = () => LongTermAchievementDefinitionPolicy.Validate(definition);

        validate.Should().Throw<InvalidOperationException>()
            .WithMessage("*learning value*");
    }

    private static Achievement ValidDefinition() => new()
    {
        Name = "Vocabulary explorer - bronze",
        Description = "Build a durable vocabulary habit.",
        ConditionType = ConditionType.MasterWords,
        ConditionValue = 25,
        TierGroupCode = "VOCABULARY_EXPLORER",
        TierOrder = 1,
        LearningValue = "Encourages durable vocabulary acquisition across learning sessions.",
        SourceEventType = "M04.VocabularySenseFirstLearnedV1",
        ProgressUnit = AchievementProgressUnit.LearnedVocabularySense,
        EffectiveFromUtc = new DateTime(2026, 9, 4, 0, 0, 0, DateTimeKind.Utc),
        RewardPackageCode = "ACH_VOCAB_BRONZE_V1",
        DefinitionVersion = "1.0"
    };
}
