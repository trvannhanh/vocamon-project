using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M02CrossFunctional")]
public sealed class ContentDecisionAppealServiceTests
{
    [Fact]
    public async Task OwnerCanSubmitOnceAndExactRetryReturnsSameAppeal()
    {
        await using var db = CreateContext();
        var record = await SeedRejectedAsync(db);
        var service = new ContentDecisionAppealService(db);
        var request = Submission();

        var first = await service.SubmitAsync(record.Id, 1, request);
        var replay = await service.SubmitAsync(record.Id, 1, request);

        replay.Id.Should().Be(first.Id);
        replay.State.Should().Be(ContentAppealRecordState.Submitted);
        db.ContentDecisionAppeals.Should().ContainSingle();
        db.ContentDecisionAppealEvents.Should().ContainSingle(x =>
            x.Action == "SUBMITTED" && x.ActorUserId == 1 &&
            x.Detail == "rightsEvidence:rights-evidence-42" &&
            x.PolicyVersion == "M02-CONTENT-DECISION-APPEAL-1.0");
    }

    [Fact]
    public async Task DifferentDuplicateAndNonOwnerAreRejected()
    {
        await using var db = CreateContext();
        var record = await SeedRejectedAsync(db);
        var service = new ContentDecisionAppealService(db);
        await service.SubmitAsync(record.Id, 1, Submission());

        var duplicate = () => service.SubmitAsync(record.Id, 1,
            new SubmitContentDecisionAppealRequestDto
            {
                Reason = "A different sufficiently long appeal reason for conflict.",
                RightsEvidenceId = "rights-evidence-42"
            });
        var nonOwner = () => service.SubmitAsync(record.Id, 4, Submission());

        await duplicate.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("APPEAL_ALREADY_EXISTS_FOR_VERSION");
        await nonOwner.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("CONTENT_OWNER_REQUIRED");
    }

    [Fact]
    public async Task CopyrightDecisionRequiresRightsEvidence()
    {
        await using var db = CreateContext();
        var record = await SeedRejectedAsync(db, "Source could not be verified", "COPYRIGHT");
        var service = new ContentDecisionAppealService(db);

        var act = () => service.SubmitAsync(record.Id, 1,
            new SubmitContentDecisionAppealRequestDto
            {
                Reason = "The rejection overlooked the attached source and ownership evidence."
            });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("RIGHTS_EVIDENCE_REQUIRED_REL04");
    }

    [Fact]
    public async Task OwnerCannotReviewOwnAppealAndStaleVersionIsRejected()
    {
        await using var db = CreateContext();
        var record = await SeedRejectedAsync(db, ownerIsAdmin: true);
        var service = new ContentDecisionAppealService(db);
        var appeal = await service.SubmitAsync(record.Id, 1, Submission());

        var selfReview = () => service.AssignAsync(appeal.Id, 2,
            new AssignContentDecisionAppealRequestDto { ReviewerUserId = 1, ExpectedVersion = 1 });
        await selfReview.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("INDEPENDENT_REVIEWER_REQUIRED");

        await service.AssignAsync(appeal.Id, 2,
            new AssignContentDecisionAppealRequestDto { ReviewerUserId = 3, ExpectedVersion = 1 });
        var staleDecision = () => service.DecideAsync(appeal.Id, 3,
            new DecideContentDecisionAppealRequestDto
            {
                Resolution = ContentDecisionAppealResolution.Approve,
                ReviewerNotes = "The evidence is sufficient after independent verification.",
                ExpectedVersion = 1
            });

        await staleDecision.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("CONTENT_APPEAL_VERSION_CONFLICT");
    }

    [Fact]
    public async Task UnknownResolutionIsRejectedWithoutWritingAuditEvent()
    {
        await using var db = CreateContext();
        var record = await SeedRejectedAsync(db);
        var service = new ContentDecisionAppealService(db);
        var appeal = await service.SubmitAsync(record.Id, 1, Submission());
        await service.AssignAsync(appeal.Id, 2,
            new AssignContentDecisionAppealRequestDto { ReviewerUserId = 3, ExpectedVersion = 1 });

        var act = () => service.DecideAsync(appeal.Id, 3,
            new DecideContentDecisionAppealRequestDto
            {
                Resolution = ContentDecisionAppealResolution.Unknown,
                ReviewerNotes = "This must not silently become an evidence request.",
                ExpectedVersion = 2
            });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("INVALID_APPEAL_RESOLUTION");
        db.ContentDecisionAppealEvents.Should().HaveCount(2);
    }

