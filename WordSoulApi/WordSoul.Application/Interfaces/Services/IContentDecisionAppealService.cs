using WordSoul.Application.DTOs.VocabularySet;

namespace WordSoul.Application.Interfaces.Services;

public interface IContentDecisionAppealService
{
    Task<IReadOnlyList<ContentDecisionAppealDto>> GetQueueAsync(
        int actorUserId, CancellationToken cancellationToken = default);
    Task<ContentDecisionAppealDto> GetAsync(
        Guid appealId, int actorUserId, CancellationToken cancellationToken = default);
    Task<ContentDecisionAppealDto> SubmitAsync(
        Guid contentRecordId,
        int actorUserId,
        SubmitContentDecisionAppealRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ContentDecisionAppealDto> AssignAsync(
        Guid appealId,
        int actorUserId,
        AssignContentDecisionAppealRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ContentDecisionAppealDto> DecideAsync(
        Guid appealId,
        int actorUserId,
        DecideContentDecisionAppealRequestDto request,
        CancellationToken cancellationToken = default);
    Task<ContentDecisionAppealDto> ProvideEvidenceAsync(
        Guid appealId,
        int actorUserId,
        ProvideContentDecisionAppealEvidenceRequestDto request,
        CancellationToken cancellationToken = default);
}
