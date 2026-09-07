using WordSoul.Domain.Policies;

namespace WordSoul.Tests.Policies;

public sealed class RoomUnlockPolicyTests
{
    private static readonly DateTime EvaluatedAtUtc =
        new(2026, 9, 6, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void FirstRoom_WithMissingProgress_DefaultsToUnlocked()
    {
        var result = RoomUnlockPolicy.Evaluate(
            new RoomUnlockCriteria(1, 1, 0, null, null, true, RoomUnlockPolicy.ContractVersion),
            new RoomUnlockContext(1, 0, new HashSet<int>(), false, EvaluatedAtUtc));

        Assert.True(result.IsUnlocked);
        Assert.Equal("UNLOCKED", result.Status);
        Assert.Empty(result.MissingPrerequisites);
        Assert.Equal(EvaluatedAtUtc, result.EvaluatedAtUtc);
    }

    [Fact]
    public void MissingCriteria_ReturnsEveryStableReasonWithSourcesAndVersions()
    {
        var result = RoomUnlockPolicy.Evaluate(
            new RoomUnlockCriteria(3, 10, 50, 2, 2, true, RoomUnlockPolicy.ContractVersion),
            new RoomUnlockContext(4, 30, new HashSet<int>(), false, EvaluatedAtUtc));

        Assert.False(result.IsUnlocked);
        Assert.Equal(
            ["PLAYER_LEVEL_REQUIRED", "SRS_MASTERED_WORDS_REQUIRED", "PREREQUISITE_ROOM_REQUIRED"],
            result.MissingPrerequisites.Select(item => item.Code));
        Assert.All(result.MissingPrerequisites, item => Assert.False(string.IsNullOrWhiteSpace(item.SourceVersion)));
        Assert.Equal(30, result.MissingPrerequisites[1].Current);
    }

    [Fact]
    public void AllCriteriaMet_ReturnsUnlocked()
    {
        var result = RoomUnlockPolicy.Evaluate(
            new RoomUnlockCriteria(3, 10, 100, 2, 2, true, RoomUnlockPolicy.ContractVersion),
            new RoomUnlockContext(10, 100, new HashSet<int> { 2 }, false, EvaluatedAtUtc));

        Assert.True(result.IsUnlocked);
        Assert.Empty(result.MissingPrerequisites);
    }

    [Fact]
    public void InactiveRoom_IsUnavailableEvenWhenOtherCriteriaAreMet()
    {
        var result = RoomUnlockPolicy.Evaluate(
            new RoomUnlockCriteria(3, 1, 0, 2, 1, false, RoomUnlockPolicy.ContractVersion),
            new RoomUnlockContext(10, 100, new HashSet<int> { 1 }, false, EvaluatedAtUtc));

        Assert.False(result.IsUnlocked);
        Assert.Equal("UNAVAILABLE", result.Status);
        Assert.Equal("ROOM_INACTIVE", Assert.Single(result.MissingPrerequisites).Code);
    }

    [Theory]
    [InlineData(-10, 1)]
    [InlineData(0, 1)]
    [InlineData(99, 1)]
    [InlineData(100, 2)]
    [InlineData(999, 10)]
    public void PlayerLevel_IsDeterministicAndNeverBelowOne(int experience, int expectedLevel)
    {
        Assert.Equal(expectedLevel, RoomUnlockPolicy.CalculatePlayerLevel(experience));
    }
}
