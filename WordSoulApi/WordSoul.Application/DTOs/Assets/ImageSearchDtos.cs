using WordSoul.Application.DTOs.Vocabulary;

namespace WordSoul.Application.DTOs.Assets;

public static class ImageSearchContract
{
    public const string Version = "M12-IMAGE-SEARCH-ATTRIBUTION-1.0";
    public const string Succeeded = "SUCCEEDED";
    public const string NoResults = "NO_RESULTS";
    public const string ProviderUnavailable = "PROVIDER_UNAVAILABLE";
    public const string MalformedResponse = "MALFORMED_RESPONSE";
    public const string Disabled = "DISABLED";
}

public sealed class ImageSearchResultDto
{
    public string ContractVersion { get; init; } = ImageSearchContract.Version;
    public string ProviderCode { get; init; } = string.Empty;
    public string ProviderVersion { get; init; } = string.Empty;
    public string Status { get; init; } = ImageSearchContract.ProviderUnavailable;
    public string? ReasonCode { get; init; }
    public bool Retryable { get; init; }
    public IReadOnlyList<ImageSearchCandidateDto> Candidates { get; init; } = [];
    public string DegradationMode { get; init; } = ExternalCapabilityDegradationContract.None;
    public string? FallbackAssetKey { get; init; }
    public bool ManualUploadAllowed { get; init; }
    public string? UserMessageCode { get; init; }
}

public sealed class ImageSearchCandidateDto
{
    public string ProviderAssetId { get; init; } = string.Empty;
    public int RelevanceRank { get; init; }
    public string SafetyStatus { get; init; } = string.Empty;
    public string ThumbnailUrl { get; init; } = string.Empty;
    public string PreviewUrl { get; init; } = string.Empty;
    public string OriginalDownloadUrl { get; init; } = string.Empty;
    public string SourcePageUrl { get; init; } = string.Empty;
    public string DownloadTrackingUrl { get; init; } = string.Empty;
    public string SourcePlatform { get; init; } = string.Empty;
    public string AuthorName { get; init; } = string.Empty;
    public string AuthorProfileUrl { get; init; } = string.Empty;
    public string LicenseType { get; init; } = string.Empty;
    public string LicenseUrl { get; init; } = string.Empty;
    public bool RightsCleared { get; init; }
    public bool RequiresManagedIngestion { get; init; } = true;
    public bool CanPublish { get; init; }
}
