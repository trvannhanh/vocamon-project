using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Exceptions;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Policies;

public static class PreAiContentReusePolicy
{
    public const string Version = "M02-CONTENT-REUSE-PRE-AI-1.1";
    public const string None = "NONE";
    public const string DatabaseExact = "DATABASE_EXACT";
    public const string SemanticCache = "SEMANTIC_CACHE";
    public const string ReuseAsIs = "REUSE_AS_IS";
    public const string CallAi = "CALL_AI";
    public const string CallAiForNewSense = "CALL_AI_FOR_NEW_SENSE";
    public const string SelectSense = "SELECT_SENSE";
    public const string DifferentPartOfSpeech = "DATABASE_DIFFERENT_PART_OF_SPEECH";
    public const string AmbiguousPartOfSpeech = "DATABASE_AMBIGUOUS_PART_OF_SPEECH";
    public const string CatalogMiss = "CATALOG_MISS";
    public const string CacheHit = "SEMANTIC_CACHE_HIT";
    public const string CacheMiss = "SEMANTIC_CACHE_MISS";
    public const string RequiresDisambiguation = "REQUIRES_DISAMBIGUATION";

    private static readonly IReadOnlyDictionary<string, PartOfSpeech> PartOfSpeechMap =
        Enum.GetValues<PartOfSpeech>().ToDictionary(
            value => value.ToString().ToLowerInvariant(),
            value => value,
            StringComparer.Ordinal);

    public static IReadOnlyList<NormalizedAiPreviewItem> ValidateAndNormalize(AiPreviewRequestDto request)
    {
        var items = request.Items ?? [];
        var words = request.Words ?? [];
        if (items.Count > 0 && words.Count > 0)
            throw new BadRequestException("Provide either items or words, not both.");

        var rawItems = items.Count > 0
            ? items.Select(item => (item.Word, item.PartOfSpeech)).ToList()
            : words.Select(word => (word, (string?)null)).ToList();

        if (rawItems.Count > AiPreviewRequestPolicy.MaxItems)
            throw new AiPreviewBatchSizeExceededException(rawItems.Count, AiPreviewRequestPolicy.MaxItems);

        if (rawItems.Count == 0)
            throw new BadRequestException("At least one word is required.");

        return rawItems.Select(item =>
        {
            var word = AiPreviewRequestPolicy.ValidateAndNormalize([item.Item1]).Single();
            var partOfSpeech = NormalizePartOfSpeech(item.Item2);
            return new NormalizedAiPreviewItem(word, partOfSpeech);
        }).ToList();
    }

    public static CatalogReuseDecision ResolveCatalog(
        NormalizedAiPreviewItem request,
        IReadOnlyList<Vocabulary> candidates)
    {
        var approved = candidates
            .Where(candidate => candidate.PublicationStatus == VocabularyPublicationStatus.Published &&
                                candidate.PartOfSpeech.HasValue &&
                                !string.IsNullOrWhiteSpace(candidate.Meaning))
            .OrderBy(candidate => candidate.CreatorId.HasValue)
            .ThenBy(candidate => candidate.Id)
            .ToList();
        var definitions = approved.Select(ToDefinition).ToList();

        if (approved.Count == 0)
            return new CatalogReuseDecision(null, CallAi, CatalogMiss, definitions);

        if (request.PartOfSpeech != "any")
        {
            var target = PartOfSpeechMap[request.PartOfSpeech];
            var exact = approved.Where(candidate => candidate.PartOfSpeech == target).ToList();
            if (exact.Count == 0)
                return new CatalogReuseDecision(null, CallAiForNewSense, DifferentPartOfSpeech, definitions);
            return HasSingleMeaning(exact)
                ? new CatalogReuseDecision(exact[0], ReuseAsIs, DatabaseExact, definitions)
                : new CatalogReuseDecision(null, SelectSense, AmbiguousPartOfSpeech, definitions);
        }

        return HasSingleMeaning(approved)
            ? new CatalogReuseDecision(approved[0], ReuseAsIs, DatabaseExact, definitions)
            : new CatalogReuseDecision(null, SelectSense, AmbiguousPartOfSpeech, definitions);
    }

    public static string NormalizePartOfSpeech(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "any";
        var normalized = value.Trim().ToLowerInvariant();
        if (!PartOfSpeechMap.ContainsKey(normalized))
            throw new BadRequestException($"Unsupported part of speech '{value}'.");
        return normalized;
    }

    private static ExistingDefinitionSummaryDto ToDefinition(Vocabulary vocabulary) => new()
    {
        VocabularyId = vocabulary.Id,
        PartOfSpeech = vocabulary.PartOfSpeech?.ToString().ToLowerInvariant() ?? string.Empty,
        MeaningVi = vocabulary.Meaning ?? string.Empty
    };

    private static bool HasSingleMeaning(IReadOnlyList<Vocabulary> candidates) =>
        candidates
            .Select(candidate => new
            {
                candidate.PartOfSpeech,
                Meaning = candidate.Meaning!.Trim().ToLowerInvariant()
            })
            .Distinct()
            .Count() == 1;
}

public sealed record NormalizedAiPreviewItem(string Word, string PartOfSpeech)
{
    public string Identity => $"{Word}|{PartOfSpeech}";
}

public sealed record CatalogReuseDecision(
    Vocabulary? ReusedVocabulary,
    string Recommendation,
    string ReasonCode,
    IReadOnlyList<ExistingDefinitionSummaryDto> ExistingDefinitions);
