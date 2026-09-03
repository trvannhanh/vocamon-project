using System.ComponentModel.DataAnnotations;

namespace WordSoul.Domain.Entities;

public sealed class PetEffectCatalogRelease
{
    public int Id { get; set; }
    public string Version { get; set; } = string.Empty;
    public DateTime EffectiveFromUtc { get; set; }
    public DateTime? EffectiveUntilUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public bool IsEmergencyDisabled { get; set; }
    public DateTime? EmergencyDisabledAtUtc { get; set; }
    public int? EmergencyDisabledByUserId { get; set; }
    public string? EmergencyDisableReason { get; set; }
    [Timestamp] public byte[]? RowVersion { get; set; }
    public ICollection<PetEffectDefinition> Definitions { get; set; } = [];
}
