namespace WordSoul.Domain.Policies;

public static class PveRoomProgressPolicy
{
    public const string ContractVersion = "M08-FIRST-CLEAR-HIGH-SCORE-1.1";
    public const string RewardDispositionPending = "PENDING_M06_REWARD_CONTRACT";
    public const string RewardDispositionLegacy = "LEGACY_CLEAR_NO_REPLAY";

    public static PveRoomVictoryDecision EvaluateVictory(
        int scorePercent,
        int remainingHp,
        int maximumHp)
    {
        if (scorePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(scorePercent), scorePercent, "Score must be between 0 and 100.");
        if (maximumHp <= 0)
            throw new ArgumentOutOfRangeException(nameof(maximumHp), maximumHp, "Maximum HP must be positive.");
        if (remainingHp is < 0 || remainingHp > maximumHp)
            throw new ArgumentOutOfRangeException(nameof(remainingHp), remainingHp, "Remaining HP must be within the battle maximum.");

        var remainingHpRatio = (decimal)remainingHp / maximumHp;
        var starRating = remainingHpRatio >= 0.80m ? 3 : remainingHpRatio >= 0.50m ? 2 : 1;
        return new(scorePercent, remainingHp, maximumHp, starRating, ContractVersion);
    }
}

public sealed record PveRoomVictoryDecision(
    int ScorePercent,
    int RemainingHp,
    int MaximumHp,
    int StarRating,
    string PolicyVersion);

public sealed record PveRoomVictoryRecord(
    bool IsFirstClear,
    bool HighScoreImproved,
    bool BestStarRatingImproved,
    Guid? FirstClearEventId,
    DateTime? FirstClearedAtUtc,
    int HighScore,
    int BestStarRating,
    int TotalClearsCount,
    string RewardDisposition,
    string PolicyVersion);
