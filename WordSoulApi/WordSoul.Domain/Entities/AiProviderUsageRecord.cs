namespace WordSoul.Domain.Entities;

public sealed class AiProviderUsageRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string PeriodMonth { get; set; } = string.Empty;
    public string ProviderCode { get; set; } = string.Empty;
    public string ModelVersion { get; set; } = string.Empty;
    public string PromptVersion { get; set; } = string.Empty;
    public string QualityPolicyVersion { get; set; } = string.Empty;
    public string PricingVersion { get; set; } = string.Empty;
    public int RequestedItemCount { get; set; }
    public int ReservedTokens { get; set; }
    public int ActualTokens { get; set; }
    public long ReservedMicroUsd { get; set; }
    public long FinalMicroUsd { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ThresholdCode { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}
