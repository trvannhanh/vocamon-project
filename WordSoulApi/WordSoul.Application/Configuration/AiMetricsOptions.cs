namespace WordSoul.Application.Configuration;

public sealed class AiMetricsOptions
{
    public const string SectionName = "AiMetrics";
    public long MonthlyBudgetMicroUsd { get; init; } = 500_000_000;
    public int WarningThresholdPercent { get; init; } = 80;
    public int ReservedTokensPerItemUpperBound { get; init; } = 20_000;
    public long MicroUsdPerToken { get; init; } = 1;
    public string PricingVersion { get; init; } = "UNVERIFIED_ESTIMATE_V1";
}
