using System.ComponentModel.DataAnnotations;

namespace WordSoul.Domain.Entities;

public sealed class PetEffectCatalogRelease
{
    public int Id { get; set; }
    public string Version { get; set; } = string.Empty;
    public DateTime EffectiveFromUtc { get; set; }
    public DateTime? EffectiveUntilUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string? GovernanceContractVersion { get; set; }
    public string? BalanceSimulationPolicyVersion { get; set; }
    public string? BalanceSimulationFingerprint { get; set; }
    public string? BalanceSimulationDecision { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovalNote { get; set; }
    public string? AssetMutationPolicy { get; set; }
    public bool IsEmergencyDisabled { get; set; }
    public DateTime? EmergencyDisabledAtUtc { get; set; }
    public int? EmergencyDisabledByUserId { get; set; }
    public string? EmergencyDisableReason { get; set; }
    [Timestamp] public byte[]? RowVersion { get; set; }
    public ICollection<PetEffectDefinition> Definitions { get; set; } = [];
}
