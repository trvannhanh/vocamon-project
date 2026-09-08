using WordSoul.Application.DTOs.Vocabulary;

namespace WordSoul.Application.Interfaces.Services;

public interface IAiVocabularyContentService
{
    Task<AiVocabularyGenerationResultDto> GenerateVocabularyMetadataAsync(
        IReadOnlyList<AiVocabularyGenerationItemDto> items,
        CancellationToken cancellationToken = default);
}
