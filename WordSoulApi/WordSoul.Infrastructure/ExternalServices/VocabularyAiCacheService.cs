using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.ExternalServices;

/// <summary>
/// Redis-backed, version-pinned semantic cache. Runtime keys are prefixed with "wordsoul:"
/// by the IDistributedCache registration and contain no headword, user ID or request metadata.
/// </summary>
public sealed partial class VocabularyAiCacheService : IVocabularyAiCacheService
{
    private static readonly TimeSpan Ttl = TimeSpan.FromDays(30);
    private const string InvalidationChannel = "wordsoul:ai:vocab:invalidate";
    private readonly IDistributedCache _cache;
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<VocabularyAiCacheService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public VocabularyAiCacheService(
        IDistributedCache cache,
        IConnectionMultiplexer redis,
        ILogger<VocabularyAiCacheService> logger)
    {
        _cache = cache;
        _redis = redis;
        _logger = logger;
    }

    public async Task<AiVocabularySemanticCacheReadResult> GetAsync(
        AiVocabularySemanticCacheRequest request,
        CancellationToken cancellationToken = default)
    {
        var identity = BuildIdentity(request);
        try
        {
            var json = await _cache.GetStringAsync(identity.CacheKey, cancellationToken);
            if (json is null)
                return new(AiVocabularySemanticCacheContract.Miss);

            CacheEnvelope? envelope;
            try
            {
                envelope = JsonSerializer.Deserialize<CacheEnvelope>(json, JsonOptions);
            }
            catch (JsonException)
            {
                envelope = null;
            }

            if (!IsCurrent(envelope, identity, request, DateTime.UtcNow))
            {
                await RemoveStaleEntryAsync(identity.CacheKey, cancellationToken);
                return new(
                    AiVocabularySemanticCacheContract.Stale,
                    ReasonCode: "AI_CACHE_ENVELOPE_STALE");
            }

            return new(
                AiVocabularySemanticCacheContract.Hit,
                ToPreview(envelope!),
                envelope!.StoredAtUtc);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "AI semantic cache read unavailable; provider fallback required");
            return new(
                AiVocabularySemanticCacheContract.Degraded,
                ReasonCode: "AI_CACHE_UNAVAILABLE");
        }
    }

    public async Task<bool> SetAsync(
        AiVocabularySemanticCacheRequest request,
        VocabularyPreviewDto preview,
        CancellationToken cancellationToken = default)
    {
        var identity = BuildIdentity(request);
        if (!CanCache(preview, request))
        {
            _logger.LogWarning("AI semantic cache rejected an incomplete or mismatched preview");
            return false;
        }

        var storedAtUtc = DateTime.UtcNow;
        var envelope = new CacheEnvelope
        {
            CacheContractVersion = AiVocabularySemanticCacheContract.Version,
            SemanticDigest = identity.SemanticDigest,
            StoredAtUtc = storedAtUtc,
            ExpiresAtUtc = storedAtUtc.Add(Ttl),
            ProviderCode = preview.AiProviderCode!,
            ModelVersion = preview.AiModelVersion!,
            PromptVersion = preview.AiPromptVersion!,
            ContentContractVersion = preview.AiContractVersion!,
            QualityPolicyVersion = preview.AiQualityPolicyVersion!,
            Content = new CacheContent
            {
                Word = preview.Word,
                Meaning = preview.Meaning,
                Pronunciation = preview.Pronunciation,
                PartOfSpeech = preview.PartOfSpeech,
                CefrLevel = preview.CefrLevel,
                Description = preview.Description,
                ExampleSentence = preview.ExampleSentence,
                Status = preview.AiStatus!,
                Confidence = preview.AiConfidence,
                QualityFlags = preview.AiQualityFlags.ToArray(),
                GeneratedAtUtc = preview.AiGeneratedAtUtc!.Value,
                GenerationCostTokens = preview.AiGenerationCostTokens!.Value
            }
        };

        try
        {
            await _cache.SetStringAsync(
                identity.CacheKey,
                JsonSerializer.Serialize(envelope, JsonOptions),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = Ttl },
                cancellationToken);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "AI semantic cache write unavailable; generated result remains uncached");
            return false;
        }
    }

    public async Task InvalidateAsync(
        AiVocabularySemanticCacheRequest request,
        CancellationToken cancellationToken = default)
    {
        var identity = BuildIdentity(request);
        try
        {
            await _cache.RemoveAsync(identity.CacheKey, cancellationToken);
            await _redis.GetSubscriber().PublishAsync(
                RedisChannel.Literal(InvalidationChannel),
                identity.CacheKey);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "AI semantic cache invalidation unavailable");
            throw new InvalidOperationException("AI_CACHE_INVALIDATION_UNAVAILABLE", exception);
        }
    }

    /// <summary>Returns the IDistributedCache key before the configured "wordsoul:" instance prefix.</summary>
    public static string BuildCacheKey(AiVocabularySemanticCacheRequest request) =>
        BuildIdentity(request).CacheKey;

    private async Task RemoveStaleEntryAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            await _cache.RemoveAsync(key, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogDebug(exception, "Could not remove stale AI semantic cache entry");
        }
    }

    private static bool CanCache(
        VocabularyPreviewDto preview,
        AiVocabularySemanticCacheRequest request)
    {
        var profile = request.GenerationProfile;
        return preview.IsAiGenerated &&
               preview.AiStatus == AiVocabularyContentContract.Succeeded &&
               !preview.AiSafetyRejected &&
               preview.AiGeneratedAtUtc is not null &&
               preview.AiGenerationCostTokens is >= 0 &&
               Normalize(preview.Word) == Normalize(request.Headword) &&
               IsPartOfSpeechCompatible(request.PartOfSpeech, preview.PartOfSpeech) &&
               preview.AiProviderCode == profile.ProviderCode &&
               preview.AiModelVersion == profile.ModelVersion &&
               preview.AiPromptVersion == profile.PromptVersion &&
               preview.AiContractVersion == profile.ContractVersion &&
               preview.AiQualityPolicyVersion == profile.QualityPolicyVersion;
    }

    private static bool IsCurrent(
        CacheEnvelope? envelope,
        CacheIdentity identity,
        AiVocabularySemanticCacheRequest request,
        DateTime nowUtc)
    {
        var profile = request.GenerationProfile;
        return envelope is not null &&
        envelope.CacheContractVersion == AiVocabularySemanticCacheContract.Version &&
        envelope.SemanticDigest == identity.SemanticDigest &&
        envelope.ExpiresAtUtc > nowUtc &&
        envelope.ProviderCode == profile.ProviderCode &&
        envelope.ModelVersion == profile.ModelVersion &&
        envelope.PromptVersion == profile.PromptVersion &&
        envelope.ContentContractVersion == profile.ContractVersion &&
        envelope.QualityPolicyVersion == profile.QualityPolicyVersion &&
        envelope.Content is not null &&
        envelope.Content.Status == AiVocabularyContentContract.Succeeded &&
        IsPartOfSpeechCompatible(request.PartOfSpeech, envelope.Content.PartOfSpeech);
    }

    private static bool IsPartOfSpeechCompatible(string requested, string? actual) =>
        Normalize(requested) == "any" || Normalize(requested) == Normalize(actual ?? string.Empty);

    private static CacheIdentity BuildIdentity(AiVocabularySemanticCacheRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.GenerationProfile);

        var culture = NormalizeToken(request.TargetCulture, "target culture");
        var partOfSpeech = NormalizeToken(request.PartOfSpeech, "part of speech");
        var sense = Normalize(request.SenseKey);
        var headword = Normalize(request.Headword);
        if (headword.Length == 0 || sense.Length == 0)
            throw new ArgumentException("Headword and sense key are required.");

        var profile = request.GenerationProfile;
        var canonical = string.Join('\n',
            headword,
            culture,
            partOfSpeech,
            sense,
            AiVocabularySemanticCacheContract.Version,
            profile.ProviderCode,
            profile.ModelVersion,
            profile.PromptVersion,
            profile.ContractVersion,
            profile.QualityPolicyVersion);
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
        return new CacheIdentity($"ai:vocab:{culture}:{partOfSpeech}:{digest}", digest);
    }

    private static string Normalize(string value) =>
        (value ?? string.Empty).Trim().Normalize(NormalizationForm.FormKC).ToLowerInvariant();

    private static string NormalizeToken(string value, string fieldName)
    {
        var normalized = Normalize(value);
        if (!SafeToken().IsMatch(normalized))
            throw new ArgumentException($"Invalid {fieldName}.");
        return normalized;
    }

    private static VocabularyPreviewDto ToPreview(CacheEnvelope envelope) => new()
    {
        IsAiGenerated = true,
        Word = envelope.Content.Word,
        Meaning = envelope.Content.Meaning,
        Pronunciation = envelope.Content.Pronunciation,
        PartOfSpeech = envelope.Content.PartOfSpeech,
        CefrLevel = envelope.Content.CefrLevel,
        Description = envelope.Content.Description,
        ExampleSentence = envelope.Content.ExampleSentence,
        AiStatus = envelope.Content.Status,
        AiConfidence = envelope.Content.Confidence,
        AiContractVersion = envelope.ContentContractVersion,
        AiProviderCode = envelope.ProviderCode,
        AiModelVersion = envelope.ModelVersion,
        AiPromptVersion = envelope.PromptVersion,
        AiQualityPolicyVersion = envelope.QualityPolicyVersion,
        AiQualityFlags = envelope.Content.QualityFlags,
        AiGeneratedAtUtc = envelope.Content.GeneratedAtUtc,
        AiGenerationCostTokens = envelope.Content.GenerationCostTokens
    };

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,31}$", RegexOptions.CultureInvariant)]
    private static partial Regex SafeToken();

    private sealed record CacheIdentity(string CacheKey, string SemanticDigest);

    private sealed class CacheEnvelope
    {
        public string CacheContractVersion { get; init; } = string.Empty;
        public string SemanticDigest { get; init; } = string.Empty;
        public DateTime StoredAtUtc { get; init; }
        public DateTime ExpiresAtUtc { get; init; }
        public string ProviderCode { get; init; } = string.Empty;
        public string ModelVersion { get; init; } = string.Empty;
        public string PromptVersion { get; init; } = string.Empty;
        public string ContentContractVersion { get; init; } = string.Empty;
        public string QualityPolicyVersion { get; init; } = string.Empty;
        public CacheContent Content { get; init; } = new();
    }

    private sealed class CacheContent
    {
        public string Word { get; init; } = string.Empty;
        public string? Meaning { get; init; }
        public string? Pronunciation { get; init; }
        public string? PartOfSpeech { get; init; }
        public string? CefrLevel { get; init; }
        public string? Description { get; init; }
        public string? ExampleSentence { get; init; }
        public string Status { get; init; } = string.Empty;
        public decimal? Confidence { get; init; }
        public string[] QualityFlags { get; init; } = [];
        public DateTime GeneratedAtUtc { get; init; }
        public int GenerationCostTokens { get; init; }
    }
}
