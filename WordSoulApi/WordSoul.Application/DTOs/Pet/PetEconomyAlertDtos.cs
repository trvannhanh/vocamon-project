namespace WordSoul.Application.DTOs.Pet;

public sealed class PetEconomyAlertEvaluationDto
{
    public string ContractVersion { get; set; } = string.Empty;
    public string PolicyVersion { get; set; } = string.Empty;
    public DateTime EvaluatedAtUtc { get; set; }
    public IReadOnlyList<PetEconomyAlertDto> Alerts { get; set; } = [];
}

public sealed class PetEconomyAlertDto
{
    public string Code { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Owner { get; set; } = string.Empty;
    public string? SourceModule { get; set; }
    public DateTime WindowFromUtc { get; set; }
    public DateTime WindowToUtc { get; set; }
    public string RecommendedAction { get; set; } = string.Empty;
    public bool MayPauseRewardSource { get; set; }
    public bool MayMutateUserAssets { get; set; }
}
