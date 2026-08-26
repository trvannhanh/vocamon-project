using System.Data;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services;

public sealed class PronunciationHistoryAccessServiceTests
{
    [Fact]
    public async Task Grant_is_owner_scoped_normalized_and_time_bounded()
    {
        var fixture = CreateFixture();
        PronunciationSupportAccessGrant? captured = null;
        fixture.Vocabulary.Setup(x => x.GetVocabularyByIdAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Vocabulary { Id = 9, Word = "hello" });
        fixture.Access.Setup(x => x.AddGrantAsync(It.IsAny<PronunciationSupportAccessGrant>(),
                It.IsAny<CancellationToken>()))
            .Callback<PronunciationSupportAccessGrant, CancellationToken>((grant, _) => captured = grant)
            .Returns(Task.CompletedTask);

        var result = await fixture.Service.GrantAsync(
            7, 9, " case-123 ", PronunciationSupportPurpose.Troubleshooting, 60);

        captured.Should().NotBeNull();
        captured!.SubjectUserId.Should().Be(7);
        captured.CaseReference.Should().Be("CASE-123");
        captured.ExpiresAtUtc.Should().BeCloseTo(captured.CreatedAtUtc.AddMinutes(60), TimeSpan.FromSeconds(1));
        result.IsActive.Should().BeTrue();
        fixture.UnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Revoke_marks_only_an_owned_grant_and_persists_the_withdrawal()
    {
        var fixture = CreateFixture();
        var grantId = Guid.NewGuid();
        var grant = new PronunciationSupportAccessGrant
        {
            Id = grantId, SubjectUserId = 7, VocabularyId = 9, CaseReference = "CASE-123",
            Purpose = PronunciationSupportPurpose.PrivacyRequest.ToString(),
            CreatedAtUtc = DateTime.UtcNow.AddMinutes(-5), ExpiresAtUtc = DateTime.UtcNow.AddHours(1)
        };
        fixture.Access.Setup(x => x.GetOwnedGrantAsync(7, grantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(grant);

        var result = await fixture.Service.RevokeAsync(7, grantId);

        grant.RevokedAtUtc.Should().NotBeNull();
        result.IsActive.Should().BeFalse();
        fixture.UnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Revoke_does_not_reveal_or_modify_another_users_grant()
    {
        var fixture = CreateFixture();
        var grantId = Guid.NewGuid();
        fixture.Access.Setup(x => x.GetOwnedGrantAsync(7, grantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PronunciationSupportAccessGrant?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => fixture.Service.RevokeAsync(7, grantId));

        fixture.UnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Support_read_without_matching_active_consent_fails_before_history_or_audit()
    {
        var fixture = CreateFixture();
        fixture.Access.Setup(x => x.GetActiveGrantAsync(It.IsAny<Guid>(), 7, 9, "CASE-123",
                It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PronunciationSupportAccessGrant?)null);

        await Assert.ThrowsAsync<ForbiddenException>(() => fixture.Service.GetForSupportAsync(
            42, 7, 9, Guid.NewGuid(), "case-123", PronunciationHistoryKind.All, 1, 20));

        fixture.Attempts.Verify(x => x.GetHistoryPageAsync(It.IsAny<int>(), It.IsAny<int>(),
            It.IsAny<PronunciationHistoryKind>(), It.IsAny<int>(), It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Never);
        fixture.Access.Verify(x => x.AppendAuditAsync(It.IsAny<PronunciationHistoryAccessAudit>(),
            It.IsAny<CancellationToken>()), Times.Never);
        fixture.UnitOfWork.Verify(x => x.BeginTransactionAsync(
            IsolationLevel.Serializable, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Support_read_returns_redacted_profile_and_commits_access_audit_before_response()
    {
        var fixture = CreateFixture();
        var grantId = Guid.NewGuid();
        fixture.Access.Setup(x => x.GetActiveGrantAsync(grantId, 7, 9, "CASE-123",
                It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PronunciationSupportAccessGrant
            {
                Id = grantId, SubjectUserId = 7, VocabularyId = 9, CaseReference = "CASE-123",
                Purpose = PronunciationSupportPurpose.QualityInvestigation.ToString(),
                CreatedAtUtc = DateTime.UtcNow.AddMinutes(-5), ExpiresAtUtc = DateTime.UtcNow.AddHours(1)
            });
        fixture.Attempts.Setup(x => x.GetHistoryPageAsync(
                7, 9, PronunciationHistoryKind.All, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PronunciationHistoryPageData([Attempt()], 1, 1, 0, 0));
        PronunciationHistoryAccessAudit? capturedAudit = null;
        fixture.Access.Setup(x => x.AppendAuditAsync(It.IsAny<PronunciationHistoryAccessAudit>(),
                It.IsAny<CancellationToken>()))
            .Callback<PronunciationHistoryAccessAudit, CancellationToken>((audit, _) => capturedAudit = audit)
            .Returns(Task.CompletedTask);

        var result = await fixture.Service.GetForSupportAsync(
            42, 7, 9, grantId, "case-123", PronunciationHistoryKind.All, 1, 20);

        result.DataProfile.Should().Be("NORMALIZED_HISTORY_V1");
        result.History.Items.Should().ContainSingle();
        var json = JsonSerializer.Serialize(result);
        json.Should().NotContain("Fingerprint").And.NotContain("ReferenceTextSnapshot")
            .And.NotContain("QualityFlagsJson").And.NotContain("PhonemeFeedbackJson");
        capturedAudit.Should().Match<PronunciationHistoryAccessAudit>(x =>
            x.ActorUserId == 42 && x.SubjectUserId == 7 && x.GrantId == grantId &&
            x.PermissionId == PronunciationHistoryAccessService.SupportPermission &&
            x.ReturnedCount == 1 && x.Outcome == "GRANTED");
        fixture.UnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        fixture.Transaction.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static Fixture CreateFixture()
    {
        var uow = new Mock<IUnitOfWork>();
        var access = new Mock<IPronunciationHistoryAccessRepository>();
        var attempts = new Mock<IPronunciationAttemptRepository>();
        var vocabulary = new Mock<IVocabularyRepository>();
        var transaction = new Mock<IDbContextTransaction>();
        uow.SetupGet(x => x.PronunciationHistoryAccess).Returns(access.Object);
        uow.SetupGet(x => x.PronunciationAttempt).Returns(attempts.Object);
        uow.SetupGet(x => x.Vocabulary).Returns(vocabulary.Object);
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        uow.Setup(x => x.BeginTransactionAsync(
            IsolationLevel.Serializable, It.IsAny<CancellationToken>())).ReturnsAsync(transaction.Object);
        transaction.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        transaction.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);
        return new Fixture(new PronunciationHistoryAccessService(uow.Object), uow, access, attempts,
            vocabulary, transaction);
    }

    private static PronunciationAttempt Attempt() => new()
    {
        AudioAttemptId = Guid.NewGuid(), UserId = 7, VocabularyId = 9,
        AttemptTime = DateTime.UtcNow, CompletedAt = DateTime.UtcNow,
        Fingerprint = "sensitive-fingerprint", Status = PronunciationAttemptStatus.Completed,
        TargetAccent = "en-US", ReferenceTextSnapshot = "hello", PolicyVersion = "score-v2",
        QuotaPolicyVersion = "quota-v1", Provider = "fake", ProviderVersion = "2",
        QualityFlagsJson = "[\"sensitive\"]", PhonemeFeedbackJson = "{\"raw\":true}",
        PronunciationScore = 90, AccuracyScore = 90, FluencyScore = 90, CompletenessScore = 90,
        Result = PronunciationResult.Perfect, Classification = "MASTERED"
    };

    private sealed record Fixture(
        PronunciationHistoryAccessService Service,
        Mock<IUnitOfWork> UnitOfWork,
        Mock<IPronunciationHistoryAccessRepository> Access,
        Mock<IPronunciationAttemptRepository> Attempts,
        Mock<IVocabularyRepository> Vocabulary,
        Mock<IDbContextTransaction> Transaction);
}
