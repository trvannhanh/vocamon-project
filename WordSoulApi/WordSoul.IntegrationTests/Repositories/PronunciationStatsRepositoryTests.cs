using FluentAssertions;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.IntegrationTests.Repositories;

public sealed class PronunciationStatsRepositoryTests : IntegrationTestBase
{
    [Fact]
    public async Task Stats_separate_incompatible_cohorts_and_rank_weak_words_only_for_sufficient_sample()
    {
        var now = DateTime.UtcNow;
        SeedUsersAndWords();
        _context.PronunciationAttempts.AddRange(
            Completed(1, 1, now, "en-US", "score-v2", "fake", "2", PronunciationResult.Perfect, 90),
            Completed(1, 1, now.AddMinutes(-1), "en-US", "score-v2", "fake", "2", PronunciationResult.NearMiss, 70),
            Completed(1, 1, now.AddMinutes(-2), "en-US", "score-v2", "fake", "2", PronunciationResult.Wrong, 50),
            Completed(1, 2, now.AddMinutes(-3), "en-US", "score-v2", "fake", "2", PronunciationResult.Perfect, 85),
            Completed(1, 2, now.AddMinutes(-4), "en-US", "score-v2", "fake", "2", PronunciationResult.NearMiss, 60),
            Completed(1, 1, now.AddDays(-1), "en-GB", "score-v2", "fake", "2", PronunciationResult.Perfect, 95),
            Completed(1, 1, now.AddDays(-1).AddMinutes(-1), "en-GB", "score-v2", "fake", "2", PronunciationResult.Wrong, 40),
            Completed(1, 1, now.AddDays(-2), "en-US", "score-v2", "fake", "1", PronunciationResult.Perfect, 88),
            TechnicalFailure(1, 1, now),
            SubstandardAudio(1, 1, now),
            IncompleteCompleted(1, 1, now),
            Completed(2, 1, now.AddMinutes(1), "en-US", "score-v2", "fake", "2", PronunciationResult.Perfect, 100));
        await _context.SaveChangesAsync();

        var stats = await _unitOfWork.PronunciationAttempt.GetUserStatsAsync(1);

        stats.TotalScoredAttemptsAcrossCohorts.Should().Be(8);
        stats.TotalTechnicalFailures.Should().Be(1);
        stats.TotalSubstandardAudioAttempts.Should().Be(1);
        stats.ExcludedIncompleteResults.Should().Be(1);
        stats.CompatibleCohortCount.Should().Be(3);
        stats.SampleState.Should().Be(PronunciationStatsSampleState.Sufficient);
        stats.WarningCode.Should().BeNull();
        stats.SelectedCohort.Should().NotBeNull();
        stats.SelectedCohort!.TargetAccent.Should().Be("en-US");
        stats.SelectedCohort.ProviderVersion.Should().Be("2");
        stats.SelectedCohort.TotalAttempts.Should().Be(5);
        stats.SelectedCohort.PerfectCount.Should().Be(2);
        stats.SelectedCohort.PerfectRate.Should().Be(40);
        stats.SelectedCohort.AveragePronunciationScore.Should().Be(71);
        stats.SelectedCohort.DistinctWordsPracticed.Should().Be(2);
        stats.SelectedCohort.WordsNeedingImprovement.Should().HaveCount(2);
        stats.SelectedCohort.WordsNeedingImprovement[0].VocabularyId.Should().Be(1);
        stats.Cohorts.Single(x => x.TargetAccent == "en-GB").Should().Match<PronunciationStatsCohortDto>(x =>
            x.TotalAttempts == 2 && x.SampleState == PronunciationStatsSampleState.Limited &&
            x.WarningCode == "LIMITED_SAMPLE" && x.WordsNeedingImprovement.Count == 0);
    }

    [Fact]
    public async Task Stats_report_no_data_without_treating_failures_as_learning_results()
    {
        SeedUsersAndWords();
        _context.PronunciationAttempts.AddRange(
            TechnicalFailure(1, 1, DateTime.UtcNow),
            SubstandardAudio(1, 1, DateTime.UtcNow),
            IncompleteCompleted(1, 1, DateTime.UtcNow));
        await _context.SaveChangesAsync();

        var stats = await _unitOfWork.PronunciationAttempt.GetUserStatsAsync(1);

        stats.TotalScoredAttemptsAcrossCohorts.Should().Be(0);
        stats.TotalTechnicalFailures.Should().Be(1);
        stats.TotalSubstandardAudioAttempts.Should().Be(1);
        stats.ExcludedIncompleteResults.Should().Be(1);
        stats.SampleState.Should().Be(PronunciationStatsSampleState.NoData);
        stats.WarningCode.Should().Be("NO_SCORABLE_DATA");
        stats.SelectedCohort.Should().BeNull();
        stats.Cohorts.Should().BeEmpty();
    }

