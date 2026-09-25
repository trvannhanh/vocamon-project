namespace WordSoul.Application.Configuration;

public sealed class SpeechDegradationOptions
{
    public const string SectionName = "SpeechDegradation";

    public string PolicyVersion { get; set; } = "speech-degradation-v1";
    public string PricingVersion { get; set; } = "UNVERIFIED_ESTIMATE";
    public long MonthlyBudgetMicroUsd { get; set; } = 300_000_000;
    public int WarningThresholdPercent { get; set; } = 80;
    public long TtsMicroUsdPerCharacter { get; set; } = 16;
    public long PronunciationMicroUsdPerSecond { get; set; } = 1_000;
    public int CircuitFailureThreshold { get; set; } = 3;
    public int CircuitOpenSeconds { get; set; } = 300;
}
