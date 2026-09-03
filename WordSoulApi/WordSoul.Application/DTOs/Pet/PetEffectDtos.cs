using System.ComponentModel.DataAnnotations;

namespace WordSoul.Application.DTOs.Pet;

public sealed class PetEffectDefinitionDto
{
    public int Id { get; set; }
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
}

public class UpsertPetEffectDefinitionDto
{
    [Required, MaxLength(50)] public string Code { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string DisplayName { get; set; } = string.Empty;
    [MaxLength(500)] public string Description { get; set; } = string.Empty;
    [Required, MaxLength(10)] public string ConsumerModule { get; set; } = string.Empty;
    [Required, MaxLength(30)] public string Unit { get; set; } = string.Empty;
    public decimal MinimumValue { get; set; }
    public decimal MaximumValue { get; set; }
    [Range(1, 10_000)] public int ApplicationOrder { get; set; }
    [Required, MaxLength(30)] public string MissingBehavior { get; set; } = string.Empty;
    public decimal? MissingValue { get; set; }
}

public sealed class CreatePetEffectReleaseRequestDto
{
    [Required, MaxLength(30)] public string Version { get; set; } = string.Empty;
    public DateTime EffectiveFromUtc { get; set; }
    public DateTime? EffectiveUntilUtc { get; set; }
    [Required, MinLength(10), MaxLength(500)] public string ApprovalNote { get; set; } = string.Empty;
    [Required] public PetEffectBalanceSimulationRequestDto? BalanceSimulation { get; set; }
    [Required, MinLength(1), MaxLength(100)]
    public IReadOnlyList<UpsertPetEffectDefinitionDto> Definitions { get; set; } = [];
}

public sealed class EmergencyDisablePetEffectReleaseRequestDto
{
    [Required, MinLength(10), MaxLength(500)] public string Reason { get; set; } = string.Empty;
}

public sealed class PetEffectCatalogReleaseDto
{
    public string Version { get; set; } = string.Empty;
    public DateTime EffectiveFromUtc { get; set; }
    public DateTime? EffectiveUntilUtc { get; set; }
    public string? GovernanceContractVersion { get; set; }
    public string? BalanceSimulationPolicyVersion { get; set; }
    public string? BalanceSimulationFingerprint { get; set; }
    public string? BalanceSimulationDecision { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovalNote { get; set; }
    public string? AssetMutationPolicy { get; set; }
    public bool IsEffective { get; set; }
    public bool IsEmergencyDisabled { get; set; }
    public DateTime? EmergencyDisabledAtUtc { get; set; }
    public string? EmergencyDisableReason { get; set; }
    public IReadOnlyList<PetEffectDefinitionDto> Definitions { get; set; } = [];
}

public sealed class ComposePetEffectsRequestDto
{
    [Required, MaxLength(10)] public string ConsumerModule { get; set; } = string.Empty;
    [MaxLength(30)] public string? PolicyVersion { get; set; }
    [MaxLength(100)] public IReadOnlyList<string> RequiredEffectCodes { get; set; } = [];
    [MaxLength(500)] public IReadOnlyList<PetEffectContributionDto> Contributions { get; set; } = [];
}

public sealed class PetEffectContributionDto
{
    [Required, MaxLength(50)] public string EffectCode { get; set; } = string.Empty;
    [Required, MaxLength(120)] public string SourceKey { get; set; } = string.Empty;
    public decimal Value { get; set; }
}

public sealed class PetEffectCompositionDto
{
    public string ContractVersion { get; set; } = string.Empty;
    public string PolicyVersion { get; set; } = string.Empty;
    public DateTime ResolvedAtUtc { get; set; }
    public bool IsEmergencyDisabled { get; set; }
    public string ConsumerModule { get; set; } = string.Empty;
    public IReadOnlyList<ComposedPetEffectDto> Effects { get; set; } = [];
}

public sealed class ComposedPetEffectDto
{
    public string EffectCode { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public decimal MinimumValue { get; set; }
    public decimal MaximumValue { get; set; }
    public int ApplicationOrder { get; set; }
    public string MissingBehavior { get; set; } = string.Empty;
    public bool WasCapped { get; set; }
    public IReadOnlyList<string> SourceKeys { get; set; } = [];
}
