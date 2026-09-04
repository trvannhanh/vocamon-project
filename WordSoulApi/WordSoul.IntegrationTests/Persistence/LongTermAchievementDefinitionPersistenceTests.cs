using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.IntegrationTests.Fixtures;

namespace WordSoul.IntegrationTests.Persistence;

[Trait("Suite", "M07LongTermAchievement")]
[Trait("Suite", "M07CrossFunctional")]
public class LongTermAchievementDefinitionPersistenceTests
{
    [Fact]
    public async Task Definition_RoundTripsLearningSourceUnitTierEffectivityAndReward()
    {
        await using var db = TestDbContextFactory.Create();
        db.Achievements.Add(new Achievement
        {
            Name = "Vocabulary explorer - bronze",
            ConditionType = ConditionType.MasterWords,
            ConditionValue = 25,
            TierGroupCode = "VOCABULARY_EXPLORER",
            TierOrder = 1,
            LearningValue = "Encourages durable vocabulary acquisition across learning sessions.",
            SourceEventType = "M04.VocabularySenseFirstLearnedV1",
            ProgressUnit = AchievementProgressUnit.LearnedVocabularySense,
            EffectiveFromUtc = new DateTime(2026, 9, 4, 0, 0, 0, DateTimeKind.Utc),
            EffectiveUntilUtc = new DateTime(2027, 9, 4, 0, 0, 0, DateTimeKind.Utc),
            RewardPackageCode = "ACH_VOCAB_BRONZE_V1",
            DefinitionVersion = "1.0"
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var stored = await db.Achievements.AsNoTracking().SingleAsync();
        stored.LearningValue.Should().Contain("durable vocabulary");
        stored.SourceEventType.Should().Be("M04.VocabularySenseFirstLearnedV1");
        stored.ProgressUnit.Should().Be(AchievementProgressUnit.LearnedVocabularySense);
        stored.TierGroupCode.Should().Be("VOCABULARY_EXPLORER");
        stored.TierOrder.Should().Be(1);
        stored.EffectiveFromUtc.Should().NotBeNull();
        stored.EffectiveUntilUtc.Should().NotBeNull();
        stored.RewardPackageCode.Should().Be("ACH_VOCAB_BRONZE_V1");
        stored.DefinitionVersion.Should().Be("1.0");
    }
}
