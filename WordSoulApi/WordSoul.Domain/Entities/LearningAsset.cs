using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities;

/// <summary>Immutable metadata for an externally stored learning asset.</summary>
public sealed class LearningAsset
{
    public Guid Id { get; set; }
    public LearningAssetKind Kind { get; set; }
    public required string Uri { get; set; }
    public required string Sha256 { get; set; }
    public required string MimeType { get; set; }
    public bool RightsCleared { get; set; }
    public required string LicenseType { get; set; }
    public string? Attribution { get; set; }
    public int ActiveReferenceCount { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
