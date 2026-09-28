using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;

namespace WordSoul.Application.Interfaces.Services;

public interface IAiContentModerationService
{
    Task<Guid> StageAsync(
        int requestedByUserId,
        string requestItemId,
        VocabularyPreviewDto preview,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AiContentModerationDto>> GetPendingAsync(
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<AiContentModerationDto> EditAsync(
        Guid id,
        int actorUserId,
        int expectedRevision,
        AiGeneratedVocabularyDto content,
        CancellationToken cancellationToken = default);

    Task<AiContentModerationDto> ApproveAsync(
        Guid id,
        int actorUserId,
        int expectedRevision,
        bool rightsCleared,
        string? approvalNotes,
        CancellationToken cancellationToken = default);

    Task<AiContentModerationDto> RejectAsync(
        Guid id,
        int actorUserId,
        int expectedRevision,
        string reason,
        CancellationToken cancellationToken = default);

    Task<AiContentModerationDto> RefreshAsync(
        Guid id,
        int actorUserId,
        int expectedRevision,
        CancellationToken cancellationToken = default);

    Task<bool> IsGenerationBlockedAsync(
        string headword,
        string? partOfSpeech,
        CancellationToken cancellationToken = default);

    Task<AiGeneratedVocabularyDto> ResolveApprovedContentAsync(
        Guid id,
        int requestedByUserId,
        CancellationToken cancellationToken = default);

    Task LinkVocabularyAsync(Guid id, int vocabularyId, CancellationToken cancellationToken = default);
    Task EnsureVocabularyIsNotAiManagedAsync(int vocabularyId, CancellationToken cancellationToken = default);
}

public interface IAiStagingGovernanceService
{
    Task<AiStagingCleanupSummaryDto> RunCleanupAsync(CancellationToken cancellationToken = default);
}
