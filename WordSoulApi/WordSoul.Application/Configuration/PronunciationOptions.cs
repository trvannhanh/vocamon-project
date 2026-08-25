namespace WordSoul.Application.Configuration;

public sealed class PronunciationOptions
{
    public const string SectionName = "Pronunciation";
    public bool Enabled { get; set; } = true;
    public bool UseLiveProvider { get; set; }
    public string VoicePolicyVersion { get; set; } = "voice-v1";
    public string AssessmentPolicyVersion { get; set; } = "pronunciation-score-v1";
    public string QuotaPolicyVersion { get; set; } = "pronunciation-quota-v1";
    public int ProviderTimeoutSeconds { get; set; } = 15;
    public int DailyUserAttemptLimit { get; set; } = 50;
    public int DailyVocabularyAttemptLimit { get; set; } = 10;
    public int ProcessingReservationMinutes { get; set; } = 2;
}
