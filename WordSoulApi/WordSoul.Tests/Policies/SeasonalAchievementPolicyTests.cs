using FluentAssertions;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Policies;

[Trait("Suite", "M07CrossFunctional")]
public class SeasonalAchievementPolicyTests
{
    [Fact]
    public void Validate_SeasonalDefinitionRequiresPublishedDeadlineAfterSeason()
    {
        var achievement = new Achievement
        {
            Name = "Seasonal",
            SeasonCode = "AUTUMN_2026",
            EffectiveUntilUtc = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc),
            RewardClaimUntilUtc = new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc)
        };

        var action = () => SeasonalAchievementPolicy.Validate(achievement);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*must not precede*");
    }

    [Fact]
    public void RewardStatus_CompletedAfterDeadlineRemainsPending_NotForfeited()
    {
        var achievement = new Achievement
        {
            Name = "Seasonal",
            RewardPackageCode = "ACH_SEASON_1",
            RewardClaimUntilUtc = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc)
        };
        var state = new UserAchievement { IsCompleted = true };

        SeasonalAchievementPolicy.RewardStatus(
                achievement, state, new DateTime(2026, 9, 4, 0, 0, 0, DateTimeKind.Utc))
            .Should().Be("PendingAfterDeadline");
    }
}
