namespace WordSoul.Application.DTOs.Vocabulary;

public static class AiVocabularyContentContract
{
    public const string Version = "M12-AI-CONTENT-CONTRACT-1.0";
    public const string PromptVersion = "VOCABULARY-METADATA-1.0";

    public const string Succeeded = "SUCCEEDED";
    public const string PartialSuccess = "PARTIAL_SUCCESS";
    public const string Failed = "FAILED";
    public const string Missing = "MISSING";
    public const string Invalid = "INVALID";
    public const string Uncertain = "UNCERTAIN";
    public const string Rejected = "REJECTED";
}

public sealed record AiVocabularyGenerationItemDto(string RequestItemId, string Headword);

public sealed record AiVocabularyGenerationProfile(
    string ProviderCode,
    string ModelVersion,
    string PromptVersion,
    string ContractVersion,
    string QualityPolicyVersion);

public sealed class AiVocabularyGenerationResultDto
{
    public string ContractVersion { get; init; } = AiVocabularyContentContract.Version;
    public string ProviderCode { get; init; } = string.Empty;
    public string ModelVersion { get; init; } = string.Empty;
    public string PromptVersion { get; init; } = AiVocabularyContentContract.PromptVersion;
    public string QualityPolicyVersion { get; init; } = string.Empty;
    public string Status { get; init; } = AiVocabularyContentContract.Failed;
    public bool IsSafetyRejected { get; init; }
    public int UnexpectedItemCount { get; init; }
    public IReadOnlyList<string> IssueCodes { get; init; } = [];
    public IReadOnlyList<AiVocabularyItemResultDto> Items { get; init; } = [];
    public DateTime GeneratedAtUtc { get; init; } = DateTime.UtcNow;
    public int GenerationCostTokens { get; init; }
}

public sealed class AiVocabularyItemResultDto
{
    public string RequestItemId { get; init; } = string.Empty;
    public string Headword { get; init; } = string.Empty;
    public string Status { get; init; } = AiVocabularyContentContract.Failed;
    public string? ReasonCode { get; init; }
    public decimal? Confidence { get; init; }
    public bool IsSafetyRejected { get; init; }
    public IReadOnlyList<string> QualityFlags { get; init; } = [];
    public AiGeneratedVocabularyDto? Content { get; init; }
}