    [Fact]
    public async Task ReviewerMustBePrivilegedAndIndependentFromOriginalModerator()
    {
        await using var db = CreateContext();
        var record = await SeedRejectedAsync(db);
        var service = new ContentDecisionAppealService(db);
        var appeal = await service.SubmitAsync(record.Id, 1, Submission());

        var originalModerator = () => service.AssignAsync(appeal.Id, 3,
            new AssignContentDecisionAppealRequestDto { ReviewerUserId = 2, ExpectedVersion = 1 });
        await originalModerator.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("INDEPENDENT_REVIEWER_REQUIRED");
        var assigned = await service.AssignAsync(appeal.Id, 2,
            new AssignContentDecisionAppealRequestDto { ReviewerUserId = 3, ExpectedVersion = 1 });

        assigned.State.Should().Be(ContentAppealRecordState.UnderReview);
        assigned.AssignedReviewerId.Should().Be(3);
    }

    [Fact]
    public async Task EvidenceAndApprovalAreAuditedWithoutRepublishingContent()
    {
        await using var db = CreateContext();
        var record = await SeedRejectedAsync(db);
        var service = new ContentDecisionAppealService(db);
        var submitted = await service.SubmitAsync(record.Id, 1, Submission());
        await service.AssignAsync(submitted.Id, 2,
            new AssignContentDecisionAppealRequestDto { ReviewerUserId = 3, ExpectedVersion = 1 });

        var evidence = await service.DecideAsync(submitted.Id, 3,
            new DecideContentDecisionAppealRequestDto
            {
                Resolution = ContentDecisionAppealResolution.RequestEvidence,
                ReviewerNotes = "Please provide the original licensing receipt.",
                ExpectedVersion = 2
            });
        var staleSameAsInitial = () => service.ProvideEvidenceAsync(submitted.Id, 1,
            new ProvideContentDecisionAppealEvidenceRequestDto
            {
                OperationId = Guid.NewGuid(),
                EvidenceId = "rights-evidence-42",
                ExpectedVersion = 2
            });
        await staleSameAsInitial.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("CONTENT_APPEAL_VERSION_CONFLICT");
        var evidenceOperationId = Guid.NewGuid();
        var supplied = await service.ProvideEvidenceAsync(submitted.Id, 1,
            new ProvideContentDecisionAppealEvidenceRequestDto
            {
                OperationId = evidenceOperationId,
                EvidenceId = "supplemental-rights-ledger-42",
                ExpectedVersion = 3
            });
        var suppliedReplay = await service.ProvideEvidenceAsync(submitted.Id, 1,
            new ProvideContentDecisionAppealEvidenceRequestDto
            {
                OperationId = evidenceOperationId,
                EvidenceId = "supplemental-rights-ledger-42",
                ExpectedVersion = 3
            });
        var approved = await service.DecideAsync(submitted.Id, 3,
            new DecideContentDecisionAppealRequestDto
            {
                Resolution = ContentDecisionAppealResolution.Approve,
                ReviewerNotes = "The additional evidence has been independently verified.",
                ExpectedVersion = 4
            });

        evidence.State.Should().Be(ContentAppealRecordState.EvidenceRequested);
        evidence.EvidenceDueAtUtc.Should().NotBeNull();
        supplied.RightsEvidenceId.Should().Be("supplemental-rights-ledger-42");
        suppliedReplay.Version.Should().Be(supplied.Version);
        approved.State.Should().Be(ContentAppealRecordState.AppealApproved);
        approved.ResolvedAtUtc.Should().NotBeNull();
        db.ContentDecisionAppealEvents.Should().HaveCount(5);
        db.ContentDecisionAppealEvents.Should().Contain(x =>
            x.Action == "REQUESTEVIDENCE" &&
            x.Detail == "Please provide the original licensing receipt.");
        (await db.AiVocabularyContentRecords.SingleAsync()).ModerationStatus
            .Should().Be(AiContentModerationStatus.Rejected);
    }

