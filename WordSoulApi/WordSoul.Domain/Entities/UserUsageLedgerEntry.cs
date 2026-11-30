using System.ComponentModel.DataAnnotations;
using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities;

/// <summary>
/// Idempotent usage accounting entry per user operation. Intentionally excludes prompt/response content.
/// </summary>
public sealed class UserUsageLedgerEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int UserId { get; set; }
    [MaxLength(7)]
    public string PeriodMonth { get; set; } = string.Empty;
    public DateTime UsageDateUtc { get; set; }
    public UserUsageCapability Capability { get; set; }
    [MaxLength(120)]
    public string OperationId { get; set; } = string.Empty;
    [MaxLength(40)]
    public string ProviderCode { get; set; } = string.Empty;
    [MaxLength(100)]
    public string ModelVersion { get; set; } = string.Empty;
    public int Units { get; set; }
    public long ReservedMicroUsd { get; set; }
    public long FinalMicroUsd { get; set; }
    public bool CacheHit { get; set; }
    public UserUsageEntryStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }

    public User? User { get; set; }
}
