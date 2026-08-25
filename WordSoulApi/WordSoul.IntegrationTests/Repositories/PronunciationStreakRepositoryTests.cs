using FluentAssertions;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.IntegrationTests.Repositories;

public sealed class PronunciationStreakRepositoryTests : IntegrationTestBase
{
    [Fact]
    public async Task Different_mastered_vocabulary_increments_global_streak()
    {
        await SeedAsync();
        var first = await CompleteAsync(Attempt(1, "pronunciation-score-v1"), qualifies: true);
        var second = await CompleteAsync(Attempt(2, "pronunciation-score-v1"), qualifies: true);

        first.ConsecutiveMasteredCount.Should().Be(1);
        second.ConsecutiveMasteredCount.Should().Be(2);
        second.Disposition.Should().Be("INCREMENTED");
    }

    [Fact]
    public async Task Same_vocabulary_only_contributes_once_per_utc_day()
    {
        await SeedAsync();
        await CompleteAsync(Attempt(1, "pronunciation-score-v1"), qualifies: true);
        var duplicate = await CompleteAsync(Attempt(1, "pronunciation-score-v1"), qualifies: true);

        duplicate.ConsecutiveMasteredCount.Should().Be(1);
        duplicate.Disposition.Should().Be("PRESERVED_DUPLICATE_VOCABULARY_DAY");
    }

    [Fact]
    public async Task Valid_non_mastered_result_resets_streak()
    {
        await SeedAsync();
        await CompleteAsync(Attempt(1, "pronunciation-score-v1"), qualifies: true);
        var reset = await CompleteAsync(Attempt(2, "pronunciation-score-v1", PronunciationFeedbackPolicy.NeedsPractice),
            qualifies: false);
        var restarted = await CompleteAsync(Attempt(3, "pronunciation-score-v1"), qualifies: true);

        reset.ConsecutiveMasteredCount.Should().Be(0);
        reset.Disposition.Should().Be("RESET_NOT_MASTERED");
        restarted.ConsecutiveMasteredCount.Should().Be(1);
    }

    [Fact]
    public async Task Policy_change_starts_a_new_streak_without_rewriting_history()
    {
        await SeedAsync();
        var oldAttempt = Attempt(1, "pronunciation-score-v1");
        await CompleteAsync(oldAttempt, qualifies: true);
        var current = await CompleteAsync(Attempt(2, "pronunciation-score-v2"), qualifies: true);

        current.ConsecutiveMasteredCount.Should().Be(1);
        current.Disposition.Should().Be("RESET_POLICY_CHANGED_AND_INCREMENTED");
        var persistedOld = await _context.PronunciationAttempts.FindAsync(oldAttempt.Id);
        persistedOld!.ConsecutivePerfectCount.Should().Be(1);
        persistedOld.PolicyVersion.Should().Be("pronunciation-score-v1");
    }

    [Fact]
    public async Task Technical_failure_does_not_increment_or_break_streak()
    {
        await SeedAsync();
        await CompleteAsync(Attempt(1, "pronunciation-score-v1"), qualifies: true);
        await CompleteAsync(Attempt(2, "pronunciation-score-v1"), qualifies: true);
        var failed = Attempt(3, "pronunciation-score-v1");
        failed.Status = PronunciationAttemptStatus.TechnicalFailure;
        _context.PronunciationAttempts.Add(failed);
        await _context.SaveChangesAsync();

        var continued = await CompleteAsync(Attempt(3, "pronunciation-score-v1"), qualifies: true);

        continued.ConsecutiveMasteredCount.Should().Be(3);
    }

    [Fact]
    public async Task Same_vocabulary_can_contribute_again_on_the_next_utc_day()
    {
        await SeedAsync();
        var yesterday = Attempt(1, "pronunciation-score-v1");
        yesterday.AttemptTime = DateTime.UtcNow.Date.AddMinutes(-1);
        await CompleteAsync(yesterday, qualifies: true);

        var today = await CompleteAsync(Attempt(1, "pronunciation-score-v1"), qualifies: true);

        today.ConsecutiveMasteredCount.Should().Be(2);
        today.Disposition.Should().Be("INCREMENTED");
    }

    private async Task SeedAsync()
    {
        _context.Users.Add(new User { Id = 1, Email = "streak-test@wordsoul.local" });
        _context.Vocabularies.AddRange(Enumerable.Range(1, 3)
            .Select(id => new Vocabulary { Id = id, Word = $"word-{id}" }));
        await _context.SaveChangesAsync();
    }

    private async Task<WordSoul.Application.Interfaces.Repositories.PronunciationStreakUpdateResult> CompleteAsync(
        PronunciationAttempt attempt, bool qualifies)
    {
        _context.PronunciationAttempts.Add(attempt);
        await _context.SaveChangesAsync();
        attempt.Status = PronunciationAttemptStatus.Completed;
        attempt.CompletedAt = DateTime.UtcNow;
        return await _unitOfWork.PronunciationAttempt.CompleteWithStreakAsync(attempt, qualifies);
    }

    private static PronunciationAttempt Attempt(int vocabularyId, string policyVersion,
        string classification = PronunciationFeedbackPolicy.Mastered) => new()
    {
        AudioAttemptId = Guid.NewGuid(),
        UserId = 1,
        VocabularyId = vocabularyId,
        AttemptTime = DateTime.UtcNow,
        Fingerprint = Guid.NewGuid().ToString("N"),
        Status = PronunciationAttemptStatus.Processing,
        TargetAccent = "en-US",
        ReferenceTextSnapshot = $"word-{vocabularyId}",
        PolicyVersion = policyVersion,
        QuotaPolicyVersion = "pronunciation-quota-v1",
        Provider = "fake",
        ProviderVersion = "1",
        Classification = classification
    };
}
