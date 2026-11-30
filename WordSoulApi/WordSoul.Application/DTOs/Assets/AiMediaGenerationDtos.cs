using WordSoul.Application.DTOs.Vocabulary;

namespace WordSoul.Application.DTOs.Assets;

public static class AiMediaContract
{
    public const string Version = "AI-PRO-MEDIA-1.0";
    public const string Succeeded = "SUCCEEDED";
    public const string Failed = "FAILED";
    public const string Disabled = "DISABLED";
    public const string SafetyRejected = "SAFETY_REJECTED";
    public const string ProviderUnavailable = "PROVIDER_UNAVAILABLE";
    public const string MalformedResponse = "MALFORMED_RESPONSE";
}

public sealed record AiImageReferenceDto(
    string Base64Data,
    string MimeType = "image/png");

public sealed record AiImageGenerationRequestDto(
    string Prompt,
    string AspectRatio = "1:1",
    string ImageSize = "1K",
    IReadOnlyList<AiImageReferenceDto>? ReferenceImages = null);

public sealed class AiImageGenerationResultDto
{
    public string ContractVersion { get; init; } = AiMediaContract.Version;
    public string ProviderCode { get; init; } = string.Empty;
    public string ModelVersion { get; init; } = string.Empty;
    public string Status { get; init; } = AiMediaContract.Failed;
    public string? ReasonCode { get; init; }
    public bool IsSafetyRejected { get; init; }
    public string? MimeType { get; init; }
    public byte[]? ImageBytes { get; init; }
    public string? HostedUrl { get; init; }
    public string? PublicId { get; init; }
    public long EstimatedCostMicroUsd { get; init; }
    public string DegradationMode { get; init; } = ExternalCapabilityDegradationContract.None;
    public string? UserMessageCode { get; init; }
}

public sealed record AiMusicGenerationRequestDto(
    string Prompt,
    bool UseClipPreview = false);

public sealed class AiMusicGenerationResultDto
{
    public string ContractVersion { get; init; } = AiMediaContract.Version;
    public string ProviderCode { get; init; } = string.Empty;
    public string ModelVersion { get; init; } = string.Empty;
    public string Status { get; init; } = AiMediaContract.Failed;
    public string? ReasonCode { get; init; }
    public string? MimeType { get; init; }
    public byte[]? AudioBytes { get; init; }
    public string? LyricsText { get; init; }
    public string? HostedUrl { get; init; }
    public string? PublicId { get; init; }
    public long EstimatedCostMicroUsd { get; init; }
    public string DegradationMode { get; init; } = ExternalCapabilityDegradationContract.None;
    public string? UserMessageCode { get; init; }
}
