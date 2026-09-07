using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Tests.Policies;

public sealed class PveRoomProgressPolicyTests
{
    private static readonly DateTime ClearedAtUtc =
        new(2026, 9, 7, 13, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(100, 100, 3)]
    [InlineData(80, 100, 3)]
    [InlineData(79, 100, 2)]
    [InlineData(50, 100, 2)]
    [InlineData(49, 100, 1)]
    [InlineData(1, 100, 1)]
    public void RemainingHp_MapsToDeterministicStarRating(
        int remainingHp,
        int maximumHp,
        int expectedStars)
    {
        var decision = PveRoomProgressPolicy.EvaluateVictory(75, remainingHp, maximumHp);

        Assert.Equal(expectedStars, decision.StarRating);
        Assert.Equal(PveRoomProgressPolicy.ContractVersion, decision.PolicyVersion);
    }

    [Fact]
    public void FirstClear_RecordsImmutableIdentityAndPendingRewardSignal()
    {
        var progress = Progress();
        var eventId = Guid.NewGuid();

        var result = progress.RecordVictory(
            PveRoomProgressPolicy.EvaluateVictory(80, 80, 100),
            ClearedAtUtc,
            eventId);

        Assert.True(result.IsFirstClear);
        Assert.Equal(eventId, result.FirstClearEventId);
        Assert.Equal(ClearedAtUtc, result.FirstClearedAtUtc);
        Assert.Equal(80, result.HighScore);
        Assert.Equal(3, result.BestStarRating);
        Assert.Equal(1, result.TotalClearsCount);
        Assert.Equal(PveRoomProgressPolicy.RewardDispositionPending, result.RewardDisposition);
        Assert.Equal(GymStatus.Defeated, progress.Status);
    }

    [Fact]
    public void RepeatClear_CannotReplaceFirstClearAndNeverLowersBestValues()
    {
        var progress = Progress();
        var eventId = Guid.NewGuid();
        progress.RecordVictory(
            PveRoomProgressPolicy.EvaluateVictory(90, 90, 100),
            ClearedAtUtc,
            eventId);

        var repeat = progress.RecordVictory(
            PveRoomProgressPolicy.EvaluateVictory(50, 10, 100),
            ClearedAtUtc.AddMinutes(5),
            null);

        Assert.False(repeat.IsFirstClear);
        Assert.False(repeat.HighScoreImproved);
        Assert.False(repeat.BestStarRatingImproved);
        Assert.Equal(eventId, repeat.FirstClearEventId);
        Assert.Equal(ClearedAtUtc, repeat.FirstClearedAtUtc);
        Assert.Equal(90, repeat.HighScore);
        Assert.Equal(3, repeat.BestStarRating);
        Assert.Equal(2, repeat.TotalClearsCount);
    }

    [Fact]
    public void RepeatClear_CanImproveScoreAndStarsIndependently()
    {
        var progress = Progress();
        progress.RecordVictory(
            PveRoomProgressPolicy.EvaluateVictory(60, 40, 100),
            ClearedAtUtc,
            Guid.NewGuid());

        var repeat = progress.RecordVictory(
            PveRoomProgressPolicy.EvaluateVictory(95, 85, 100),
            ClearedAtUtc.AddMinutes(5),
            null);

        Assert.True(repeat.HighScoreImproved);
        Assert.True(repeat.BestStarRatingImproved);
        Assert.Equal(95, repeat.HighScore);
        Assert.Equal(3, repeat.BestStarRating);
    }

    [Fact]
    public void LegacyClear_IsNotReplayedAsANewFirstClear()
    {
        var progress = Progress();
        progress.DefeatedAt = ClearedAtUtc;

        var result = progress.RecordVictory(
            PveRoomProgressPolicy.EvaluateVictory(70, 60, 100),
            ClearedAtUtc.AddDays(1),
            null);

        Assert.False(result.IsFirstClear);
        Assert.Null(result.FirstClearEventId);
        Assert.Equal(ClearedAtUtc, result.FirstClearedAtUtc);
        Assert.Equal(PveRoomProgressPolicy.RewardDispositionLegacy, result.RewardDisposition);
    }

    [Fact]
    public void LegacyDefeatedStatusWithoutTimestamp_RemainsUncertainAndDoesNotReplayReward()
    {
        var progress = Progress();
        progress.Status = GymStatus.Defeated;

        var result = progress.RecordVictory(
            PveRoomProgressPolicy.EvaluateVictory(70, 60, 100),
            ClearedAtUtc,
            null);

        Assert.False(result.IsFirstClear);
        Assert.Null(result.FirstClearEventId);
        Assert.Null(result.FirstClearedAtUtc);
        Assert.Equal(PveRoomProgressPolicy.RewardDispositionLegacy, result.RewardDisposition);
    }

    private static UserGymProgress Progress() => new()
    {
        UserId = 1,
        GymLeaderId = 2,
        Status = GymStatus.Unlocked
    };
}
