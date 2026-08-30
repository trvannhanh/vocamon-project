using System.ComponentModel.DataAnnotations;

namespace WordSoul.Domain.Entities;

public sealed class PetEvolutionOperation
{
    public Guid Id { get; set; }
    public int UserId { get; set; }
    public int UserOwnedPetId { get; set; }
    public int FromPetId { get; set; }
    public int ToPetId { get; set; }
    public int EvolutionItemId { get; set; }
    public int MaterialQuantity { get; set; }
    public int MaterialBefore { get; set; }
    public int MaterialAfter { get; set; }
    public int LevelSnapshot { get; set; }
    public int ExperienceSnapshot { get; set; }
    public long LifetimeExperienceSnapshot { get; set; }
    [MaxLength(64)] public required string PreviewDigest { get; set; }
    [MaxLength(64)] public required string RequestFingerprint { get; set; }
    [MaxLength(50)] public required string PolicyVersion { get; set; }
    public DateTime CompletedAtUtc { get; set; } = DateTime.UtcNow;
}
