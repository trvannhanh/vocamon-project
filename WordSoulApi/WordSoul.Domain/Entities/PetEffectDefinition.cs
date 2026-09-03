namespace WordSoul.Domain.Entities;

/// <summary>
/// Immutable consumer-neutral definition inside one effect catalog release.
/// </summary>
public sealed class PetEffectDefinition
{
    public int Id { get; set; }
    public int CatalogReleaseId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ConsumerModule { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal MinimumValue { get; set; }
    public decimal MaximumValue { get; set; }
    public int ApplicationOrder { get; set; }
    public string MissingBehavior { get; set; } = string.Empty;
    public decimal? MissingValue { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public PetEffectCatalogRelease? CatalogRelease { get; set; }
}
