using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.ExternalServices;

public sealed class GeminiMusicGenerationService : IAiMusicGenerationService
{
    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _geminiOptions;
    private readonly AiMetricsOptions _metricsOptions;
    private readonly ILogger<GeminiMusicGenerationService> _logger;

    public AiVocabularyGenerationProfile GenerationProfile { get; }

    public GeminiMusicGenerationService(
        HttpClient httpClient,
        IOptions<GeminiOptions> geminiOptions,
        IOptions<AiMetricsOptions> metricsOptions,
        ILogger<GeminiMusicGenerationService> logger)
    {
        _httpClient = httpClient;
        _geminiOptions = geminiOptions.Value;
        _metricsOptions = metricsOptions.Value;
        _logger = logger;
        GeminiHttpClientHelper.ValidateKeyAndSafety(_geminiOptions);

        if (string.IsNullOrWhiteSpace(_geminiOptions.MusicModel))
            throw new InvalidOperationException("GeminiApi:MusicModel is not configured.");

        GenerationProfile = new AiVocabularyGenerationProfile(
            GeminiHttpClientHelper.ProviderCode,
            _geminiOptions.MusicModel,
            "MUSIC-GEN-1.0",
            AiMediaContract.Version,
            "MEDIA-SAFETY-1.0");
    }

    public async Task<AiMusicGenerationResultDto> GenerateMusicAsync(
        AiMusicGenerationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Prompt) || request.Prompt.Trim().Length > 2000)
            throw new ArgumentException("Prompt must be between 1 and 2000 characters.", nameof(request));

        var model = request.UseClipPreview && !string.IsNullOrWhiteSpace(_geminiOptions.MusicClipModel)
            ? _geminiOptions.MusicClipModel
            : _geminiOptions.MusicModel;

        var payload = new
        {
            model,
            input = request.Prompt.Trim(),
            store = false
        };

        var url = $"{GeminiHttpClientHelper.BaseUrl}/interactions";
        var (ok, _, body) = await GeminiHttpClientHelper.PostJsonAsync(
            _httpClient, url, _geminiOptions.ApiKey, payload, _logger, cancellationToken);
        if (!ok)
        {
            return new AiMusicGenerationResultDto
            {
                ProviderCode = GeminiHttpClientHelper.ProviderCode,
                ModelVersion = model,
                Status = AiMediaContract.ProviderUnavailable,
                ReasonCode = "AI_MUSIC_PROVIDER_UNAVAILABLE",
                DegradationMode = ExternalCapabilityDegradationContract.ManualEntryOnly,
                UserMessageCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable
            };
        }

        return ParseInteractionResponse(body, model);
    }

    private AiMusicGenerationResultDto ParseInteractionResponse(string responseJson, string model)
    {
        try
        {
            using var document = JsonDocument.Parse(responseJson);
            var root = document.RootElement;

            string? audioBase64 = null;
            string mimeType = "audio/mp3";
            string? lyricsText = null;

            if (root.TryGetProperty("output_audio", out var outputAudio) &&
                outputAudio.ValueKind == JsonValueKind.Object &&
                outputAudio.TryGetProperty("data", out var directData))
            {
                audioBase64 = directData.GetString();
                if (outputAudio.TryGetProperty("mimeType", out var directMime) &&
                    !string.IsNullOrWhiteSpace(directMime.GetString()))
                    mimeType = directMime.GetString()!;
            }

            if (root.TryGetProperty("output_text", out var outputText) &&
                outputText.ValueKind == JsonValueKind.String)
                lyricsText = outputText.GetString();

            if (audioBase64 is null && root.TryGetProperty("outputs", out var outputs) &&
                outputs.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in outputs.EnumerateArray())
                {
                    if (item.TryGetProperty("type", out var typeProp) &&
                        string.Equals(typeProp.GetString(), "text", StringComparison.OrdinalIgnoreCase) &&
                        item.TryGetProperty("text", out var txt))
                    {
                        lyricsText ??= txt.GetString();
                        continue;
                    }

                    if (item.TryGetProperty("data", out var itemData) &&
                        !string.IsNullOrWhiteSpace(itemData.GetString()))
                    {
                        audioBase64 = itemData.GetString();
                        if (item.TryGetProperty("mime_type", out var snakeMime) &&
                            !string.IsNullOrWhiteSpace(snakeMime.GetString()))
                            mimeType = snakeMime.GetString()!;
                        else if (item.TryGetProperty("mimeType", out var camelMime) &&
                                 !string.IsNullOrWhiteSpace(camelMime.GetString()))
                            mimeType = camelMime.GetString()!;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(audioBase64))
            {
                return new AiMusicGenerationResultDto
                {
                    ProviderCode = GeminiHttpClientHelper.ProviderCode,
                    ModelVersion = model,
                    Status = AiMediaContract.MalformedResponse,
                    ReasonCode = "AI_MUSIC_PAYLOAD_MISSING",
                    DegradationMode = ExternalCapabilityDegradationContract.ManualEntryOnly
                };
            }

            return new AiMusicGenerationResultDto
            {
                ProviderCode = GeminiHttpClientHelper.ProviderCode,
                ModelVersion = model,
                Status = AiMediaContract.Succeeded,
                MimeType = mimeType,
                AudioBytes = Convert.FromBase64String(audioBase64),
                LyricsText = lyricsText?.Trim(),
                EstimatedCostMicroUsd = _metricsOptions.MusicGenerationMicroUsd
            };
        }
        catch (Exception exception) when (exception is JsonException or FormatException)
        {
            _logger.LogWarning("Lyria 3.5 interaction response failed parsing");
            return new AiMusicGenerationResultDto
            {
                ProviderCode = GeminiHttpClientHelper.ProviderCode,
                ModelVersion = model,
                Status = AiMediaContract.MalformedResponse,
                ReasonCode = "AI_MUSIC_RESPONSE_MALFORMED",
                DegradationMode = ExternalCapabilityDegradationContract.ManualEntryOnly
            };
        }
    }
}
