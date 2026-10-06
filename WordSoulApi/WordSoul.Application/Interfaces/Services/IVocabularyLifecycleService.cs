using WordSoul.Application.DTOs.Vocabulary;

namespace WordSoul.Application.Interfaces.Services;

public interface IVocabularyLifecycleService
{
    Task<VocabularyImpactDto> ScanImpactAsync(int sourceVocabularyId, CancellationToken cancellationToken = default);
    Task<VocabularyLifecycleResultDto> DeprecateAsync(int sourceVocabularyId, int actorUserId, VocabularyLifecycleMutationDto request, CancellationToken cancellationToken = default);
    Task<VocabularyLifecycleResultDto> MergeAsync(int sourceVocabularyId, int actorUserId, VocabularyLifecycleMutationDto request, CancellationToken cancellationToken = default);
    Task<VocabularyLifecycleResultDto> ReplaceInSetAsync(int sourceVocabularyId, int vocabularySetId, int actorUserId, ReplaceVocabularyInSetDto request, CancellationToken cancellationToken = default);
    Task<VocabularyLifecycleResultDto> RestoreAsync(int sourceVocabularyId, int actorUserId, VocabularyLifecycleMutationDto request, CancellationToken cancellationToken = default);
}
