using System.ComponentModel.DataAnnotations;
using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities;

/// <summary>
/// Aggregated monthly AI/Speech usage per user and capability for O(1) quota checks and admin analytics.
/// </summary>
public sealed class UserMonthlyUsageSummary
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int UserId { get; set; }
    [MaxLength(7)]
    public string PeriodMonth { get; set; } = string.Empty;
    public UserUsageCapability Capability { get; set; }
    public int RequestCount { get; set; }
    public int CacheHitCount { get; set; }
    public long TotalUnits { get; set; }
    public long UsedMicroUsd { get; set; }
    public int BlockedCount { get; set; }
    public DateTime LastUsedAtUtc { get; set; } = DateTime.UtcNow;
    public byte[] RowVersion { get; set; } = [];

    public User? User { get; set; }
}
