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
        AiContentMutationContext mutation,
        AiGeneratedVocabularyDto content,
        CancellationToken cancellationToken = default);

    Task<AiContentModerationDto> ApproveAsync(
        Guid id,
        int actorUserId,
        AiContentMutationContext mutation,
        bool rightsCleared,
        string? approvalNotes,
        CancellationToken cancellationToken = default);

    Task<AiContentModerationDto> RejectAsync(
        Guid id,
        int actorUserId,
        AiContentMutationContext mutation,
        string reason,
        string decisionCategory = "OTHER",
        CancellationToken cancellationToken = default);

    Task<AiContentModerationDto> RefreshAsync(
        Guid id,
        int actorUserId,
        AiContentMutationContext mutation,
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

public interface IAiContentCollaborationService
{
    Task<AiContentCollaborationSnapshotDto> GetAsync(
        Guid recordId, int actorUserId, string? leaseToken = null, CancellationToken cancellationToken = default);
    Task<AiContentCollaborationSnapshotDto> AcquireAsync(
        Guid recordId, int actorUserId, string? leaseToken = null, CancellationToken cancellationToken = default);
    Task<AiContentCollaborationSnapshotDto> HeartbeatAsync(
        Guid recordId, int actorUserId, string? leaseToken, CancellationToken cancellationToken = default);
    Task<AiContentCollaborationSnapshotDto> ReleaseAsync(
        Guid recordId, int actorUserId, string? leaseToken, CancellationToken cancellationToken = default);
    Task<AiContentCollaborationSnapshotDto> ForceReleaseAsync(
        Guid recordId, int actorUserId, string reason, CancellationToken cancellationToken = default);
    Task EnsureMutationAllowedAsync(
        Guid recordId, int actorUserId, string? leaseToken, CancellationToken cancellationToken = default);
}

public interface IAiStagingGovernanceService
{
    Task<AiStagingCleanupSummaryDto> RunCleanupAsync(CancellationToken cancellationToken = default);
}
