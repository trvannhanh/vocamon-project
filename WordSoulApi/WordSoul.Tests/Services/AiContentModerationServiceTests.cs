using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M02CrossFunctional")]
public sealed class AiContentModerationServiceTests
{
    [Fact]
    public async Task StageAsync_PersistsCompleteProvenanceAndPendingRevision()
    {
        await using var db = CreateContext();
        var service = CreateService(db);

        var id = await service.StageAsync(1, "item-001", ValidPreview());

        var record = await db.AiVocabularyContentRecords.Include(item => item.Revisions).SingleAsync();
        record.Id.Should().Be(id);
        record.ModelName.Should().Be("GOOGLE_GEMINI");
        record.ModelVersion.Should().Be("gemini-test");
        record.PromptTemplateId.Should().Be(AiVocabularyContentContract.PromptVersion);
        record.GeneratedAtUtc.Should().NotBe(default);
        record.ExpiresAtUtc.Should().BeCloseTo(DateTime.UtcNow.AddDays(14), TimeSpan.FromSeconds(5));
        record.GenerationCostTokens.Should().Be(42);
        record.ModerationStatus.Should().Be(AiContentModerationStatus.PendingReview);
        record.RightsCleared.Should().BeFalse();
        record.OriginalContentSha256.Should().HaveLength(64);
        record.Revisions.Should().ContainSingle(revision => revision.Action == "GENERATED");
    }

    [Fact]
    public async Task StageAsync_RejectsAiContentWithIncompleteProvenance()
    {
        await using var db = CreateContext();
        var service = CreateService(db);
        var preview = ValidPreview();
        preview.AiModelVersion = null;

        await FluentActions.Invoking(() => service.StageAsync(1, "item-001", preview))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_PROVENANCE_INCOMPLETE");
        db.AiVocabularyContentRecords.Should().BeEmpty();
    }

    [Fact]
    public async Task EditThenApprove_RetainsOriginalAndEveryRevision()
    {
        await using var db = CreateContext();
        db.Users.AddRange(
            new User { Id = 1, Email = "requester@test.local", Role = UserRole.User },
            new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());
        var original = (await db.AiVocabularyContentRecords.SingleAsync()).OriginalContentJson;
        var edited = ValidContent();
        edited.ExampleSentence = "Hello appears in this carefully edited example.";

        var editResult = await service.EditAsync(id, 2, Mutation(db, 0), edited);
        var approved = await service.ApproveAsync(
            id, 2, Mutation(db, editResult.CurrentRevision), true, "Reviewed");
        var resolved = await service.ResolveApprovedContentAsync(id, 1);

        approved.ModerationStatus.Should().Be(nameof(AiContentModerationStatus.Approved));
        approved.ApprovedByUserId.Should().Be(2);
        approved.Origin.Should().Be("AI_GENERATED");
        approved.IsHumanEdited.Should().BeTrue();
        approved.EditedByUserId.Should().Be(2);
        approved.Revisions.Should().HaveCount(3);
        resolved.ExampleSentence.Should().Be(edited.ExampleSentence);
        var record = await db.AiVocabularyContentRecords.Include(item => item.Revisions).SingleAsync();
        record.OriginalContentJson.Should().Be(original);
        record.CurrentContentJson.Should().NotBe(original);
        record.Revisions.Select(revision => revision.Action)
            .Should().Equal("GENERATED", "EDITED", "APPROVED");
        record.Revisions.Select(revision => revision.RevisionNumber)
            .Should().Equal(0, 1, 2);
    }

