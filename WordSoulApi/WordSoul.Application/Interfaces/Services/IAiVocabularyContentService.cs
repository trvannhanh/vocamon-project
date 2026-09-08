using WordSoul.Application.DTOs.Vocabulary;

namespace WordSoul.Application.Interfaces.Services;

public interface IAiVocabularyContentService
{
    AiVocabularyGenerationProfile GenerationProfile { get; }

    Task<AiVocabularyGenerationResultDto> GenerateVocabularyMetadataAsync(
        IReadOnlyList<AiVocabularyGenerationItemDto> items,
        CancellationToken cancellationToken = default);
}
