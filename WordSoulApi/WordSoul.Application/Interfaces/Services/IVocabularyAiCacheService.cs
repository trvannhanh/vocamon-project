using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;

namespace WordSoul.Application.Interfaces.Services;

public static class AiVocabularySemanticCacheContract
{
    public const string Version = "M12-AI-SEMANTIC-CACHE-1.0";
    public const string Hit = "HIT";
    public const string Miss = "MISS";
    public const string Stale = "STALE";
    public const string Degraded = "DEGRADED";
}

/// <summary>
/// Server-owned semantic identity. The default selector means the primary dictionary sense
/// produced by the pinned generation profile; it is distinct from a POS-specific request.
/// </summary>
public sealed record AiVocabularySemanticCacheRequest(
    string Headword,
    string TargetCulture,
    string PartOfSpeech,
    string SenseKey,
    AiVocabularyGenerationProfile GenerationProfile);

public sealed record AiVocabularySemanticCacheReadResult(
    string Status,
    VocabularyPreviewDto? Preview = null,
    DateTime? StoredAtUtc = null,
    string? ReasonCode = null);

public interface IVocabularyAiCacheService
{
    Task<AiVocabularySemanticCacheReadResult> GetAsync(
        AiVocabularySemanticCacheRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> SetAsync(
        AiVocabularySemanticCacheRequest request,
        VocabularyPreviewDto preview,
        CancellationToken cancellationToken = default);

    Task InvalidateAsync(
        AiVocabularySemanticCacheRequest request,
        CancellationToken cancellationToken = default);
}
