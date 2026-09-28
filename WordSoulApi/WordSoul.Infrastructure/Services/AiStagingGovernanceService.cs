using System.Text;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Common;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class AiStagingGovernanceService(
    WordSoulDbContext dbContext,
    ITimeProvider timeProvider) : IAiStagingGovernanceService
{
    public async Task<AiStagingCleanupSummaryDto> RunCleanupAsync(
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.UtcNow;
        var expiring = await dbContext.AiVocabularyContentRecords
            .Include(record => record.Revisions)
            .Where(record => record.ModerationStatus == AiContentModerationStatus.PendingReview &&
                             record.ExpiresAtUtc <= now)
            .OrderBy(record => record.ExpiresAtUtc)
            .Take(AiStagingGovernancePolicy.CleanupBatchSize)
            .ToListAsync(cancellationToken);

        foreach (var record in expiring)
        {
            record.CurrentRevision++;
            record.ModerationStatus = AiContentModerationStatus.Expired;
            record.ArchivedAtUtc = now;
            record.Revisions.Add(new AiVocabularyContentRevision
            {
                RevisionNumber = record.CurrentRevision,
                Action = "EXPIRED",
                ActorUserId = 0,
                CreatedAtUtc = now,
                ContentSnapshotJson = record.CurrentContentJson,
                ContentSha256 = record.CurrentContentSha256
            });
        }

        var purgeBefore = now.AddDays(-AiStagingGovernancePolicy.TerminalRetentionDays);
        var purging = await dbContext.AiVocabularyContentRecords
            .Where(record =>
                (record.ModerationStatus == AiContentModerationStatus.Expired ||
                 record.ModerationStatus == AiContentModerationStatus.Rejected) &&
                record.ArchivedAtUtc != null && record.ArchivedAtUtc <= purgeBefore)
            .OrderBy(record => record.ArchivedAtUtc)
            .Take(AiStagingGovernancePolicy.CleanupBatchSize)
            .ToListAsync(cancellationToken);
        var reclaimedBytes = purging.Sum(EstimateStorageBytes);

        if (purging.Count > 0)
            dbContext.AiVocabularyContentRecords.RemoveRange(purging);

        dbContext.AiContentGovernanceAuditLogs.Add(new AiContentGovernanceAuditLog
        {
            Action = "CLEANUP",
            OccurredAtUtc = now,
            AffectedRecords = expiring.Count + purging.Count,
            StorageBytesReclaimed = reclaimedBytes,
            PolicyVersion = AiStagingGovernancePolicy.Version
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        return new AiStagingCleanupSummaryDto(now, expiring.Count, purging.Count, reclaimedBytes);
    }

    private static long EstimateStorageBytes(AiVocabularyContentRecord record) =>
        Encoding.UTF8.GetByteCount(record.OriginalContentJson) +
        Encoding.UTF8.GetByteCount(record.CurrentContentJson) +
        Encoding.UTF8.GetByteCount(record.Headword) +
        Encoding.UTF8.GetByteCount(record.PartOfSpeech);
}