    [Fact]
    public async Task Trend_source_is_owner_scoped_windowed_ordered_and_scorable_only()
    {
        var from = DateTime.UtcNow.Date.AddDays(-7);
        var to = from.AddDays(7);
        SeedUsersAndWords();
        _context.PronunciationAttempts.AddRange(
            Completed(1, 1, from.AddDays(2), "en-US", "score-v1", "fake", "1",
                PronunciationResult.NearMiss, 70),
            Completed(1, 1, from.AddDays(3), "en-US", "score-v1", "fake", "1",
                PronunciationResult.Perfect, 90),
            Completed(1, 1, from.AddDays(-1), "en-US", "score-v1", "fake", "1",
                PronunciationResult.Perfect, 100),
            Completed(2, 1, from.AddDays(1), "en-US", "score-v1", "fake", "1",
                PronunciationResult.Perfect, 100),
            TechnicalFailure(1, 1, from.AddDays(1)),
            IncompleteCompleted(1, 1, from.AddDays(1)));
        await _context.SaveChangesAsync();

        var rows = await _unitOfWork.PronunciationAttempt.GetTrendRowsAsync(1, from, to);

        rows.Should().HaveCount(2);
        rows.Select(x => x.PronunciationScore).Should().ContainInOrder(70, 90);
        rows.Should().OnlyContain(x => x.TargetAccent == "en-US" && x.PolicyVersion == "score-v1");
    }

    private void SeedUsersAndWords()
    {
        _context.Users.AddRange(
            new User { Id = 1, Email = "stats-owner@wordsoul.local" },
            new User { Id = 2, Email = "stats-other@wordsoul.local" });
        _context.Vocabularies.AddRange(
            new Vocabulary { Id = 1, Word = "hello" },
            new Vocabulary { Id = 2, Word = "world" });
    }

    private static PronunciationAttempt Completed(int userId, int vocabularyId, DateTime at, string accent,
        string policy, string provider, string providerVersion, PronunciationResult result, double score)
    {
        var attempt = Base(userId, vocabularyId, at, PronunciationAttemptStatus.Completed,
            accent, policy, provider, providerVersion);
        attempt.Result = result;
        attempt.PronunciationScore = score;
        attempt.AccuracyScore = score;
        attempt.FluencyScore = score;
        attempt.CompletenessScore = score;
        attempt.Classification = result == PronunciationResult.Perfect ? "MASTERED" : "NEEDS_PRACTICE";
        return attempt;
    }

    private static PronunciationAttempt TechnicalFailure(int userId, int vocabularyId, DateTime at)
    {
        var attempt = Base(userId, vocabularyId, at, PronunciationAttemptStatus.TechnicalFailure,
            "en-US", "score-v2", "fake", "2");
        attempt.FailureCode = "PROVIDER_TECHNICAL_FAILURE";
        return attempt;
    }

    private static PronunciationAttempt SubstandardAudio(int userId, int vocabularyId, DateTime at)
    {
        var attempt = Base(userId, vocabularyId, at, PronunciationAttemptStatus.SubstandardAudio,
            "en-US", "score-v2", "fake", "2");
        attempt.FailureCode = "AUDIO_QUALITY_INSUFFICIENT";
        return attempt;
    }

    private static PronunciationAttempt IncompleteCompleted(int userId, int vocabularyId, DateTime at) =>
        Base(userId, vocabularyId, at, PronunciationAttemptStatus.Completed, "en-US", "score-v2", "fake", "2");

    private static PronunciationAttempt Base(int userId, int vocabularyId, DateTime at,
        PronunciationAttemptStatus status, string accent, string policy, string provider, string providerVersion) => new()
        {
            AudioAttemptId = Guid.NewGuid(),
            UserId = userId,
            VocabularyId = vocabularyId,
            AttemptTime = at,
            CompletedAt = at.AddSeconds(1),
            Fingerprint = Guid.NewGuid().ToString("N"),
            Status = status,
            TargetAccent = accent,
            ReferenceTextSnapshot = vocabularyId == 1 ? "hello" : "world",
            PolicyVersion = policy,
            QuotaPolicyVersion = "pronunciation-quota-v1",
            Provider = provider,
            ProviderVersion = providerVersion
        };
}
