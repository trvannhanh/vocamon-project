namespace WordSoul.Application.Configuration;

public sealed class AiMetricsOptions
{
    public const string SectionName = "AiMetrics";
    // Default safe cap of $9.00 (9,000,000 micro-USD) under the $10/month AI Pro API credit tier.
    public long MonthlyBudgetMicroUsd { get; init; } = 9_000_000;
    public int WarningThresholdPercent { get; init; } = 80;
    public int ReservedTokensPerItemUpperBound { get; init; } = 20_000;
    public long MicroUsdPerToken { get; init; } = 3;
    public long ReasoningMicroUsdPerToken { get; init; } = 15;
    public int ReasoningReservedTokensUpperBound { get; init; } = 4_000;
    public long ImageGenerationMicroUsd { get; init; } = 33_600;
    public long MusicGenerationMicroUsd { get; init; } = 80_000;
    public string PricingVersion { get; init; } = "AI_PRO_10USD_V1";
}
