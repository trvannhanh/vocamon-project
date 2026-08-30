using System.ComponentModel.DataAnnotations;

namespace WordSoul.Domain.Entities;

public class PetImageAsset
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int PetId { get; set; }
    public int Version { get; set; }
    [MaxLength(500)] public required string Url { get; set; }
    [MaxLength(200)] public string? StoragePublicId { get; set; }
    [MaxLength(100)] public required string Source { get; set; }
    [MaxLength(100)] public required string License { get; set; }
    [MaxLength(300)] public required string Attribution { get; set; }
    public bool RightsCleared { get; set; }
    [MaxLength(100)] public string? ContentType { get; set; }
    public long? SizeBytes { get; set; }
    [MaxLength(64)] public string? Sha256 { get; set; }
    [MaxLength(30)] public required string Status { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SupersededAtUtc { get; set; }
    public Pet Pet { get; set; } = null!;
}
