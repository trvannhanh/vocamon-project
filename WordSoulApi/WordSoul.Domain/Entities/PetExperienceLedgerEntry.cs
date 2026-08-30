using System.ComponentModel.DataAnnotations;

namespace WordSoul.Domain.Entities;

public sealed class PetExperienceLedgerEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int UserId { get; set; }
    public int UserOwnedPetId { get; set; }
    public int PetIdSnapshot { get; set; }
    [MaxLength(30)] public required string SourceModule { get; set; }
    [MaxLength(120)] public required string ReferenceEventId { get; set; }
    [MaxLength(64)] public required string RequestFingerprint { get; set; }
    [MaxLength(30)] public required string PolicyVersion { get; set; }
    public int ExperienceAwarded { get; set; }
    public int LevelBefore { get; set; }
    public int LevelAfter { get; set; }
    public int ExperienceBefore { get; set; }
    public int ExperienceAfter { get; set; }
    public long LifetimeExperienceBefore { get; set; }
    public long LifetimeExperienceAfter { get; set; }
    public int? NextLevelExperienceRequired { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
