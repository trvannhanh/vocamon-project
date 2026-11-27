

using System.ComponentModel.DataAnnotations;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.DTOs.Achievement
{
    public class AchievementDto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? ConditionType { get; set; }
        public int ConditionValue { get; set; }
        public string? TierGroupCode { get; set; }
        public int TierOrder { get; set; }
        public string? LearningValue { get; set; }
        public string? SourceEventType { get; set; }
        public AchievementProgressUnit? ProgressUnit { get; set; }
        public DateTime? EffectiveFromUtc { get; set; }
        public DateTime? EffectiveUntilUtc { get; set; }
        public AchievementVisibility Visibility { get; set; }
        public string? HiddenHint { get; set; }
        public string? SeasonCode { get; set; }
        public DateTime? RewardClaimUntilUtc { get; set; }
        public DateTime? RetiredAtUtc { get; set; }
        public string? RetirementReason { get; set; }
        public string? RewardPackageCode { get; set; }
        public string? DefinitionVersion { get; set; }
        public int? RewardItemId { get; set; }
        public int RewardXp { get; set; }
        public string? ItemName { get; set; }
        public string? ItemImageUrl { get; set; }
    }


    public class CreateAchievementDto
    {
        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        public ConditionType ConditionType { get; set; }

        [Range(1, int.MaxValue)]
        public int ConditionValue { get; set; }

        [MaxLength(100)]
        public string? TierGroupCode { get; set; }

        [Range(1, int.MaxValue)]
        public int TierOrder { get; set; } = 1;

        [Required, MaxLength(300)]
        public string LearningValue { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        public string SourceEventType { get; set; } = string.Empty;

        public AchievementProgressUnit ProgressUnit { get; set; }

        [Required]
        public DateTime? EffectiveFromUtc { get; set; }

        public DateTime? EffectiveUntilUtc { get; set; }

        public AchievementVisibility Visibility { get; set; } = AchievementVisibility.Public;

        [MaxLength(300)]
        public string? HiddenHint { get; set; }

        [MaxLength(100)]
        public string? SeasonCode { get; set; }

        public DateTime? RewardClaimUntilUtc { get; set; }

        [Required, MaxLength(100)]
        public string RewardPackageCode { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        public string DefinitionVersion { get; set; } = string.Empty;

        /// <summary>Optional item reward. Null means no item reward.</summary>
        public int? RewardItemId { get; set; }

        /// <summary>XP awarded when achievement is unlocked.</summary>
        public int RewardXp { get; set; }
    }

    public class UpdateAchievementDto
    {
        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        public ConditionType ConditionType { get; set; }

        [Range(1, int.MaxValue)]
        public int ConditionValue { get; set; }

        [MaxLength(100)]
        public string? TierGroupCode { get; set; }

        [Range(1, int.MaxValue)]
        public int TierOrder { get; set; } = 1;

        [Required, MaxLength(300)]
        public string LearningValue { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        public string SourceEventType { get; set; } = string.Empty;

        public AchievementProgressUnit ProgressUnit { get; set; }

        [Required]
        public DateTime? EffectiveFromUtc { get; set; }

        public DateTime? EffectiveUntilUtc { get; set; }

        public AchievementVisibility Visibility { get; set; } = AchievementVisibility.Public;

        [MaxLength(300)]
        public string? HiddenHint { get; set; }

        [MaxLength(100)]
        public string? SeasonCode { get; set; }

        public DateTime? RewardClaimUntilUtc { get; set; }

        [Required, MaxLength(100)]
        public string RewardPackageCode { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        public string DefinitionVersion { get; set; } = string.Empty;

        public int? RewardItemId { get; set; }
        public int RewardXp { get; set; }
    }

    public sealed class BulkAchievementItemDto
    {
        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        public ConditionType ConditionType { get; set; }

        [Range(1, int.MaxValue)]
        public int ConditionValue { get; set; }

        [MaxLength(100)]
        public string TierGroupCode { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int TierOrder { get; set; } = 1;

        [Required, MaxLength(300)]
        public string LearningValue { get; set; } = string.Empty;

        public bool AutoMapProgressRule { get; set; } = true;
        public string? SourceEventType { get; set; }
        public AchievementProgressUnit? ProgressUnit { get; set; }
        public DateTime? EffectiveFromUtc { get; set; }
        public DateTime? EffectiveUntilUtc { get; set; }
        public AchievementVisibility Visibility { get; set; } = AchievementVisibility.Public;
        public string? HiddenHint { get; set; }
        public string? SeasonCode { get; set; }
        public DateTime? RewardClaimUntilUtc { get; set; }
        public string RewardPackageCode { get; set; } = "REWARD_PKG_DEFAULT";
        public string DefinitionVersion { get; set; } = "1.0.0";
    }

    public sealed class BulkCreateAchievementsRequestDto
    {
        [Required]
        public List<BulkAchievementItemDto> Achievements { get; set; } = [];
        public bool DryRun { get; set; }
    }
}
