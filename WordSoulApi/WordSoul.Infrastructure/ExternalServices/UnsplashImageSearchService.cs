using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.ExternalServices;

public sealed class UnsplashImageSearchService : IImageSearchService
{
    private const string ProviderCode = "UNSPLASH";
    private const string ProviderVersion = "v1";
    private const string BaseUrl = "https://api.unsplash.com/search/photos";
    private const string LicenseType = "Unsplash License";
    private const string LicenseUrl = "https://unsplash.com/license";
    private readonly HttpClient _httpClient;
    private readonly ILogger<UnsplashImageSearchService> _logger;
    private readonly string _accessKey;

    public UnsplashImageSearchService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<UnsplashImageSearchService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _accessKey = configuration["Unsplash:AccessKey"] ?? string.Empty;
        if (string.IsNullOrWhiteSpace(_accessKey))
            throw new InvalidOperationException("Unsplash:AccessKey is not configured.");
    }

    public async Task<ImageSearchResultDto> SearchAsync(
        string query,
        int limit = 5,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuery = ValidateQuery(query);
        var boundedLimit = Math.Clamp(limit, 1, 5);
        var url = $"{BaseUrl}?query={Uri.EscapeDataString(normalizedQuery)}&per_page={boundedLimit}&orientation=landscape&content_filter=high";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Client-ID", _accessKey);
        request.Headers.TryAddWithoutValidation("Accept-Version", ProviderVersion);

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            using var response = await _httpClient.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Image search provider returned status {StatusCode}",
                    (int)response.StatusCode);
                return Failure(
                    ImageSearchContract.ProviderUnavailable,
                    "IMAGE_PROVIDER_HTTP_ERROR",
                    response.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests ||
                    (int)response.StatusCode >= 500);
            }

            var payload = await response.Content.ReadAsStringAsync(cancellationToken);
            return Parse(payload, boundedLimit);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                "Image search provider unavailable due to {FailureType}",
                exception.GetType().Name);
            return Failure(
                ImageSearchContract.ProviderUnavailable,
                "IMAGE_PROVIDER_UNAVAILABLE",
                true);
        }
    }

    private ImageSearchResultDto Parse(string payload, int limit)
    {
        try
        {
            using var document = JsonDocument.Parse(payload);
            if (!document.RootElement.TryGetProperty("results", out var results) ||
                results.ValueKind != JsonValueKind.Array)
                return Failure(ImageSearchContract.MalformedResponse, "IMAGE_PROVIDER_RESPONSE_MALFORMED", false);

            if (results.GetArrayLength() == 0)
                return new ImageSearchResultDto
                {
                    ProviderCode = ProviderCode,
                    ProviderVersion = ProviderVersion,
                    Status = ImageSearchContract.NoResults,
                    DegradationMode = ExternalCapabilityDegradationContract.SystemDefaultGraphic,
                    FallbackAssetKey = "pos-generic",
                    ManualUploadAllowed = true,
                    UserMessageCode = "IMAGE_SEARCH_NO_RESULTS"
                };

            var candidates = new List<ImageSearchCandidateDto>();
            foreach (var item in results.EnumerateArray().Take(limit))
            {
                var candidate = MapCandidate(item, candidates.Count + 1);
                if (candidate is not null)
                    candidates.Add(candidate);
            }

            return candidates.Count == 0
                ? Failure(ImageSearchContract.MalformedResponse, "IMAGE_ATTRIBUTION_INCOMPLETE", false)
                : new ImageSearchResultDto
                {
                    ProviderCode = ProviderCode,
                    ProviderVersion = ProviderVersion,
                    Status = ImageSearchContract.Succeeded,
                    Candidates = candidates
                };
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            _logger.LogWarning("Image search provider response failed contract parsing");
            return Failure(ImageSearchContract.MalformedResponse, "IMAGE_PROVIDER_RESPONSE_MALFORMED", false);
        }
    }

    private static ImageSearchCandidateDto? MapCandidate(JsonElement item, int rank)
    {
        var id = ReadString(item, "id");
        var thumbnail = ReadNestedString(item, "urls", "small");
        var preview = ReadNestedString(item, "urls", "regular");
        var original = ReadNestedString(item, "urls", "raw");
        var sourcePage = ReadNestedString(item, "links", "html");
        var downloadTracking = ReadNestedString(item, "links", "download_location");
        var author = ReadNestedString(item, "user", "name");
        var authorProfile = ReadNestedString(item, "user", "links", "html");
        var required = new[]
        {
            id, thumbnail, preview, original, sourcePage, downloadTracking, author, authorProfile
        };
        if (required.Any(string.IsNullOrWhiteSpace) ||
            !required.Skip(1).Take(5).All(IsHttpsUrl) ||
            !IsHttpsUrl(authorProfile))
            return null;

        return new ImageSearchCandidateDto
        {
            ProviderAssetId = id!,
            RelevanceRank = rank,
            SafetyStatus = "PROVIDER_HIGH_FILTER",
            ThumbnailUrl = thumbnail!,
            PreviewUrl = preview!,
            OriginalDownloadUrl = original!,
            SourcePageUrl = sourcePage!,
            DownloadTrackingUrl = downloadTracking!,
            SourcePlatform = ProviderCode,
            AuthorName = author!,
            AuthorProfileUrl = authorProfile!,
            LicenseType = LicenseType,
            LicenseUrl = LicenseUrl,
            RightsCleared = false,
            RequiresManagedIngestion = true,
            CanPublish = false
        };
    }

    private static string? ReadString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static string? ReadNestedString(JsonElement element, params string[] path)
    {
        foreach (var property in path)
        {
            if (!element.TryGetProperty(property, out element))
                return null;
        }
        return element.ValueKind == JsonValueKind.String ? element.GetString() : null;
    }

    private static bool IsHttpsUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;

    private static string ValidateQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            throw new ArgumentException("Image search query is required.", nameof(query));
        var normalized = query.Trim();
        if (normalized.Length > 80 || normalized.Any(char.IsControl))
            throw new ArgumentException("Image search query is invalid.", nameof(query));
        return normalized;
    }

    private static ImageSearchResultDto Failure(string status, string reasonCode, bool retryable) => new()
    {
        ProviderCode = ProviderCode,
        ProviderVersion = ProviderVersion,
        Status = status,
        ReasonCode = reasonCode,
        Retryable = retryable,
        DegradationMode = ExternalCapabilityDegradationContract.SystemDefaultGraphic,
        FallbackAssetKey = "pos-generic",
        ManualUploadAllowed = true,
        UserMessageCode = "IMAGE_SEARCH_TEMPORARILY_UNAVAILABLE"
    };
}
