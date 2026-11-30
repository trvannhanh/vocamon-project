using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.ExternalServices;

public sealed class GeminiImageGenerationService : IAiImageGenerationService
{
    private static readonly HashSet<string> AllowedAspectRatios = new(StringComparer.Ordinal)
    {
        "1:1", "16:9", "9:16", "4:3", "3:4"
    };

    private static readonly HashSet<string> AllowedImageSizes = new(StringComparer.OrdinalIgnoreCase)
    {
        "1K", "2K", "4K"
    };

    private static readonly HashSet<string> AllowedReferenceMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png", "image/jpeg", "image/webp"
    };

    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _geminiOptions;
    private readonly AiMetricsOptions _metricsOptions;
    private readonly ILogger<GeminiImageGenerationService> _logger;

    public AiVocabularyGenerationProfile GenerationProfile { get; }

    public GeminiImageGenerationService(
        HttpClient httpClient,
        IOptions<GeminiOptions> geminiOptions,
        IOptions<AiMetricsOptions> metricsOptions,
        ILogger<GeminiImageGenerationService> logger)
    {
        _httpClient = httpClient;
        _geminiOptions = geminiOptions.Value;
        _metricsOptions = metricsOptions.Value;
        _logger = logger;
        GeminiHttpClientHelper.ValidateKeyAndSafety(_geminiOptions);

        if (string.IsNullOrWhiteSpace(_geminiOptions.ImageModel))
            throw new InvalidOperationException("GeminiApi:ImageModel is not configured.");

        GenerationProfile = new AiVocabularyGenerationProfile(
            GeminiHttpClientHelper.ProviderCode,
            _geminiOptions.ImageModel,
            "IMAGE-GEN-1.0",
            AiMediaContract.Version,
            "MEDIA-SAFETY-1.0");
    }

    public async Task<AiImageGenerationResultDto> GenerateImageAsync(
        AiImageGenerationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Prompt) || request.Prompt.Trim().Length > 2000)
            throw new ArgumentException("Prompt must be between 1 and 2000 characters.", nameof(request));

        var aspectRatio = AllowedAspectRatios.Contains(request.AspectRatio) ? request.AspectRatio : "1:1";
        var imageSize = AllowedImageSizes.Contains(request.ImageSize) ? request.ImageSize.ToUpperInvariant() : "1K";

        var parts = new List<object>();
        if (request.ReferenceImages is { Count: > 0 })
        {
            if (request.ReferenceImages.Count > 14)
                throw new ArgumentException("At most 14 reference images are supported.", nameof(request));

            foreach (var reference in request.ReferenceImages)
            {
                if (string.IsNullOrWhiteSpace(reference.Base64Data) ||
                    !AllowedReferenceMimeTypes.Contains(reference.MimeType))
                    throw new ArgumentException("Reference image must specify a valid image MIME type and Base64 data.");

                parts.Add(new
                {
                    inlineData = new
                    {
                        mimeType = reference.MimeType.ToLowerInvariant(),
                        data = reference.Base64Data.Trim()
                    }
                });
            }
        }

        parts.Add(new { text = request.Prompt.Trim() });

        var payload = new
        {
            safetySettings = GeminiHttpClientHelper.BuildSafetySettings(_geminiOptions.SafetyThreshold),
            contents = new[] { new { parts = parts.ToArray() } },
            generationConfig = new
            {
                responseModalities = new[] { "IMAGE", "TEXT" },
                imageGenerationConfig = new
                {
                    aspectRatio,
                    imageSize
                }
            }
        };

        var url = $"{GeminiHttpClientHelper.BaseUrl}/models/{_geminiOptions.ImageModel}:generateContent";
        var (ok, _, body) = await GeminiHttpClientHelper.PostJsonAsync(
            _httpClient, url, _geminiOptions.ApiKey, payload, _logger, cancellationToken);
        if (!ok)
        {
            return new AiImageGenerationResultDto
            {
                ProviderCode = GeminiHttpClientHelper.ProviderCode,
                ModelVersion = _geminiOptions.ImageModel,
                Status = AiMediaContract.ProviderUnavailable,
                ReasonCode = "AI_IMAGE_PROVIDER_UNAVAILABLE",
                DegradationMode = ExternalCapabilityDegradationContract.SystemDefaultGraphic,
                UserMessageCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable
            };
        }

        return ParseImageResponse(body);
    }

    private AiImageGenerationResultDto ParseImageResponse(string responseJson)
    {
        try
        {
            using var document = JsonDocument.Parse(responseJson);
            if (GeminiHttpClientHelper.IsPromptBlocked(document.RootElement))
            {
                return new AiImageGenerationResultDto
                {
                    ProviderCode = GeminiHttpClientHelper.ProviderCode,
                    ModelVersion = _geminiOptions.ImageModel,
                    Status = AiMediaContract.SafetyRejected,
                    IsSafetyRejected = true,
                    ReasonCode = "PROVIDER_PROMPT_BLOCKED",
                    DegradationMode = ExternalCapabilityDegradationContract.SystemDefaultGraphic
                };
            }

            var candidate = document.RootElement.GetProperty("candidates")[0];
            if (GeminiHttpClientHelper.IsSafetyRejectedCandidate(candidate))
            {
                return new AiImageGenerationResultDto
                {
                    ProviderCode = GeminiHttpClientHelper.ProviderCode,
                    ModelVersion = _geminiOptions.ImageModel,
                    Status = AiMediaContract.SafetyRejected,
                    IsSafetyRejected = true,
                    ReasonCode = "PROVIDER_SAFETY_RATING_REJECTED",
                    DegradationMode = ExternalCapabilityDegradationContract.SystemDefaultGraphic
                };
            }

            var parts = candidate.GetProperty("content").GetProperty("parts");
            foreach (var part in parts.EnumerateArray())
            {
                if (!part.TryGetProperty("inlineData", out var inlineData))
                    continue;

                var data = inlineData.GetProperty("data").GetString();
                if (string.IsNullOrWhiteSpace(data))
                    continue;

                var mimeType = inlineData.TryGetProperty("mimeType", out var mimeProp)
                    ? mimeProp.GetString() ?? "image/png"
                    : "image/png";

                return new AiImageGenerationResultDto
                {
                    ProviderCode = GeminiHttpClientHelper.ProviderCode,
                    ModelVersion = _geminiOptions.ImageModel,
                    Status = AiMediaContract.Succeeded,
                    MimeType = mimeType,
                    ImageBytes = Convert.FromBase64String(data),
                    EstimatedCostMicroUsd = _metricsOptions.ImageGenerationMicroUsd
                };
            }

            return new AiImageGenerationResultDto
            {
                ProviderCode = GeminiHttpClientHelper.ProviderCode,
                ModelVersion = _geminiOptions.ImageModel,
                Status = AiMediaContract.MalformedResponse,
                ReasonCode = "AI_IMAGE_PAYLOAD_MISSING",
                DegradationMode = ExternalCapabilityDegradationContract.SystemDefaultGraphic
            };
        }
        catch (Exception exception) when (exception is JsonException or FormatException or KeyNotFoundException or IndexOutOfRangeException)
        {
            _logger.LogWarning("Nano Banana 2.1 response failed parsing");
            return new AiImageGenerationResultDto
            {
                ProviderCode = GeminiHttpClientHelper.ProviderCode,
                ModelVersion = _geminiOptions.ImageModel,
                Status = AiMediaContract.MalformedResponse,
                ReasonCode = "AI_IMAGE_RESPONSE_MALFORMED",
                DegradationMode = ExternalCapabilityDegradationContract.SystemDefaultGraphic
            };
        }
    }
}
