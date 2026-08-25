using WordSoul.Domain.Entities;

namespace WordSoul.Application.Interfaces.Repositories;

public interface IPronunciationHistoryAccessRepository
{
    Task AddGrantAsync(PronunciationSupportAccessGrant grant, CancellationToken ct = default);
    Task<PronunciationSupportAccessGrant?> GetOwnedGrantAsync(
        int subjectUserId, Guid grantId, CancellationToken ct = default);
    Task<PronunciationSupportAccessGrant?> GetActiveGrantAsync(
        Guid grantId, int subjectUserId, int vocabularyId, string caseReference,
        DateTime nowUtc, CancellationToken ct = default);
    Task AppendAuditAsync(PronunciationHistoryAccessAudit audit, CancellationToken ct = default);
}
