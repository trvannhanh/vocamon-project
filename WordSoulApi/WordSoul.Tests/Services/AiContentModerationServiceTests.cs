using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.Tests.Services;

public sealed class AiContentModerationServiceTests
{
    [Fact]
    public async Task StageAsync_PersistsCompleteProvenanceAndPendingRevision()
    {
        await using var db = CreateContext();
        var service = new AiContentModerationService(db);

        var id = await service.StageAsync(1, "item-001", ValidPreview());

        var record = await db.AiVocabularyContentRecords.Include(item => item.Revisions).SingleAsync();
        record.Id.Should().Be(id);
        record.ModelName.Should().Be("GOOGLE_GEMINI");
        record.ModelVersion.Should().Be("gemini-test");
        record.PromptTemplateId.Should().Be(AiVocabularyContentContract.PromptVersion);
        record.GeneratedAtUtc.Should().NotBe(default);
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
        var service = new AiContentModerationService(db);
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
        var service = new AiContentModerationService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());
        var original = (await db.AiVocabularyContentRecords.SingleAsync()).OriginalContentJson;
        var edited = ValidContent();
        edited.ExampleSentence = "Hello appears in this carefully edited example.";

        var editResult = await service.EditAsync(id, 2, 0, edited);
        var approved = await service.ApproveAsync(id, 2, editResult.CurrentRevision, true);
        var resolved = await service.ResolveApprovedContentAsync(id, 1);

        approved.ModerationStatus.Should().Be(nameof(AiContentModerationStatus.Approved));
        approved.ApprovedByUserId.Should().Be(2);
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
        var service = new AiContentModerationService(db);
        var id = await service.StageAsync(1, "item-001", ValidPreview());

        var moderate = () => service.ApproveAsync(id, 1, 0, true);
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
        var service = new AiContentModerationService(db);
        var id = await service.StageAsync(2, "item-001", ValidPreview());

        await FluentActions.Invoking(() => service.ApproveAsync(id, 2, 0, false))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_RIGHTS_CLEARANCE_REQUIRED");
        await FluentActions.Invoking(() => service.ApproveAsync(id, 2, 0, true))
            .Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("AI_SELF_APPROVAL_FORBIDDEN");
    }

    private static WordSoulDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase($"ai-moderation-{Guid.NewGuid():N}")
            .Options;
        return new WordSoulDbContext(options);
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
}
