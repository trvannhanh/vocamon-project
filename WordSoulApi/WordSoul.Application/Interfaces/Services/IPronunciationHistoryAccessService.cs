using WordSoul.Application.DTOs.Pronunciation;

namespace WordSoul.Application.Interfaces.Services;

public static class PronunciationHistoryAccessPolicy
{
    public const string PolicyName = "PronunciationHistorySupportRead";
    public const string PermissionClaimType = "permission";
    public const string Permission = "pronunciation.history.read.support";
}

public interface IPronunciationHistoryAccessService
{
    Task<PronunciationSupportAccessGrantDto> GrantAsync(
        int subjectUserId, int vocabularyId, string caseReference, PronunciationSupportPurpose purpose,
        int durationMinutes, CancellationToken ct = default);
    Task<PronunciationSupportAccessGrantDto> RevokeAsync(
        int subjectUserId, Guid grantId, CancellationToken ct = default);
    Task<PronunciationSupportHistoryDto> GetForSupportAsync(
        int actorUserId, int subjectUserId, int vocabularyId, Guid grantId, string caseReference,
        PronunciationHistoryKind kind, int pageNumber, int pageSize, CancellationToken ct = default);
}
