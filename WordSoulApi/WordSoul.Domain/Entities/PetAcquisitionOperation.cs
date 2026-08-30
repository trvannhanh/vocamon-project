using System.ComponentModel.DataAnnotations;

namespace WordSoul.Domain.Entities;

public sealed class PetAcquisitionOperation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int UserId { get; set; }
    public int PetId { get; set; }
    [MaxLength(30)] public required string SourceModule { get; set; }
    [MaxLength(120)] public required string ReferenceEventId { get; set; }
    [MaxLength(64)] public required string RequestFingerprint { get; set; }
    [MaxLength(30)] public required string OutcomeCode { get; set; }
    public int? UserOwnedPetId { get; set; }
    public int InitialLevel { get; set; } = 1;
    public int InitialExperience { get; set; }
    public bool InitialActive { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime CompletedAtUtc { get; set; } = DateTime.UtcNow;
    public UserOwnedPet? UserOwnedPet { get; set; }
}
