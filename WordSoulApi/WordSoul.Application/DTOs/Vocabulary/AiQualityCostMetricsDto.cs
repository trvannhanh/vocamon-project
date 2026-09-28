namespace WordSoul.Application.DTOs.Vocabulary;

public sealed class AiQualityCostMetricsDto
{
    public DateTime PeriodStartUtc { get; init; }
    public DateTime PeriodEndUtc { get; init; }
    public string PolicyVersion { get; init; } = string.Empty;
    public int TotalDraftsGenerated { get; init; }
    public int FinalizedDrafts { get; init; }
    public int PendingDrafts { get; init; }
    public int ExpiredDrafts { get; init; }
    public int DirectApprovals { get; init; }
    public int EditedApprovals { get; init; }
    public int QualityRejections { get; init; }
    public int SafetyRejections { get; init; }
    public decimal DirectApprovalRate { get; init; }
    public decimal HumanEditRate { get; init; }
    public decimal QualityRejectionRate { get; init; }
    public decimal SafetyRejectionRate { get; init; }
    public int TotalGenerationOperations { get; init; }
    public int TotalTokensConsumed { get; init; }
    public long EstimatedCostMicroUsd { get; init; }
    public long MonthlyBudgetMicroUsd { get; init; }
    public decimal BudgetUtilizationPercent { get; init; }
    public string PricingVersion { get; init; } = string.Empty;
    public IReadOnlyList<string> AlertCodes { get; init; } = [];
}

public sealed record AiBudgetReservation(
    Guid Id,
    long ReservedMicroUsd,
    bool WarningThresholdCrossed);