    [Fact]
    public async Task ExpiredEvidenceWindowCanStillBeRejectedToReachTerminalState()
    {
        await using var db = CreateContext();
        var record = await SeedRejectedAsync(db);
        var service = new ContentDecisionAppealService(db);
        var appeal = await service.SubmitAsync(record.Id, 1, Submission());
        await service.AssignAsync(appeal.Id, 2,
            new AssignContentDecisionAppealRequestDto { ReviewerUserId = 3, ExpectedVersion = 1 });
        await service.DecideAsync(appeal.Id, 3,
            new DecideContentDecisionAppealRequestDto
            {
                Resolution = ContentDecisionAppealResolution.RequestEvidence,
                ReviewerNotes = "Please provide additional evidence before the deadline.",
                ExpectedVersion = 2
            });
        var tracked = await db.ContentDecisionAppeals.SingleAsync(x => x.Id == appeal.Id);
        tracked.EvidenceDueAtUtc = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();

        var rejected = await service.DecideAsync(appeal.Id, 3,
            new DecideContentDecisionAppealRequestDto
            {
                Resolution = ContentDecisionAppealResolution.Reject,
                ReviewerNotes = "The evidence deadline expired without sufficient proof.",
                ExpectedVersion = 3
            });

        rejected.State.Should().Be(ContentAppealRecordState.AppealRejected);
        rejected.ResolvedAtUtc.Should().NotBeNull();
    }

    private static SubmitContentDecisionAppealRequestDto Submission() => new()
    {
        Reason = "The rejection overlooked the attached source and ownership evidence.",
        RightsEvidenceId = "rights-evidence-42"
    };

    private static async Task<AiVocabularyContentRecord> SeedRejectedAsync(
        WordSoulDbContext db,
        string rejectionReason = "PEDAGOGY_REVIEW_REQUIRED",
        string decisionCategory = "PEDAGOGY",
        bool ownerIsAdmin = false)
    {
        db.Users.AddRange(
            new User { Id = 1, Email = "owner@test.local", Role = ownerIsAdmin ? UserRole.Admin : UserRole.User },
            new User { Id = 2, Email = "original@test.local", Role = UserRole.Admin },
            new User { Id = 3, Email = "reviewer@test.local", Role = UserRole.Admin },
            new User { Id = 4, Email = "other@test.local", Role = UserRole.User });
        var record = new AiVocabularyContentRecord
        {
            RequestedByUserId = 1,
            RequestItemId = "request-1",
            Headword = "appeal",
            PartOfSpeech = "noun",
            OriginalContentJson = "{}",
            CurrentContentJson = "{}",
            OriginalContentSha256 = new string('a', 64),
            CurrentContentSha256 = new string('a', 64),
            ContractVersion = "test",
            ModelName = "fake",
            ModelVersion = "1",
            PromptTemplateId = "test",
            QualityPolicyVersion = "test",
            GeneratedAtUtc = DateTime.UtcNow.AddDays(-2),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(10),
            ModerationStatus = AiContentModerationStatus.Rejected,
            CurrentRevision = 1,
            ReviewedAtUtc = DateTime.UtcNow.AddDays(-1)
        };
        record.Revisions.Add(new AiVocabularyContentRevision
        {
            RevisionNumber = 1,
            Action = "REJECTED",
            ActorUserId = 2,
            CreatedAtUtc = record.ReviewedAtUtc.Value,
            ContentSnapshotJson = "{}",
            ContentSha256 = new string('a', 64),
            Reason = rejectionReason,
            DecisionCategory = decisionCategory
        });
        db.AiVocabularyContentRecords.Add(record);
        await db.SaveChangesAsync();
        return record;
    }

    private static WordSoulDbContext CreateContext() => new(
        new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
}
