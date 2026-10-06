using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.IntegrationTests.Services;

[Trait("Suite", "M02CrossFunctional")]
public sealed class ContentDecisionAppealServiceTests : IntegrationTestBase
{
    [Fact]
    public async Task RelationalLifecycle_PersistsUniqueAppealAndAppendOnlyEvents()
    {
        _context.Users.AddRange(
            new User { Id = 501, Email = "owner-appeal@test.local", Role = UserRole.User },
            new User { Id = 502, Email = "moderator-appeal@test.local", Role = UserRole.Admin },
            new User { Id = 503, Email = "reviewer-appeal@test.local", Role = UserRole.Admin });
        var record = RejectedRecord();
        _context.AiVocabularyContentRecords.Add(record);
        await _context.SaveChangesAsync();
        var service = new ContentDecisionAppealService(_context);
        var submission = new SubmitContentDecisionAppealRequestDto
        {
            Reason = "The rejection overlooked verifiable ownership evidence attached here.",
            RightsEvidenceId = "rights-ledger-501"
        };

        var submitted = await service.SubmitAsync(record.Id, 501, submission);
        var replay = await service.SubmitAsync(record.Id, 501, submission);
        await service.AssignAsync(submitted.Id, 502,
            new AssignContentDecisionAppealRequestDto { ReviewerUserId = 503, ExpectedVersion = 1 });
        var resolved = await service.DecideAsync(submitted.Id, 503,
            new DecideContentDecisionAppealRequestDto
            {
                Resolution = ContentDecisionAppealResolution.Reject,
                ReviewerNotes = "The submitted evidence does not establish redistribution rights.",
                ExpectedVersion = 2
            });

        replay.Id.Should().Be(submitted.Id);
        resolved.State.Should().Be(ContentAppealRecordState.AppealRejected);
        (await _context.ContentDecisionAppeals.CountAsync()).Should().Be(1);
        (await _context.ContentDecisionAppealEvents
            .OrderBy(x => x.Id).Select(x => x.Action).ToListAsync())
            .Should().Equal("SUBMITTED", "REVIEWER_ASSIGNED", "REJECT");
        (await _context.AiVocabularyContentRecords.SingleAsync()).ModerationStatus
            .Should().Be(AiContentModerationStatus.Rejected);
    }

    [Fact]
    public async Task RelationalVersionToken_AllowsOnlyOneWriterFromTwoContexts()
    {
        var connectionString = $"Data Source=appeal-cas-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        await using var anchor = new SqliteConnection(connectionString);
        await anchor.OpenAsync();
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseSqlite(connectionString).Options;
        var appealId = Guid.NewGuid();
        await using (var setup = new WordSoulDbContext(options))
        {
            await setup.Database.EnsureCreatedAsync();
            setup.ContentDecisionAppeals.Add(new ContentDecisionAppeal
            {
                Id = appealId,
                AiVocabularyContentRecordId = Guid.NewGuid(),
                DecisionRevision = 1,
                OwnerUserId = 501,
                OriginalModeratorId = 502,
                Reason = "A sufficiently detailed reason for the concurrency test.",
                State = ContentAppealRecordState.Submitted,
                SubmittedAtUtc = DateTime.UtcNow,
                Version = 1
            });
            await setup.SaveChangesAsync();
        }

        await using var contextA = new WordSoulDbContext(options);
        await using var contextB = new WordSoulDbContext(options);
        var writerA = await contextA.ContentDecisionAppeals.SingleAsync(x => x.Id == appealId);
        var writerB = await contextB.ContentDecisionAppeals.SingleAsync(x => x.Id == appealId);
        writerA.State = ContentAppealRecordState.UnderReview;
        writerA.AssignedReviewerId = 503;
        writerA.Version++;
        writerB.State = ContentAppealRecordState.UnderReview;
        writerB.AssignedReviewerId = 504;
        writerB.Version++;

        await contextA.SaveChangesAsync();
        var staleWrite = () => contextB.SaveChangesAsync();

        await staleWrite.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    private static AiVocabularyContentRecord RejectedRecord()
    {
        var reviewedAt = DateTime.UtcNow.AddHours(-2);
        var record = new AiVocabularyContentRecord
        {
            RequestedByUserId = 501,
            RequestItemId = "integration-appeal",
            Headword = "ownership",
            PartOfSpeech = "noun",
            OriginalContentJson = "{}",
            CurrentContentJson = "{}",
            OriginalContentSha256 = new string('b', 64),
            CurrentContentSha256 = new string('b', 64),
            ContractVersion = "test",
            ModelName = "fake",
            ModelVersion = "1",
            PromptTemplateId = "test",
            QualityPolicyVersion = "test",
            GeneratedAtUtc = reviewedAt.AddDays(-1),
            ExpiresAtUtc = reviewedAt.AddDays(14),
            ModerationStatus = AiContentModerationStatus.Rejected,
            CurrentRevision = 4,
            ReviewedAtUtc = reviewedAt
        };
        record.Revisions.Add(new AiVocabularyContentRevision
        {
            RevisionNumber = 4,
            Action = "REJECTED",
            ActorUserId = 502,
            CreatedAtUtc = reviewedAt,
            ContentSnapshotJson = "{}",
            ContentSha256 = new string('b', 64),
            Reason = "PEDAGOGY_REVIEW_REQUIRED",
            DecisionCategory = "PEDAGOGY"
        });
        return record;
    }
}
