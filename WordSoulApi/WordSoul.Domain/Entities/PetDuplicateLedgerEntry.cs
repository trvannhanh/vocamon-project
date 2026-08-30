using System.ComponentModel.DataAnnotations;

namespace WordSoul.Domain.Entities;

public sealed class PetDuplicateLedgerEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClaimId { get; set; }
    public Guid ResolutionOperationId { get; set; }
    public int UserId { get; set; }
    public int PetId { get; set; }
    [MaxLength(64)] public required string RequestFingerprint { get; set; }
    [MaxLength(30)] public required string Action { get; set; }
    [MaxLength(40)] public required string UnitCode { get; set; }
    public int Amount { get; set; }
    public int BeforeValue { get; set; }
    public int AfterValue { get; set; }
    public int? StarLevelBefore { get; set; }
    public int? StarLevelAfter { get; set; }
    [MaxLength(30)] public required string PolicyVersion { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
