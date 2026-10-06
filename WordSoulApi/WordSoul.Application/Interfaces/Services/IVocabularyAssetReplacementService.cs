using WordSoul.Application.DTOs.Vocabulary;

namespace WordSoul.Application.Interfaces.Services;

public interface IVocabularyAssetReplacementService
{
    Task<VocabularyAssetReplacementResultDto> ReplaceAsync(
        int vocabularyId,
        int actorUserId,
        ReplaceVocabularyAssetDto request,
        CancellationToken cancellationToken = default);
}
