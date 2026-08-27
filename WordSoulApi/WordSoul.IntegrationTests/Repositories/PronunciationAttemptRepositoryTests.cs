using FluentAssertions;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.IntegrationTests.Repositories;

public sealed class PronunciationAttemptRepositoryTests : IntegrationTestBase
{
    [Fact]
    public void Current_model_persists_no_raw_audio_or_provider_payload_fields()
    {
        var entityType = _context.Model.FindEntityType(typeof(PronunciationAttempt));
        entityType.Should().NotBeNull();

        var properties = entityType!.GetProperties()
            .Select(property => property.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        properties.Should().NotContain(new[]
        {
            "AzureRawResponse", "RawProviderResponse", "RawAudio", "AudioBlob",
            "AudioBytes", "AudioPath", "AudioUrl", "PresignedUrl"
        });
    }

    [Fact]
    public async Task Reserve_blocks_the_eleventh_scored_attempt_for_a_vocabulary()
    {
        var now = UtcTodayAtNoon();
        await SeedAsync(now, Enumerable.Range(0, 10).Select(_ => Completed(1, 1, now)));

        var result = await ReserveAsync(Processing(1, 1, now), now);

        result.Should().BeEquivalentTo(new
        {
            Reserved = false,
            ExceededScope = "VOCABULARY_DAILY",
            Limit = 10,
            RetryAtUtc = now.Date.AddDays(1)
        });
    }

    [Fact]
    public async Task Reserve_blocks_the_fifty_first_scored_attempt_for_a_user()
    {
        var now = UtcTodayAtNoon();
        var attempts = Enumerable.Range(1, 50).Select(vocabularyId => Completed(1, vocabularyId, now));
        await SeedAsync(now, attempts, vocabularyCount: 51);

        var result = await ReserveAsync(Processing(1, 51, now), now);

        result.ExceededScope.Should().Be("USER_DAILY");
        result.Limit.Should().Be(50);
        result.Reserved.Should().BeFalse();
    }

    [Fact]
    public async Task Technical_failures_and_stale_processing_reservations_do_not_consume_quota()
    {
        var now = UtcTodayAtNoon();
        var excluded = Enumerable.Range(0, 5).Select(_ => Failed(1, 1, now))
            .Concat(Enumerable.Range(0, 5).Select(_ => Processing(1, 1, now.AddMinutes(-3))));
        await SeedAsync(now, excluded);

        var result = await ReserveAsync(Processing(1, 1, now), now);

        result.Reserved.Should().BeTrue();
    }

    [Fact]
    public async Task Recent_processing_reservations_temporarily_consume_quota()
    {
        var now = UtcTodayAtNoon();
        await SeedAsync(now, Enumerable.Range(0, 10).Select(_ => Processing(1, 1, now.AddMinutes(-1))));

        var result = await ReserveAsync(Processing(1, 1, now), now);

        result.Reserved.Should().BeFalse();
        result.ExceededScope.Should().Be("VOCABULARY_DAILY");
    }

    [Fact]
    public async Task Attempts_before_the_current_utc_day_do_not_consume_quota()
    {
        var now = UtcTodayAtNoon();
        await SeedAsync(now, Enumerable.Range(0, 10).Select(_ => Completed(1, 1, now.Date.AddTicks(-1))));

        var result = await ReserveAsync(Processing(1, 1, now), now);

        result.Reserved.Should().BeTrue();
    }

    [Fact]
    public async Task Practice_summary_uses_only_completed_scores_and_exposes_average()
    {
        var now = UtcTodayAtNoon();
        var weak = Completed(1, 1, now.AddHours(-2));
        weak.PronunciationScore = 40; weak.Classification = "SUBSTANDARD"; weak.CompletedAt = now.AddHours(-2);
        var improved = Completed(1, 1, now.AddHours(-1));
        improved.PronunciationScore = 60; improved.Classification = "DEVELOPING"; improved.CompletedAt = now.AddHours(-1);
        var failed = Failed(1, 1, now); failed.PronunciationScore = 0;
        await SeedAsync(now, [weak, improved, failed]);

        var summaries = await _unitOfWork.PronunciationAttempt.GetPracticeSummariesAsync(1);

        summaries.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            VocabularyId = 1,
            SubstandardCount = 1,
            ScoredAttemptCount = 2,
            AveragePronunciationScore = 50d,
            LastPronunciationAtUtc = now.AddHours(-1)
        });
    }

    [Fact]
    public async Task Practice_summary_snapshot_excludes_attempts_completed_after_cursor_time()
    {
        var now = UtcTodayAtNoon();
        var beforeSnapshot = Completed(1, 1, now.AddHours(-2));
        beforeSnapshot.PronunciationScore = 40;
        beforeSnapshot.Classification = "SUBSTANDARD";
        beforeSnapshot.CompletedAt = now.AddHours(-2);
        var afterSnapshot = Completed(1, 1, now.AddHours(-1));
        afterSnapshot.PronunciationScore = 100;
        afterSnapshot.Classification = "MASTERED";
        afterSnapshot.CompletedAt = now.AddHours(-1);
        await SeedAsync(now, [beforeSnapshot, afterSnapshot]);

        var summaries = await _unitOfWork.PronunciationAttempt.GetPracticeSummariesAsync(
            1, now.AddMinutes(-90));

        summaries.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            VocabularyId = 1,
            SubstandardCount = 1,
            ScoredAttemptCount = 1,
            AveragePronunciationScore = 40d,
            LastPronunciationAtUtc = now.AddHours(-2)
        });
    }

    private async Task SeedAsync(DateTime now, IEnumerable<PronunciationAttempt> attempts, int vocabularyCount = 1)
    {
        _context.Users.Add(new User { Id = 1, Email = "quota-test@wordsoul.local" });
        _context.Vocabularies.AddRange(Enumerable.Range(1, vocabularyCount)
            .Select(id => new Vocabulary { Id = id, Word = $"word-{id}" }));
        _context.PronunciationAttempts.AddRange(attempts);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
    }

    private Task<WordSoul.Application.Interfaces.Repositories.PronunciationQuotaReservationResult> ReserveAsync(
        PronunciationAttempt attempt, DateTime now) =>
        _unitOfWork.PronunciationAttempt.TryReserveQuotaAsync(attempt, now.Date, now.Date.AddDays(1),
            now.AddMinutes(-2), 50, 10);

    private static PronunciationAttempt Completed(int userId, int vocabularyId, DateTime at) =>
        Attempt(userId, vocabularyId, at, PronunciationAttemptStatus.Completed);

    private static PronunciationAttempt Failed(int userId, int vocabularyId, DateTime at) =>
        Attempt(userId, vocabularyId, at, PronunciationAttemptStatus.TechnicalFailure);

    private static PronunciationAttempt Processing(int userId, int vocabularyId, DateTime at) =>
        Attempt(userId, vocabularyId, at, PronunciationAttemptStatus.Processing);

    private static PronunciationAttempt Attempt(int userId, int vocabularyId, DateTime at,
        PronunciationAttemptStatus status) => new()
    {
        AudioAttemptId = Guid.NewGuid(),
        UserId = userId,
        VocabularyId = vocabularyId,
        AttemptTime = at,
        Fingerprint = Guid.NewGuid().ToString("N"),
        Status = status,
        TargetAccent = "en-US",
        ReferenceTextSnapshot = $"word-{vocabularyId}",
        PolicyVersion = "pronunciation-score-v1",
        QuotaPolicyVersion = "pronunciation-quota-v1",
        Provider = "fake",
        ProviderVersion = "1"
    };

    private static DateTime UtcTodayAtNoon() => DateTime.UtcNow.Date.AddHours(12);
}
