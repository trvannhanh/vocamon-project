using System.ComponentModel.DataAnnotations;

namespace WordSoul.Domain.Entities;

/// <summary>
/// Append-only record of an active-pet selection. Pet identifiers are snapshots so
/// the history remains intelligible even if ownership data is removed later.
/// </summary>
public sealed class PetActiveSelectionOperation
{
    public Guid Id { get; set; }
    public int UserId { get; set; }
    public int UserOwnedPetId { get; set; }
    public int PetIdSnapshot { get; set; }
    public int? PreviousUserOwnedPetId { get; set; }
    public int? PreviousPetIdSnapshot { get; set; }
    public bool Changed { get; set; }
    [MaxLength(64)] public required string RequestFingerprint { get; set; }
    [MaxLength(50)] public required string PolicyVersion { get; set; }
    public DateTime CompletedAtUtc { get; set; } = DateTime.UtcNow;
}
