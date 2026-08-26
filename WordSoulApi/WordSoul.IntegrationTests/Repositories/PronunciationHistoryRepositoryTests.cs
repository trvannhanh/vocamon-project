using FluentAssertions;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.IntegrationTests.Repositories;

public sealed class PronunciationHistoryRepositoryTests : IntegrationTestBase
{
    [Fact]
    public async Task History_is_owner_scoped_final_only_separated_and_paginated()
    {
        var now = DateTime.UtcNow;
        _context.Users.AddRange(
            new User { Id = 1, Email = "history-owner@wordsoul.local" },
            new User { Id = 2, Email = "history-other@wordsoul.local" });
        _context.Vocabularies.Add(new Vocabulary { Id = 1, Word = "hello" });
        _context.PronunciationAttempts.AddRange(
            Attempt(1, PronunciationAttemptStatus.Completed, now.AddMinutes(-1), "en-GB", "score-v2"),
            Attempt(1, PronunciationAttemptStatus.TechnicalFailure, now.AddMinutes(-2), "en-US", "score-v1"),
            Attempt(1, PronunciationAttemptStatus.SubstandardAudio, now.AddMinutes(-3), "en-US", "score-v2"),
            Attempt(1, PronunciationAttemptStatus.Processing, now, "en-US", "score-v2"),
            Attempt(2, PronunciationAttemptStatus.Completed, now.AddMinutes(1), "en-US", "score-v2"));
        await _context.SaveChangesAsync();

        var firstPage = await _unitOfWork.PronunciationAttempt.GetHistoryPageAsync(
            1, 1, PronunciationHistoryKind.All, 1, 1);
        var secondPage = await _unitOfWork.PronunciationAttempt.GetHistoryPageAsync(
            1, 1, PronunciationHistoryKind.All, 2, 1);
        var technicalOnly = await _unitOfWork.PronunciationAttempt.GetHistoryPageAsync(
            1, 1, PronunciationHistoryKind.TechnicalFailure, 1, 20);
        var substandardOnly = await _unitOfWork.PronunciationAttempt.GetHistoryPageAsync(
            1, 1, PronunciationHistoryKind.SubstandardAudio, 1, 20);

        firstPage.TotalCount.Should().Be(3);
        firstPage.TotalScoredCount.Should().Be(1);
        firstPage.TotalTechnicalFailureCount.Should().Be(1);
        firstPage.TotalSubstandardAudioCount.Should().Be(1);
        firstPage.Items.Should().ContainSingle().Which.Status.Should().Be(PronunciationAttemptStatus.Completed);
        firstPage.Items[0].TargetAccent.Should().Be("en-GB");
        firstPage.Items[0].PolicyVersion.Should().Be("score-v2");
        secondPage.Items.Should().ContainSingle().Which.Status.Should().Be(PronunciationAttemptStatus.TechnicalFailure);
        technicalOnly.TotalCount.Should().Be(1);
        technicalOnly.Items.Should().OnlyContain(x => x.UserId == 1 && x.FailureCode == "PROVIDER_TECHNICAL_FAILURE");
        substandardOnly.TotalCount.Should().Be(1);
        substandardOnly.Items.Should().OnlyContain(x => x.UserId == 1 &&
            x.FailureCode == "AUDIO_QUALITY_INSUFFICIENT" && x.PronunciationScore == null);
    }

    private static PronunciationAttempt Attempt(int userId, PronunciationAttemptStatus status, DateTime at,
        string accent, string policyVersion) => new()
    {
        AudioAttemptId = Guid.NewGuid(), UserId = userId, VocabularyId = 1, AttemptTime = at,
        CompletedAt = status == PronunciationAttemptStatus.Processing ? null : at.AddSeconds(1),
        Fingerprint = Guid.NewGuid().ToString("N"), Status = status, TargetAccent = accent,
        ReferenceTextSnapshot = "hello", PolicyVersion = policyVersion,
        QuotaPolicyVersion = "pronunciation-quota-v1", Provider = "fake", ProviderVersion = "1",
        AccuracyScore = status == PronunciationAttemptStatus.Completed ? 90 : null,
        FluencyScore = status == PronunciationAttemptStatus.Completed ? 88 : null,
        CompletenessScore = status == PronunciationAttemptStatus.Completed ? 100 : null,
        PronunciationScore = status == PronunciationAttemptStatus.Completed ? 91 : null,
        Result = status == PronunciationAttemptStatus.Completed ? PronunciationResult.Perfect : null,
        Classification = status == PronunciationAttemptStatus.Completed ? "MASTERED" : null,
        FailureCode = status switch
        {
            PronunciationAttemptStatus.TechnicalFailure => "PROVIDER_TECHNICAL_FAILURE",
            PronunciationAttemptStatus.SubstandardAudio => "AUDIO_QUALITY_INSUFFICIENT",
            _ => null
        }
    };
}
