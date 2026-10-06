using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Common;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M02CrossFunctional")]
public sealed class AiStagingGovernanceServiceTests
{
    private static readonly DateTime Now = new(2026, 9, 28, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Cleanup_ExpiresDuePendingDraftAndWritesAudit()
    {
        await using var db = CreateContext();
        var record = Record(AiContentModerationStatus.PendingReview, Now.AddMinutes(-1));
        db.AiVocabularyContentRecords.Add(record);
        await db.SaveChangesAsync();
        var service = new AiStagingGovernanceService(db, new FixedTimeProvider(Now));

        var result = await service.RunCleanupAsync();

        result.ExpiredDraftsCount.Should().Be(1);
        result.PurgedDraftsCount.Should().Be(0);
        record.ModerationStatus.Should().Be(AiContentModerationStatus.Expired);
        record.ArchivedAtUtc.Should().Be(Now);
        record.Revisions.Last().Action.Should().Be("EXPIRED");
        db.AiContentGovernanceAuditLogs.Should().ContainSingle(log =>
            log.Action == "CLEANUP" && log.AffectedRecords == 1);
    }

    [Fact]
    public async Task Cleanup_PurgesTerminalRecordAfterRetentionButKeepsRejectionBlock()
    {
        await using var db = CreateContext();
        var record = Record(AiContentModerationStatus.Rejected, Now.AddDays(-45));
        record.ArchivedAtUtc = Now.AddDays(-31);
        db.AiVocabularyContentRecords.Add(record);
        db.AiContentRejectionBlocks.Add(new AiContentRejectionBlock
        {
            SourceRecordId = record.Id,
            NormalizedHeadword = "hello",
            PartOfSpeech = "interjection",
            ReasonCode = AiStagingGovernancePolicy.HallucinationReason,
            CreatedAtUtc = Now.AddDays(-31),
            PolicyVersion = AiStagingGovernancePolicy.Version
        });
        await db.SaveChangesAsync();
        var service = new AiStagingGovernanceService(db, new FixedTimeProvider(Now));

        var result = await service.RunCleanupAsync();

        result.PurgedDraftsCount.Should().Be(1);
        result.StorageBytesReclaimed.Should().BeGreaterThan(0);
        db.AiVocabularyContentRecords.Should().BeEmpty();
        db.AiContentRejectionBlocks.Should().ContainSingle();
        db.AiContentGovernanceAuditLogs.Should().ContainSingle(log =>
            log.Action == "CLEANUP" && log.StorageBytesReclaimed > 0);
    }

    private static AiVocabularyContentRecord Record(
        AiContentModerationStatus status,
        DateTime expiresAtUtc) => new()
    {
        RequestedByUserId = 1,
        RequestItemId = "item-001",
        Headword = "hello",
        PartOfSpeech = "interjection",
        OriginalContentJson = "{}",
        CurrentContentJson = "{}",
        OriginalContentSha256 = new string('A', 64),
        CurrentContentSha256 = new string('A', 64),
        ContractVersion = "test",
        ModelName = "fake",
        ModelVersion = "v1",
        PromptTemplateId = "p1",
        QualityPolicyVersion = "q1",
        GeneratedAtUtc = Now.AddDays(-45),
        ExpiresAtUtc = expiresAtUtc,
        ModerationStatus = status,
        Revisions =
        [
            new AiVocabularyContentRevision
            {
                RevisionNumber = 0,
                Action = "GENERATED",
                ActorUserId = 1,
                CreatedAtUtc = Now.AddDays(-45),
                ContentSnapshotJson = "{}",
                ContentSha256 = new string('A', 64)
            }
        ]
    };

    private static WordSoulDbContext CreateContext() => new(
        new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase($"ai-governance-{Guid.NewGuid():N}")
            .Options);

    private sealed class FixedTimeProvider(DateTime utcNow) : ITimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }
}
