using System.ComponentModel.DataAnnotations;

namespace WordSoul.Application.DTOs.Pet;

public sealed class PetEffectBalanceSimulationRequestDto
{
    [MaxLength(30)] public string? PolicyVersion { get; set; }
    [MaxLength(500)] public IReadOnlyList<PetEffectContributionDto> LearningContributions { get; set; } = [];
    [MaxLength(500)] public IReadOnlyList<PetEffectContributionDto> PveContributions { get; set; } = [];
    [MaxLength(500)] public IReadOnlyList<PetEffectContributionDto> PvpContributions { get; set; } = [];
}

public sealed class PetEffectBalanceSimulationDto
{
    public string ContractVersion { get; set; } = string.Empty;
    public string PolicyVersion { get; set; } = string.Empty;
    public string ReleaseDecision { get; set; } = string.Empty;
    public string RollbackAction { get; set; } = string.Empty;
    public IReadOnlyList<PetEffectBalanceMetricDto> Metrics { get; set; } = [];
    public IReadOnlyList<string> BlockReasons { get; set; } = [];
}

public sealed class PetEffectBalanceMetricDto
{
    public string Scenario { get; set; } = string.Empty;
    public string Metric { get; set; } = string.Empty;
    public decimal ObservedValue { get; set; }
    public decimal MaximumReleaseValue { get; set; }
    public bool Passed { get; set; }
}
