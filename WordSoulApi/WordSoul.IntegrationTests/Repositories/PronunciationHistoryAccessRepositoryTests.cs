using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;

namespace WordSoul.IntegrationTests.Repositories;

public sealed class PronunciationHistoryAccessRepositoryTests : IntegrationTestBase
{
    [Fact]
    public async Task Grant_lookup_requires_exact_owner_vocabulary_case_and_active_lifetime()
    {
        SeedUsersAndVocabulary();
        var now = DateTime.UtcNow;
        var grant = new PronunciationSupportAccessGrant
        {
            Id = Guid.NewGuid(), SubjectUserId = 1, VocabularyId = 1,
            CaseReference = "CASE-123", Purpose = "Troubleshooting",
            CreatedAtUtc = now.AddMinutes(-5), ExpiresAtUtc = now.AddMinutes(30)
        };
        await _unitOfWork.PronunciationHistoryAccess.AddGrantAsync(grant);
        await _unitOfWork.SaveChangesAsync();

        (await _unitOfWork.PronunciationHistoryAccess.GetActiveGrantAsync(
            grant.Id, 1, 1, "CASE-123", now)).Should().NotBeNull();
        (await _unitOfWork.PronunciationHistoryAccess.GetActiveGrantAsync(
            grant.Id, 2, 1, "CASE-123", now)).Should().BeNull();
        (await _unitOfWork.PronunciationHistoryAccess.GetActiveGrantAsync(
            grant.Id, 1, 1, "CASE-OTHER", now)).Should().BeNull();
        (await _unitOfWork.PronunciationHistoryAccess.GetActiveGrantAsync(
            grant.Id, 1, 1, "CASE-123", now.AddHours(1))).Should().BeNull();
    }

    [Fact]
    public async Task Access_audits_form_a_hash_chain_without_raw_pronunciation_data()
    {
        SeedUsersAndVocabulary();
        await _context.SaveChangesAsync();
        var first = Audit(42, 1, 1);
        await _unitOfWork.PronunciationHistoryAccess.AppendAuditAsync(first);
        await _unitOfWork.SaveChangesAsync();
        var second = Audit(43, 1, 1);
        await _unitOfWork.PronunciationHistoryAccess.AppendAuditAsync(second);
        await _unitOfWork.SaveChangesAsync();

        var audits = await _context.PronunciationHistoryAccessAudits.AsNoTracking()
            .OrderBy(x => x.Id).ToListAsync();

        audits.Should().HaveCount(2);
        audits[0].PreviousEventHash.Should().Be("GENESIS");
        audits[0].EventHash.Should().HaveLength(64);
        audits[1].PreviousEventHash.Should().Be(audits[0].EventHash);
        audits[1].EventHash.Should().NotBe(audits[0].EventHash);
        typeof(PronunciationHistoryAccessAudit).GetProperty("Audio").Should().BeNull();
        typeof(PronunciationHistoryAccessAudit).GetProperty("ProviderPayload").Should().BeNull();
    }

    private void SeedUsersAndVocabulary()
    {
        _context.Users.AddRange(
            new User { Id = 1, Email = "support-subject@wordsoul.local" },
            new User { Id = 2, Email = "support-other@wordsoul.local" });
        _context.Vocabularies.Add(new Vocabulary { Id = 1, Word = "hello" });
    }

    private static PronunciationHistoryAccessAudit Audit(int actorUserId, int subjectUserId, int vocabularyId) => new()
    {
        EventId = Guid.NewGuid(), OccurredAtUtc = DateTime.UtcNow,
        ActorUserId = actorUserId, SubjectUserId = subjectUserId, VocabularyId = vocabularyId,
        GrantId = Guid.NewGuid(), ActionId = "M05.PRONUNCIATION_HISTORY.READ_SUPPORT",
        PermissionId = "pronunciation.history.read.support", CaseReference = "CASE-123",
        Purpose = "Troubleshooting", DataProfile = "NORMALIZED_HISTORY_V1",
        HistoryKind = "All", PageNumber = 1, PageSize = 20, ReturnedCount = 0,
        Outcome = "GRANTED", PreviousEventHash = "", EventHash = ""
    };
}