    [Fact]
    public async Task OrdinaryUser_CannotModerateOrResolvePendingAiContent()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 1, Email = "user@test.local", Role = UserRole.User });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());

        var moderate = () => service.ApproveAsync(id, 1, Mutation(db, 0), true, null);
        var publish = () => service.ResolveApprovedContentAsync(id, 1);

        await moderate.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("UNAUTHORIZED_AI_MODERATION");
        await publish.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("UNAUTHORIZED_AI_PUBLISH");
    }

    [Fact]
    public async Task Approval_RequiresRightsClearanceAndIndependentReviewer()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(2, "item-001", ValidPreview());

        await FluentActions.Invoking(() => service.ApproveAsync(id, 2, Mutation(db, 0), false, null))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_RIGHTS_CLEARANCE_REQUIRED");
        await FluentActions.Invoking(() => service.ApproveAsync(id, 2, Mutation(db, 0), true, null))
            .Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("AI_SELF_APPROVAL_FORBIDDEN");
    }

    [Fact]
    public async Task RequestingAdmin_CannotEditOwnGeneratedContent()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(2, "item-001", ValidPreview());

        await FluentActions.Invoking(() => service.EditAsync(id, 2, Mutation(db, 0), ValidContent()))
            .Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("AI_SELF_EDIT_FORBIDDEN");
    }

    [Fact]
    public async Task Edit_MissingMeaning_IsRejectedWithoutCreatingRevision()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());
        var invalid = ValidContent();
        invalid.Meaning = "   ";

        var action = () => service.EditAsync(id, 2, Mutation(db, 0), invalid);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_CONTENT_MEANING_REQUIRED");
        var record = await db.AiVocabularyContentRecords.Include(item => item.Revisions).SingleAsync();
        record.CurrentRevision.Should().Be(0);
        record.Revisions.Should().ContainSingle();
    }

    [Fact]
    public async Task Edit_WordLongerThanHeadwordColumn_IsRejectedBeforePersistence()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());
        var invalid = ValidContent();
        invalid.Word = new string('a', 81);
        invalid.ExampleSentence = $"The {invalid.Word} appears here.";

        await FluentActions.Invoking(() => service.EditAsync(id, 2, Mutation(db, 0), invalid))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_CONTENT_WORD_TOO_LONG");
        (await db.AiVocabularyContentRecords.SingleAsync()).CurrentRevision.Should().Be(0);
    }

    [Fact]
    public async Task Edit_WithStaleExpectedRevision_IsRejectedWithoutNewRevision()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());

        var exception = await FluentActions.Invoking(() => service.EditAsync(
                id, 2, Mutation(db, 1), ValidContent()))
            .Should().ThrowAsync<AiContentConcurrencyConflictException>();
        exception.Which.Message.Should().Be("AI_CONTENT_VERSION_CONFLICT");
        exception.Which.Conflict.CurrentVersionDigest.Should().HaveLength(64);
        (await db.AiVocabularyContentRecords.Include(item => item.Revisions).SingleAsync())
            .Revisions.Should().ContainSingle();
    }

    [Fact]
    public async Task Reject_RequiresReasonAndPersistsAuditWithoutVocabularyPublication()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());

        await FluentActions.Invoking(() => service.RejectAsync(id, 2, Mutation(db, 0), "   "))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_REJECTION_REASON_REQUIRED");
        var rejected = await service.RejectAsync(
            id, 2, Mutation(db, 0), "Inaccurate meaning", "PEDAGOGY");

        rejected.ModerationStatus.Should().Be(nameof(AiContentModerationStatus.Rejected));
        rejected.RejectionReason.Should().Be("Inaccurate meaning");
        rejected.Revisions.Last().Reason.Should().Be("Inaccurate meaning");
        rejected.Revisions.Last().DecisionCategory.Should().Be("PEDAGOGY");
        (await db.AiVocabularyContentRecords.SingleAsync()).VocabularyId.Should().BeNull();
    }

    [Fact]
    public async Task Reject_RejectsUnknownDecisionCategoryBeforePersistingDecision()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());

        var act = () => service.RejectAsync(
            id, 2, Mutation(db, 0), "Unsupported classification", "UNTRUSTED_VALUE");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_DECISION_CATEGORY_INVALID");
        (await db.AiVocabularyContentRecords.Include(x => x.Revisions).SingleAsync())
            .Revisions.Should().ContainSingle();
    }

    [Fact]
    public async Task SevereRejection_CreatesDurableGenerationBlock()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());

        await service.RejectAsync(id, 2, Mutation(db, 0), AiStagingGovernancePolicy.HallucinationReason);

        (await service.IsGenerationBlockedAsync(" HELLO ", "INTERJECTION")).Should().BeTrue();
        db.AiContentRejectionBlocks.Should().ContainSingle(block =>
            block.SourceRecordId == id &&
            block.ReasonCode == AiStagingGovernancePolicy.HallucinationReason);
    }

    [Fact]
    public async Task Refresh_ExtendsTtlAndCreatesRevisionAndGovernanceAudit()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());
        var record = await db.AiVocabularyContentRecords.SingleAsync();
        record.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(1);
        await db.SaveChangesAsync();

        var refreshed = await service.RefreshAsync(id, 2, Mutation(db, 0));

        refreshed.CurrentRevision.Should().Be(1);
        refreshed.ExpiresAtUtc.Should().BeCloseTo(DateTime.UtcNow.AddDays(14), TimeSpan.FromSeconds(5));
        refreshed.Revisions.Last().Action.Should().Be("REFRESHED");
        db.AiContentGovernanceAuditLogs.Should().ContainSingle(log => log.Action == "REFRESHED");
    }

    [Fact]
    public async Task TerminalModerationRecord_CannotBeEditedOrReviewedAgain()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());
        var rejected = await service.RejectAsync(id, 2, Mutation(db, 0), "Duplicate content");

        await FluentActions.Invoking(() => service.EditAsync(
                id, 2, Mutation(db, rejected.CurrentRevision), ValidContent()))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_CONTENT_NOT_PENDING");
        await FluentActions.Invoking(() => service.ApproveAsync(
                id, 2, Mutation(db, rejected.CurrentRevision), true, null))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_CONTENT_NOT_PENDING");
    }

    [Fact]
    public async Task Approval_RevalidatesCurrentServerSnapshot()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());
        var record = await db.AiVocabularyContentRecords.SingleAsync();
        record.CurrentContentJson = "{\"word\":\"hello\",\"meaning\":\"\",\"pronunciation\":\"/həˈləʊ/\",\"partOfSpeech\":\"interjection\",\"cefrLevel\":\"A1\",\"description\":\"A greeting.\",\"exampleSentence\":\"Hello there.\"}";
        record.CurrentContentSha256 = Hash(record.CurrentContentJson);
        record.CurrentRevision = 1;
        db.AiVocabularyContentRevisions.Add(new AiVocabularyContentRevision
        {
            AiVocabularyContentRecordId = id,
            RevisionNumber = 1,
            Action = "EDITED",
            ActorUserId = 2,
            CreatedAtUtc = DateTime.UtcNow,
            ContentSnapshotJson = record.CurrentContentJson,
            ContentSha256 = record.CurrentContentSha256
        });
        await db.SaveChangesAsync();

        await FluentActions.Invoking(() => service.ApproveAsync(id, 2, Mutation(db, 1), true, null))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_CONTENT_MEANING_REQUIRED");
        record.ModerationStatus.Should().Be(AiContentModerationStatus.PendingReview);
    }

    [Fact]
    public async Task Approval_RejectsValidSnapshotWhoseDigestAndAuditRevisionDoNotMatch()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());
        var record = await db.AiVocabularyContentRecords.SingleAsync();
        record.CurrentContentJson = record.CurrentContentJson.Replace("good to see", "great to see");
        await db.SaveChangesAsync();

        await FluentActions.Invoking(() => service.ApproveAsync(id, 2, Mutation(db, 0), true, null))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_CONTENT_SNAPSHOT_INTEGRITY_FAILED");
        record.ModerationStatus.Should().Be(AiContentModerationStatus.PendingReview);
    }

    [Fact]
    public async Task Edit_RejectsTamperedOriginalSnapshotBeforeReplacingCurrentContent()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());
        var record = await db.AiVocabularyContentRecords.SingleAsync();
        record.OriginalContentJson = record.OriginalContentJson.Replace("good to see", "great to see");
        await db.SaveChangesAsync();

        await FluentActions.Invoking(() => service.EditAsync(id, 2, Mutation(db, 0), ValidContent()))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_CONTENT_SNAPSHOT_INTEGRITY_FAILED");
        record.CurrentRevision.Should().Be(0);
    }

    [Fact]
    public void ModerationCommands_RequireExpectedRevisionAndVersionDigestInApiModelValidation()
    {
        object[] requests =
        [
            new EditAiContentRequestDto { Content = ValidContent() },
            new ApproveAiContentRequestDto { RightsCleared = true },
            new RejectAiContentRequestDto { Reason = "Duplicate" },
            new RefreshAiContentRequestDto()
        ];

        foreach (var request in requests)
        {
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(request, new ValidationContext(request), results, true)
                .Should().BeFalse();
            results.Should().Contain(result => result.MemberNames.Contains("ExpectedRevision"));
            results.Should().Contain(result => result.MemberNames.Contains("ExpectedVersionDigest"));
        }
    }

    [Fact]
    public async Task Edit_WithWrongVersionDigest_ReturnsStructuralConflictAndPersistsAudit()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());
        var attempted = ValidContent();
        attempted.Meaning = "lời chào";

        var exception = await FluentActions.Invoking(() => service.EditAsync(
                id, 2, Mutation(db, 0, new string('A', 64)), attempted))
            .Should().ThrowAsync<AiContentConcurrencyConflictException>();

        exception.Which.Conflict.RecordId.Should().Be(id);
        exception.Which.Conflict.AttemptedVersionDigest.Should().Be(new string('A', 64));
        exception.Which.Conflict.Fields.Should().Contain(field =>
            field.Field == "meaning" && field.Kind == "CLIENT_ONLY");
        db.AiContentGovernanceAuditLogs.Should().ContainSingle(log => log.Action == "CONCURRENCY_CONFLICT");
    }

    [Fact]
    public async Task Edit_AfterManualRebase_PersistsDurableRebaseCommit()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());
        var baseDigest = Mutation(db, 0).ExpectedVersionDigest;
        var firstEdit = ValidContent();
        firstEdit.Description = "A first reviewed greeting.";
        await service.EditAsync(id, 2, Mutation(db, 0), firstEdit);
        var resolved = ValidContent();
        resolved.Description = "A reviewed greeting.";
        var conflict = await FluentActions.Invoking(() => service.EditAsync(
                id, 2, new AiContentMutationContext(0, baseDigest, "test-lease"), resolved))
            .Should().ThrowAsync<AiContentConcurrencyConflictException>();

        var result = await service.EditAsync(
            id, 2, Mutation(db, 1, rebaseConflictId: conflict.Which.Conflict.ConflictId,
                rebaseFrom: baseDigest), resolved);

        result.CurrentRevision.Should().Be(2);
        db.AiContentRebaseCommitRecords.Should().ContainSingle(commit =>
            commit.AiVocabularyContentRecordId == id &&
            commit.ConflictId == conflict.Which.Conflict.ConflictId &&
            commit.BaseVersionDigest == baseDigest &&
            commit.TargetVersionDigest == result.VersionDigest);
        db.AiContentGovernanceAuditLogs.Should().Contain(log => log.Action == "REBASE_COMMITTED");
        (await db.AiContentRebaseCommitRecords.SingleAsync()).ResolvedFieldsJson
            .Should().Contain("description").And.Contain("A reviewed greeting.");
    }

    [Fact]
    public async Task Edit_WithFabricatedRebaseConflictId_IsRejected()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 2, Email = "admin@test.local", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        await service.StageAsync(1, "item-001", ValidPreview());
        var baseDigest = Mutation(db, 0).ExpectedVersionDigest;
        var firstEdit = ValidContent();
        firstEdit.Description = "Server edit.";
        var current = await service.EditAsync(
            db.AiVocabularyContentRecords.Single().Id, 2, Mutation(db, 0), firstEdit);

        var action = () => service.EditAsync(current.Id, 2,
            Mutation(db, 1, rebaseConflictId: Guid.NewGuid(), rebaseFrom: baseDigest), ValidContent());

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_CONTENT_REBASE_CONTEXT_INVALID");
    }

    private static WordSoulDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase($"ai-moderation-{Guid.NewGuid():N}")
            .Options;
        return new WordSoulDbContext(options);
    }

    private static AiContentModerationService CreateService(WordSoulDbContext db) =>
        new(db, new AllowingCollaborationService());

    private static AiContentMutationContext Mutation(
        WordSoulDbContext db,
        int expectedRevision,
        string? digest = null,
        Guid? rebaseConflictId = null,
        string? rebaseFrom = null)
    {
        var record = db.AiVocabularyContentRecords.Single();
        var currentDigest = Hash(
            $"{record.Id:N}|{record.CurrentRevision}|{record.ModerationStatus}|{record.CurrentContentSha256}");
        return new AiContentMutationContext(
            expectedRevision, digest ?? currentDigest, "test-lease", rebaseConflictId, rebaseFrom);
    }

    private static VocabularyPreviewDto ValidPreview()
    {
        var content = ValidContent();
        return new VocabularyPreviewDto
        {
            IsAiGenerated = true,
            Word = content.Word,
            Meaning = content.Meaning,
            Pronunciation = content.Pronunciation,
            PartOfSpeech = content.PartOfSpeech,
            CefrLevel = content.CefrLevel,
            Description = content.Description,
            ExampleSentence = content.ExampleSentence,
            AiStatus = AiVocabularyContentContract.Succeeded,
            AiContractVersion = AiVocabularyContentContract.Version,
            AiProviderCode = "GOOGLE_GEMINI",
            AiModelVersion = "gemini-test",
            AiPromptVersion = AiVocabularyContentContract.PromptVersion,
            AiQualityPolicyVersion = "M12-AI-QUALITY-GUARD-1.0",
            AiGeneratedAtUtc = new DateTime(2026, 9, 8, 0, 0, 0, DateTimeKind.Utc),
            AiGenerationCostTokens = 42
        };
    }

    private static AiGeneratedVocabularyDto ValidContent() => new()
    {
        Word = "hello",
        Meaning = "xin chào",
        Pronunciation = "/həˈləʊ/",
        PartOfSpeech = "interjection",
        CefrLevel = "A1",
        Description = "A greeting used when meeting someone.",
        ExampleSentence = "Hello, it is good to see you."
    };

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private sealed class AllowingCollaborationService : IAiContentCollaborationService
    {
        public Task EnsureMutationAllowedAsync(
            Guid recordId, int actorUserId, string? leaseToken, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<AiContentCollaborationSnapshotDto> GetAsync(
            Guid recordId, int actorUserId, string? leaseToken = null,
            CancellationToken cancellationToken = default) =>
            Snapshot(recordId);

        public Task<AiContentCollaborationSnapshotDto> AcquireAsync(
            Guid recordId, int actorUserId, string? leaseToken = null,
            CancellationToken cancellationToken = default) =>
            Snapshot(recordId);

        public Task<AiContentCollaborationSnapshotDto> HeartbeatAsync(
            Guid recordId, int actorUserId, string? leaseToken, CancellationToken cancellationToken = default) =>
            Snapshot(recordId);

        public Task<AiContentCollaborationSnapshotDto> ReleaseAsync(
            Guid recordId, int actorUserId, string? leaseToken, CancellationToken cancellationToken = default) =>
            Snapshot(recordId);

        public Task<AiContentCollaborationSnapshotDto> ForceReleaseAsync(
            Guid recordId, int actorUserId, string reason, CancellationToken cancellationToken = default) =>
            Snapshot(recordId);

        private static Task<AiContentCollaborationSnapshotDto> Snapshot(Guid recordId) =>
            Task.FromResult(new AiContentCollaborationSnapshotDto
            {
                RecordId = recordId,
                CollaborationAvailable = true,
                CanEdit = true,
                IsLeaseOwner = true,
                LeaseToken = "test-lease"
            });
    }
}
