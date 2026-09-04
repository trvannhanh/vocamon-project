namespace WordSoul.Application.DTOs.Achievement
{
    public class UserAchievementDto
    {
        public int AchievementId { get; set; }
        public string Name { get; set; } = "";
        public string? Description { get; set; }

        public int ProgressValue { get; set; }
        public int TargetValue { get; set; }
        public string? TierGroupCode { get; set; }
        public int TierOrder { get; set; }

        public float ProgressPercent { get; set; }
        public int Remaining { get; set; }

        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }
        public WordSoul.Domain.Enums.AchievementVisibility Visibility { get; set; }
        public bool IsRevealed { get; set; }
        public string? SeasonCode { get; set; }
        public string LifecycleStatus { get; set; } = "Active";
        public string RewardStatus { get; set; } = "Locked";
        public string ProgressStatus { get; set; } = "NotStarted";
        public string PolicyVersion { get; set; } = string.Empty;
        public DateTime? RewardClaimUntilUtc { get; set; }
        public DateTime? RetiredAtUtc { get; set; }
    }
}
