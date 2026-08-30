using System.ComponentModel.DataAnnotations;

namespace WordSoul.Domain.Entities;

public sealed class PetDuplicateClaim
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AcquisitionOperationId { get; set; }
    public int UserId { get; set; }
    public int PetId { get; set; }
    public int UserOwnedPetId { get; set; }
    [MaxLength(30)] public string PolicyVersion { get; set; } = "M06-PET-DUPLICATE-POLICY-1.0";
    [MaxLength(20)] public required string RaritySnapshot { get; set; }
    public int StarLevelSnapshot { get; set; }
    public int StarUnits { get; set; }
    public int GrowthMaterialAmount { get; set; }
    [MaxLength(20)] public string State { get; set; } = "PENDING";
    public Guid? ResolutionOperationId { get; set; }
    [MaxLength(30)] public string? ResolutionAction { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAtUtc { get; set; }
}
