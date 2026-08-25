using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Domain.Entities;

namespace WordSoul.Infrastructure.Persistence.Repositories;

public sealed class PronunciationHistoryAccessRepository(WordSoulDbContext context)
    : IPronunciationHistoryAccessRepository
{
    private const string GenesisHash = "GENESIS";

    public Task AddGrantAsync(PronunciationSupportAccessGrant grant, CancellationToken ct = default)
    {
        context.PronunciationSupportAccessGrants.Add(grant);
        return Task.CompletedTask;
    }

    public Task<PronunciationSupportAccessGrant?> GetOwnedGrantAsync(
        int subjectUserId, Guid grantId, CancellationToken ct = default) =>
        context.PronunciationSupportAccessGrants.SingleOrDefaultAsync(
            x => x.Id == grantId && x.SubjectUserId == subjectUserId, ct);

    public Task<PronunciationSupportAccessGrant?> GetActiveGrantAsync(
        Guid grantId, int subjectUserId, int vocabularyId, string caseReference,
        DateTime nowUtc, CancellationToken ct = default) =>
        context.PronunciationSupportAccessGrants.AsNoTracking().SingleOrDefaultAsync(x =>
            x.Id == grantId && x.SubjectUserId == subjectUserId && x.VocabularyId == vocabularyId &&
            x.CaseReference == caseReference && x.RevokedAtUtc == null && x.ExpiresAtUtc > nowUtc, ct);

    public async Task AppendAuditAsync(PronunciationHistoryAccessAudit audit, CancellationToken ct = default)
    {
        audit.PreviousEventHash = await context.PronunciationHistoryAccessAudits.AsNoTracking()
            .OrderByDescending(x => x.Id).Select(x => x.EventHash).FirstOrDefaultAsync(ct) ?? GenesisHash;
        var canonical = string.Join('|',
            audit.PreviousEventHash,
            audit.EventId.ToString("N"),
            audit.OccurredAtUtc.ToUniversalTime().ToString("O"),
            audit.ActorUserId,
            audit.SubjectUserId,
            audit.VocabularyId,
            audit.GrantId.ToString("N"),
            audit.ActionId,
            audit.PermissionId,
            audit.CaseReference,
            audit.Purpose,
            audit.DataProfile,
            audit.HistoryKind,
            audit.PageNumber,
            audit.PageSize,
            audit.ReturnedCount,
            audit.Outcome);
        audit.EventHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
        context.PronunciationHistoryAccessAudits.Add(audit);
    }
}
