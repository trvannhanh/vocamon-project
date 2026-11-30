using System.ComponentModel.DataAnnotations;

namespace WordSoul.Domain.Entities;

/// <summary>
/// Persists each Vietnam-local date (UTC+7) protected by an active Streak Freeze charge.
/// Unique per (UserId, FrozenVietnamDate) for idempotent streak evaluation.
/// </summary>
public sealed class UserStreakFreezeHistory
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public DateTime FrozenVietnamDate { get; set; }
    public int CostGrowthMaterial { get; set; }
    [MaxLength(40)]
    public string Source { get; set; } = "AUTO_ON_MISSED_DAY";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
}
