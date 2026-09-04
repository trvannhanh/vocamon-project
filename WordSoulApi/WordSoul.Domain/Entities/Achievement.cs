using WordSoul.Domain.Enums;
namespace WordSoul.Domain.Entities
{
    public class Achievement
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public ConditionType ConditionType { get; set; }
        public int ConditionValue { get; set; }
        /// <summary>
        /// Stable identifier shared by the ordered tiers in one achievement series.
        /// Null keeps legacy, single-tier achievements backwards compatible.
        /// </summary>
        public string? TierGroupCode { get; set; }
        public int TierOrder { get; set; } = 1;
        public string? LearningValue { get; set; }
        public string? SourceEventType { get; set; }
        public AchievementProgressUnit? ProgressUnit { get; set; }
        public DateTime? EffectiveFromUtc { get; set; }
        public DateTime? EffectiveUntilUtc { get; set; }
        public AchievementVisibility Visibility { get; set; } = AchievementVisibility.Public;
        public string? HiddenHint { get; set; }
        public string? SeasonCode { get; set; }
        public DateTime? RewardClaimUntilUtc { get; set; }
        public DateTime? RetiredAtUtc { get; set; }
        public string? RetirementReason { get; set; }
        public string? RewardPackageCode { get; set; }
        public string? DefinitionVersion { get; set; }
        /// <summary>Optional item reward (null = no item). Previously named ItemId (legacy).</summary>
        public int? RewardItemId { get; set; }
        public Item? Item { get; set; } = null;
        /// <summary>XP awarded when this achievement is unlocked.</summary>
        public int RewardXp { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public List<UserAchievement> UserAchievements { get; set; } = [];
    }

}
