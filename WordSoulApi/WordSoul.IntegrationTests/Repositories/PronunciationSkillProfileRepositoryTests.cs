using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.IntegrationTests.Repositories;

[Trait("Suite", "M04CrossFunctional")]
public sealed class PronunciationSkillProfileRepositoryTests : IntegrationTestBase
{
    [Fact]
    public async Task Consumer_records_versioned_profile_without_changing_memory_or_srs()
    {
        var progress = SeedProgress();
        await _context.SaveChangesAsync();
        _context.Entry(progress).State = EntityState.Detached;
        var before = Snapshot(await _context.UserVocabularyProgresses.AsNoTracking().SingleAsync());
        var service = Service();

        var result = await service.ApplyAsync(Message("en-US", "MASTERED", "Perfect", 92));

        result.Should().Match<PronunciationSkillProfileDto>(x =>
            x.TotalEvidenceCount == 1 && x.MasteredCount == 1 &&
            x.CurrentMasteredStreak == 1 && x.ImpactDisposition == "PROFILE_ONLY" &&
            x.ImpactPolicyVersion == "m04-pronunciation-memory-impact-v1" &&
            !x.MemoryMutationAllowed && x.MaxIntervalDeltaDays == 0 &&
            x.MaxEasinessFactorDelta == 0);
        var persisted = await _context.UserVocabularyProgresses.AsNoTracking().SingleAsync();
        Snapshot(persisted).Should().Be(before);
        (await _context.PronunciationSkillEvidences.AsNoTracking().SingleAsync())
            .PayloadDigest.Should().HaveLength(64);
    }

    [Fact]
    public async Task Different_accent_creates_a_separate_profile_and_late_event_does_not_rewind_latest()
    {
        SeedProgress();
        await _context.SaveChangesAsync();
        var service = Service();
        var latestAt = DateTime.UtcNow.AddMinutes(-1);
        await service.ApplyAsync(Message("en-US", "MASTERED", "Perfect", 94, latestAt));
        var late = await service.ApplyAsync(Message(
            "en-US", "SUBSTANDARD", "Wrong", 35, latestAt.AddMinutes(-5)));
        await service.ApplyAsync(Message("en-GB", "GOOD", "NearMiss", 76, latestAt));

        late.TotalEvidenceCount.Should().Be(2);
        late.LastClassification.Should().Be("MASTERED");
        late.LastPronunciationScore.Should().Be(94);
        late.CurrentMasteredStreak.Should().Be(1);
        (await _context.PronunciationSkillProfiles.AsNoTracking().ToListAsync())
            .Should().HaveCount(2);
    }

    [Fact]
    public async Task Exact_replay_is_safe_but_same_attempt_with_new_event_is_conflict()
    {
        SeedProgress();
        await _context.SaveChangesAsync();
        var service = Service();
        var message = Message("en-US", "GOOD", "NearMiss", 75);

        await service.ApplyAsync(message);
        var replay = await service.ApplyAsync(message);
        var conflict = CopyWithNewEventId(message);

        replay.Replayed.Should().BeTrue();
        replay.TotalEvidenceCount.Should().Be(1);
        await Assert.ThrowsAsync<IdempotencyConflictException>(() => service.ApplyAsync(conflict));
        (await _context.PronunciationSkillEvidences.CountAsync()).Should().Be(1);
    }

    private UserVocabularyProgress SeedProgress()
    {
        _context.Users.Add(new User { Id = 1, Email = "pronunciation-profile@wordsoul.local" });
        _context.Vocabularies.Add(new Vocabulary { Id = 1, Word = "hello" });
        var progress = new UserVocabularyProgress
        {
            UserId = 1, VocabularyId = 1, MemoryState = "Mastered",
            EasinessFactor = 2.75, Interval = 14, Repetition = 6, LastGrade = 5,
            NextReviewTime = DateTime.UtcNow.AddDays(14), RetentionScore = 88,
            CorrectCount = 12, WrongCount = 2
        };
        _context.UserVocabularyProgresses.Add(progress);
        return progress;
    }

    private PronunciationSkillProfileService Service() => new(
        _unitOfWork, new PronunciationMemoryImpactPolicy());

    private static object Snapshot(UserVocabularyProgress progress) => new
    {
        progress.MemoryState, progress.EasinessFactor, progress.Interval,
        progress.Repetition, progress.LastGrade, progress.NextReviewTime,
        progress.RetentionScore, progress.CorrectCount, progress.WrongCount
    };

    private static PronunciationResultReleasedV1 Message(
        string accent, string classification, string resultCode, double score,
        DateTime? occurredAtUtc = null)
    {
        var attemptId = Guid.NewGuid();
        return new()
        {
            EventId = Guid.NewGuid(), AudioAttemptId = attemptId,
            DeduplicationKey = PronunciationSkillProfileService.ExpectedDeduplicationKey(attemptId),
            OccurredAtUtc = occurredAtUtc ?? DateTime.UtcNow,
            UserId = 1, VocabularyId = 1, TargetAccent = accent,
            AccuracyScore = score, FluencyScore = score,
            CompletenessScore = score, PronunciationScore = score,
            Classification = classification, ResultCode = resultCode,
            AssessmentPolicyVersion = "pronunciation-score-v1",
            PublicationPolicyVersion = "pronunciation-release-v1",
            Provider = "fake", ProviderVersion = "2"
        };
    }

    private static PronunciationResultReleasedV1 CopyWithNewEventId(
        PronunciationResultReleasedV1 source) => new()
        {
            EventId = Guid.NewGuid(), AudioAttemptId = source.AudioAttemptId,
            DeduplicationKey = source.DeduplicationKey,
            OccurredAtUtc = source.OccurredAtUtc, UserId = source.UserId,
            VocabularyId = source.VocabularyId, TargetAccent = source.TargetAccent,
            AccuracyScore = source.AccuracyScore, FluencyScore = source.FluencyScore,
            CompletenessScore = source.CompletenessScore,
            PronunciationScore = source.PronunciationScore,
            Classification = source.Classification, ResultCode = source.ResultCode,
            ScoreCapReason = source.ScoreCapReason,
            AssessmentPolicyVersion = source.AssessmentPolicyVersion,
            PublicationPolicyVersion = source.PublicationPolicyVersion,
            Provider = source.Provider, ProviderVersion = source.ProviderVersion,
            EligibilityReasonCode = source.EligibilityReasonCode
        };
}
