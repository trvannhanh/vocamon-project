using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.IntegrationTests.Fixtures;

namespace WordSoul.IntegrationTests.Persistence;

[Trait("Suite", "M07HiddenSeasonalAchievement")]
[Trait("Suite", "M07CrossFunctional")]
public class HiddenSeasonalAchievementPersistenceTests
{
    [Fact]
    public async Task HiddenSeasonalDefinition_AndCompletedHistorySurviveSeasonEnd()
    {
        await using var db = TestDbContextFactory.Create();
        var user = new User { Email = "season@test.invalid", Role = UserRole.User };
        var achievement = new Achievement
        {
            Name = "Autumn secret",
            ConditionType = ConditionType.MasterWords,
            ConditionValue = 10,
            Visibility = AchievementVisibility.TeaserUntilUnlocked,
            HiddenHint = "Khám phá thử thách mùa thu",
            SeasonCode = "AUTUMN_2026",
            EffectiveFromUtc = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc),
            EffectiveUntilUtc = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc),
            RewardClaimUntilUtc = new DateTime(2026, 9, 8, 0, 0, 0, DateTimeKind.Utc)
        };
        db.AddRange(user, achievement);
        await db.SaveChangesAsync();
        db.UserAchievements.Add(new UserAchievement
        {
            UserId = user.Id,
            AchievementId = achievement.Id,
            ProgressValue = 10,
            IsCompleted = true,
            CompletedAt = new DateTime(2026, 8, 31, 0, 0, 0, DateTimeKind.Utc)
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var stored = await db.UserAchievements.AsNoTracking()
            .Include(state => state.Achievement)
            .SingleAsync();

        stored.IsCompleted.Should().BeTrue();
        stored.ProgressValue.Should().Be(10);
        stored.Achievement!.SeasonCode.Should().Be("AUTUMN_2026");
        stored.Achievement.Visibility.Should().Be(AchievementVisibility.TeaserUntilUnlocked);
        stored.Achievement.RewardClaimUntilUtc.Should().BeAfter(stored.Achievement.EffectiveUntilUtc!.Value);
    }
}
