using System.ComponentModel.DataAnnotations;

namespace WordSoul.Domain.Entities;

/// <summary>
/// Per-user AI/Speech budget tier, explicit overrides, and block state.
/// When absent for a user, the system applies the default "Free" tier policy.
/// </summary>
public sealed class UserBudgetProfile
{
    public int UserId { get; set; }
    [MaxLength(32)]
    public string TierCode { get; set; } = "Free";
    public long? MonthlyBudgetMicroUsdOverride { get; set; }
    public int? DailyAiCoachLimitOverride { get; set; }
    public int? DailyPronunciationLimitOverride { get; set; }
    public int? DailyAiVocabLimitOverride { get; set; }
    public bool IsAiBlocked { get; set; }
    [MaxLength(300)]
    public string? BlockedReason { get; set; }
    public DateTime? BlockedUntilUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public int? UpdatedByAdminId { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public User? User { get; set; }
}
