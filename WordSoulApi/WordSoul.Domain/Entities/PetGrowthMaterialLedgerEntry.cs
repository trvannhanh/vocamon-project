using System.ComponentModel.DataAnnotations;

namespace WordSoul.Domain.Entities;

/// <summary>
/// Immutable ledger recording positive and negative changes to <see cref="PetGrowthMaterialBalance"/>
/// (effort compensation, duplicate resolution, and streak freeze exchanges).
/// </summary>
public sealed class PetGrowthMaterialLedgerEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int UserId { get; set; }
    [MaxLength(30)] public required string SourceModule { get; set; }
    [MaxLength(120)] public required string ReferenceEventId { get; set; }
    [MaxLength(40)] public required string ReasonCode { get; set; }
    public int DeltaAmount { get; set; }
    public int BalanceBefore { get; set; }
    public int BalanceAfter { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
