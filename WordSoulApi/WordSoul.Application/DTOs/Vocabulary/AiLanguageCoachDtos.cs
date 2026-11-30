namespace WordSoul.Application.DTOs.Vocabulary;

public static class AiLanguageCoachContract
{
    public const string Version = "AI-PRO-COACH-1.0";
    public const string PromptVersion = "COACH-NEON-1.0";
    public const string QualityPolicyVersion = "COACH-POLICY-1.0";
    public const string Succeeded = "SUCCEEDED";
    public const string Failed = "FAILED";
    public const string Rejected = "REJECTED";
    public const string Disabled = "DISABLED";
}

public sealed record AiSentenceEvaluationRequestDto(
    string TargetWord,
    string LearnerSentence,
    string TargetCefrLevel = "B1",
    string? PartOfSpeech = null);

public sealed class AiSentenceEvaluationResultDto
{
    public string ContractVersion { get; init; } = AiLanguageCoachContract.Version;
    public string ProviderCode { get; init; } = string.Empty;
    public string ModelVersion { get; init; } = string.Empty;
    public string Status { get; init; } = AiLanguageCoachContract.Failed;
    public string? ReasonCode { get; init; }
    public bool IsSafetyRejected { get; init; }
    public bool UsedTargetWordCorrectly { get; init; }
    public int GrammarScore { get; init; }
    public int NaturalnessScore { get; init; }
    public string? CorrectedSentence { get; init; }
    public string? VietnameseFeedback { get; init; }
    public string? Tip { get; init; }
    public int GenerationCostTokens { get; init; }
    public bool CacheHit { get; init; }
    public string DegradationMode { get; init; } = ExternalCapabilityDegradationContract.None;
    public string? UserMessageCode { get; init; }
}

public sealed record AiConfusionExplanationRequestDto(
    string TargetWord,
    string ConfusedWithWord,
    string? ContextSentence = null);

public sealed class AiConfusionExplanationResultDto
{
    public string ContractVersion { get; init; } = AiLanguageCoachContract.Version;
    public string ProviderCode { get; init; } = string.Empty;
    public string ModelVersion { get; init; } = string.Empty;
    public string Status { get; init; } = AiLanguageCoachContract.Failed;
    public string? ReasonCode { get; init; }
    public bool IsSafetyRejected { get; init; }
    public string? CoreDifferenceVi { get; init; }
    public string? TargetWordExample { get; init; }
    public string? ConfusedWordExample { get; init; }
    public string? MemoryTipVi { get; init; }
    public int GenerationCostTokens { get; init; }
    public bool CacheHit { get; init; }
    public string DegradationMode { get; init; } = ExternalCapabilityDegradationContract.None;
    public string? UserMessageCode { get; init; }
}
