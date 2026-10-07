using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services;

public sealed class PronunciationPracticeServiceTests
{
    [Fact]
    public void Assessment_contract_does_not_expose_reward_or_balance_truth()
    {
        var properties = typeof(PronunciationAssessResponse).GetProperties()
            .Select(property => property.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        properties.Should().NotContain(new[]
        {
            "XpAwarded", "PetXpMultiplier", "RewardAmount", "CurrencyCode", "BalanceAfter",
            "PetId", "PetEffectPolicyVersion", "AppliedPetEffects"
        });
    }

    [Fact]
    public void Pronunciation_attempt_persistence_has_no_pet_effect_academic_override()
    {
        var properties = typeof(PronunciationAttempt).GetProperties()
            .Select(property => property.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        properties.Should().NotContain(new[]
        {
            "PetEffectPolicyVersion", "PetScoreMultiplier", "PetClassificationOverride",
            "PetMemoryStateOverride", "PetSrsIntervalMultiplier"
        });
    }

    [Theory]
    [InlineData(true, VoiceConsentDecision.Granted)]
    [InlineData(false, VoiceConsentDecision.Withdrawn)]
    public async Task Consent_decisions_are_appended(bool granted, VoiceConsentDecision expected)
    {
        var fixture = CreateFixture();
        await fixture.Service.RecordConsentAsync(7, granted);
        fixture.Consent.Verify(x => x.AddAsync(It.Is<VoiceConsentRecord>(r =>
            r.UserId == 7 && r.PolicyVersion == "voice-v1" && r.Decision == expected),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Model_playback_is_measured_without_consent_attempt_or_provider_call()
    {
        var fixture = CreateFixture(consented: false);
        var eventId = Guid.NewGuid();

        await fixture.Service.RecordModelPlaybackAsync(7, new PronunciationModelPlaybackDto
        {
            PlaybackEventId = eventId,
            VocabularyId = 9,
            PlaybackRate = .75,
            CacheHit = true,
            StartLatencyMs = 8
        });

        fixture.ActivityLog.Verify(x => x.CreateActivityLogAsync(It.Is<ActivityLog>(log =>
            log.UserId == 7 && log.Action == "PronunciationModelPlayback" &&
            log.Details != null && log.Details.Contains(eventId.ToString("N")) &&
            log.Details.Contains("r=0.75") && log.Details.Contains("c=1")),
            It.IsAny<CancellationToken>()), Times.Once);
        fixture.Attempts.Verify(x => x.TryReserveQuotaAsync(It.IsAny<PronunciationAttempt>(),
            It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int>(),
            It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        fixture.Provider.Verify(x => x.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Paused_assessment_still_allows_model_playback_without_fake_result()
    {
        var fixture = CreateFixture(assessmentEnabled: false);

        await fixture.Service.RecordModelPlaybackAsync(7, new PronunciationModelPlaybackDto
        {
            PlaybackEventId = Guid.NewGuid(), VocabularyId = 9, PlaybackRate = 1,
            CacheHit = true, StartLatencyMs = 5
        });
        var assess = () => fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);

        await assess.Should().ThrowAsync<PronunciationUnavailableException>();
        fixture.ActivityLog.Verify(x => x.CreateActivityLogAsync(It.IsAny<ActivityLog>(),
            It.IsAny<CancellationToken>()), Times.Once);
        fixture.Provider.Verify(x => x.AssessAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        fixture.Attempts.Verify(x => x.TryReserveQuotaAsync(
            It.IsAny<PronunciationAttempt>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(),
            It.IsAny<DateTime>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Model_playback_rejects_unsupported_rate_before_writing_telemetry()
    {
        var fixture = CreateFixture();

        await Assert.ThrowsAsync<BadRequestException>(() => fixture.Service.RecordModelPlaybackAsync(7,
            new PronunciationModelPlaybackDto
            {
                PlaybackEventId = Guid.NewGuid(), VocabularyId = 9, PlaybackRate = .5,
                CacheHit = false, StartLatencyMs = 10
            }));

        fixture.ActivityLog.Verify(x => x.CreateActivityLogAsync(It.IsAny<ActivityLog>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Model_playback_allows_an_eligible_starter_without_synthetic_progress()
    {
        var fixture = CreateFixture(consented: false);
        fixture.Progress.Setup(x => x.GetUserVocabularyProgressAsync(7, 9, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserVocabularyProgress?)null);
        var starter = Vocabulary(true); starter.Word = "cat";
        fixture.Vocab.Setup(x => x.GetVocabularyByIdAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(starter);

        await fixture.Service.RecordModelPlaybackAsync(7, new PronunciationModelPlaybackDto
        {
            PlaybackEventId = Guid.NewGuid(), VocabularyId = 9, PlaybackRate = 1,
            CacheHit = false, StartLatencyMs = 20
        });

        fixture.ActivityLog.Verify(x => x.CreateActivityLogAsync(It.IsAny<ActivityLog>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Assess_requires_current_consent_before_reading_provider()
    {
        var fixture = CreateFixture(consented: false);
        await Assert.ThrowsAsync<VoiceConsentRequiredException>(() => fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null));
        fixture.Provider.Verify(x => x.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Same_attempt_and_fingerprint_returns_saved_result_without_second_provider_call()
    {
        var fixture = CreateFixture();
        var id = Guid.NewGuid();
        var first = await fixture.Service.AssessPronunciationAsync(7, id, 9, "en-US", 1000, Wav(), "audio/wav", null);
        var second = await fixture.Service.AssessPronunciationAsync(7, id, 9, "en-US", 1000, Wav(), "audio/wav", null);
        first.Status.Should().Be("Completed");
        second.AudioAttemptId.Should().Be(id);
        fixture.Provider.Verify(x => x.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), "audio/wav", "water", "en-US", It.IsAny<CancellationToken>()), Times.Once);
        fixture.Attempts.Verify(x => x.CompleteWithStreakAsync(It.IsAny<PronunciationAttempt>(), true,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Same_attempt_with_different_payload_is_conflict()
    {
        var fixture = CreateFixture(); var id = Guid.NewGuid();
        await fixture.Service.AssessPronunciationAsync(7, id, 9, "en-US", 1000, Wav(), "audio/wav", null);
        await Assert.ThrowsAsync<IdempotencyConflictException>(() => fixture.Service.AssessPronunciationAsync(
            7, id, 9, "en-US", 1200, Wav(), "audio/wav", null));
    }

    [Fact]
    public async Task British_variant_uses_matching_reference_and_provider_locale()
    {
        var fixture = CreateFixture();

        var result = await fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-GB", 1000, Wav(), "audio/wav", null);

        result.TargetAccent.Should().Be("en-GB");
        fixture.Provider.Verify(x => x.AssessAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), "audio/wav", "water", "en-GB",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Accent_without_verified_variant_is_rejected_before_provider_call()
    {
        var fixture = CreateFixture();
        var cat = VocabularyFromAsset(9,
            PronunciationStarterCatalog.Assets.Single(x => x.Word == "cat"));
        fixture.Vocab.Setup(x => x.GetVocabularyByIdAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cat);

        var exception = await Assert.ThrowsAsync<PronunciationAccentVariantNotAvailableException>(() =>
            fixture.Service.AssessPronunciationAsync(
                7, Guid.NewGuid(), 9, "en-GB", 1000, Wav(), "audio/wav", null));

        exception.TargetAccent.Should().Be("en-GB");
        fixture.Provider.Verify(x => x.AssessAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Reusing_attempt_id_with_another_available_accent_is_idempotency_conflict()
    {
        var fixture = CreateFixture();
        var id = Guid.NewGuid();
        await fixture.Service.AssessPronunciationAsync(
            7, id, 9, "en-US", 1000, Wav(), "audio/wav", null);

        await Assert.ThrowsAsync<IdempotencyConflictException>(() =>
            fixture.Service.AssessPronunciationAsync(
                7, id, 9, "en-GB", 1000, Wav(), "audio/wav", null));

        fixture.Provider.Verify(x => x.AssessAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(), "water",
            It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Concurrent_same_attempt_calls_provider_once()
    {
        var fixture = CreateFixture(); var id = Guid.NewGuid();
        var calls = new[]
        {
            fixture.Service.AssessPronunciationAsync(7, id, 9, "en-US", 1000, Wav(), "audio/wav", null),
            fixture.Service.AssessPronunciationAsync(7, id, 9, "en-US", 1000, Wav(), "audio/wav", null)
        };
        await Task.WhenAll(calls);
        fixture.Provider.Verify(x => x.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Provider_failure_is_technical_and_has_no_score()
    {
        var fixture = CreateFixture(providerFailure: true);
        var result = await fixture.Service.AssessPronunciationAsync(7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);
        result.Status.Should().Be("TechnicalFailure");
        result.PronunciationScore.Should().BeNull();
        result.Result.Should().BeNull();
        result.ConsecutiveMasteredCount.Should().BeNull();
        fixture.Attempts.Verify(x => x.CompleteWithStreakAsync(It.IsAny<PronunciationAttempt>(),
            It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
        fixture.OperationalMetrics.Verify(x => x.RecordProviderCall(
            "test", "1", It.Is<double>(value => value >= 0), 1, "failure"), Times.Once);
        fixture.OperationalMetrics.Verify(x => x.RecordAttemptOutcome(
            "test", "1", "pronunciation-score-v1", "technical_failure", "system"), Times.Once);
    }

    [Fact]
    public async Task Exhausted_speech_budget_creates_retryable_technical_failure_without_score_or_provider_call()
    {
        var guard = new Mock<ISpeechProviderGuard>();
        guard.Setup(x => x.TryAcquireAsync(SpeechCapability.Pronunciation, 1,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SpeechAdmission(false, "SPEECH_MONTHLY_BUDGET_EXHAUSTED"));
        var fixture = CreateFixture(speechProviderGuard: guard.Object, providerRequiresEgressGuard: true);

        var result = await fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);

        result.Status.Should().Be("TechnicalFailure");
        result.FailureCode.Should().Be("SPEECH_MONTHLY_BUDGET_EXHAUSTED");
        result.PronunciationScore.Should().BeNull();
        result.Result.Should().BeNull();
        result.CanRetry.Should().BeTrue();
        fixture.Provider.Verify(x => x.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        fixture.Attempts.Verify(x => x.CompleteWithStreakAsync(It.IsAny<PronunciationAttempt>(),
            It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Fake_provider_bypasses_live_budget_guard()
    {
        var guard = new Mock<ISpeechProviderGuard>();
        guard.Setup(x => x.TryAcquireAsync(It.IsAny<SpeechCapability>(), It.IsAny<long>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SpeechAdmission(false, "SPEECH_BUDGET_UNAVAILABLE"));
        var fixture = CreateFixture(speechProviderGuard: guard.Object);

        var result = await fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);

        result.Status.Should().Be("Completed");
        guard.Verify(x => x.TryAcquireAsync(It.IsAny<SpeechCapability>(), It.IsAny<long>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Blocking_audio_quality_is_retryable_substandard_audio_not_a_score()
    {
        var fixture = CreateFixture(output: new PronunciationAssessmentOutput
        {
            AccuracyScore = double.NaN,
            FluencyScore = double.NaN,
            CompletenessScore = double.NaN,
            PronunciationScore = double.NaN,
            Confidence = .1,
            QualityFlags = ["EXCESSIVE_NOISE"]
        });

        var result = await fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);

        result.Status.Should().Be("SubstandardAudio");
        result.OutcomeNature.Should().Be("SubstandardAudio");
        result.FailureCode.Should().Be("AUDIO_QUALITY_INSUFFICIENT");
        result.PronunciationScore.Should().BeNull();
        result.Result.Should().BeNull();
        result.Classification.Should().BeNull();
        result.CanRetry.Should().BeTrue();
        fixture.Attempts.Verify(x => x.CompleteWithStreakAsync(It.IsAny<PronunciationAttempt>(),
            It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Low_confidence_result_is_policy_rejected_not_a_system_or_academic_failure()
    {
        var fixture = CreateFixture(output: new PronunciationAssessmentOutput
        {
            AccuracyScore = 90, FluencyScore = 90, CompletenessScore = 100,
            PronunciationScore = 92, Confidence = .59
        });

        var result = await fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);

        result.Status.Should().Be("TechnicalFailure");
        result.FailureCode.Should().Be("UNRELIABLE_RESULT");
        result.QualityFlags.Should().Contain("LOW_CONFIDENCE");
        result.PronunciationScore.Should().BeNull();
        fixture.OperationalMetrics.Verify(x => x.RecordAttemptOutcome(
            "test", "1", "pronunciation-score-v1", "technical_failure", "policy_rejected"), Times.Once);
        fixture.Attempts.Verify(x => x.CompleteWithStreakAsync(
            It.IsAny<PronunciationAttempt>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Mastered_result_returns_versioned_streak_without_awarding_rewards()
    {
        var fixture = CreateFixture(output: Output(95, 92, 96, 94));

        var result = await fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);

        result.ConsecutiveMasteredCount.Should().Be(1);
        result.StreakDisposition.Should().Be("INCREMENTED");
        result.StreakPolicyVersion.Should().Be("pronunciation-score-v1");
        fixture.Attempts.Verify(x => x.CompleteWithStreakAsync(
            It.Is<PronunciationAttempt>(attempt => attempt.XpAwarded == 0), true,
            It.IsAny<CancellationToken>()), Times.Once);
        fixture.OperationalMetrics.Verify(x => x.RecordAttemptOutcome(
            "test", "1", "pronunciation-score-v1", "completed", "valid"), Times.Once);
    }

    [Fact]
    public async Task Metric_emission_failure_does_not_block_a_valid_assessment()
    {
        var fixture = CreateFixture(metricsFailure: true);

        var result = await fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);

        result.Status.Should().Be("Completed");
    }

    [Fact]
    public async Task Consent_withdrawal_cancels_active_assessment_without_persisting_provider_result()
    {
        var providerStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var fixture = CreateFixture(blockProvider: true, providerStarted: providerStarted);

        var assessment = fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);
        await providerStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
        var queuedAssessment = fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);

        var withdrawal = await fixture.Service.RecordConsentAsync(7, false);

        withdrawal.Granted.Should().BeFalse();
        Func<Task> awaitAssessment = async () => await assessment;
        await awaitAssessment.Should().ThrowAsync<VoiceConsentRequiredException>();
        Func<Task> awaitQueuedAssessment = async () => await queuedAssessment;
        await awaitQueuedAssessment.Should().ThrowAsync<VoiceConsentRequiredException>();
        fixture.Attempts.Verify(x => x.TryReserveQuotaAsync(
            It.Is<PronunciationAttempt>(attempt =>
                attempt.Status == PronunciationAttemptStatus.TechnicalFailure &&
                attempt.FailureCode == "VOICE_CONSENT_WITHDRAWN" &&
                attempt.PronunciationScore == null && attempt.Classification == null &&
                attempt.PhonemeFeedbackJson == null && attempt.QualityFlagsJson == null),
            It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(),
            It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
        fixture.Attempts.Verify(x => x.CompleteWithStreakAsync(
            It.IsAny<PronunciationAttempt>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
        fixture.Provider.Verify(x => x.AssessAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsentWithdrawalDuringAudioCopy_ReturnsConsentErrorWithoutReservingAttempt()
    {
        var fixture = CreateFixture();
        using var audio = new BlockingCopyStream();
        var assessment = fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, audio, "audio/wav", null);
        await audio.Started.Task.WaitAsync(TimeSpan.FromSeconds(2));

        await fixture.Service.RecordConsentAsync(7, false);

        Func<Task> act = async () => await assessment;
        await act.Should().ThrowAsync<VoiceConsentRequiredException>();
        fixture.Attempts.Verify(x => x.TryReserveQuotaAsync(
            It.IsAny<PronunciationAttempt>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(),
            It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        fixture.Provider.Verify(x => x.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private sealed class BlockingCopyStream : MemoryStream
    {
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            Started.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }
    }

    [Fact]
    public async Task Quota_exhaustion_is_reported_before_calling_provider()
    {
        var fixture = CreateFixture(quotaAvailable: false);

        var exception = await Assert.ThrowsAsync<PronunciationQuotaExceededException>(() =>
            fixture.Service.AssessPronunciationAsync(7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null));

        exception.Scope.Should().Be("VOCABULARY_DAILY");
        exception.Limit.Should().Be(10);
        fixture.Provider.Verify(x => x.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Mastered_result_has_friendly_feedback_and_two_actions()
    {
        var fixture = CreateFixture(output: Output(95, 92, 96, 94));
        var result = await fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);

        result.Classification.Should().Be("MASTERED");
        result.FriendlyFeedback!.Headline.Should().Be("Xuất sắc!");
        result.FriendlyFeedback.EncouragementMessage.Should().NotBeNullOrWhiteSpace();
        result.FriendlyFeedback.SuggestedActions.Should().Contain(x => x.ActionType == "NEXT_WORD" && x.IsPrimary);
        result.FriendlyFeedback.SuggestedActions.Should().Contain(x => x.ActionType == "LISTEN_MODEL");
    }

    [Fact]
    public async Task Substandard_result_offers_slow_playback_without_judgmental_wording()
    {
        var fixture = CreateFixture(output: Output(35, 45, 55, 35));
        var result = await fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);

        result.Classification.Should().Be("SUBSTANDARD");
        result.FriendlyFeedback!.SuggestedActions.Should().Contain(x => x.ActionType == "SLOW_PLAYBACK");
        result.FriendlyFeedback.EncouragementMessage.Should().NotContain("dở tệ").And.NotContain("sai hoàn toàn");
    }

    [Fact]
    public async Task Priority_feedback_returns_only_two_weakest_phonemes_with_valid_spans()
    {
        var fixture = CreateFixture(output: Output(70, 70, 80, 70,
            new PhonemeAssessmentDetail { Phoneme = "h", AccuracyScore = 60, CharStartIndex = 0, CharLength = 1 },
            new PhonemeAssessmentDetail { Phoneme = "e", AccuracyScore = 65, CharStartIndex = 1, CharLength = 1 },
            new PhonemeAssessmentDetail { Phoneme = "l", AccuracyScore = 40, CharStartIndex = 2, CharLength = 1 },
            new PhonemeAssessmentDetail { Phoneme = "o", AccuracyScore = 35, CharStartIndex = 4, CharLength = 1 },
            new PhonemeAssessmentDetail { Phoneme = "invalid", AccuracyScore = 1, CharStartIndex = 20, CharLength = 1 }));
        var result = await fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);

        result.PriorityPhonemeFeedback!.PriorityWeakPhonemes.Select(x => x.PhonemeIpa)
            .Should().Equal("o", "l");
        result.PriorityPhonemeFeedback.PriorityWeakPhonemes.Should().OnlyContain(x => x.CharStartIndex < 5);
    }

    [Fact]
    public async Task History_maps_scored_and_technical_entries_with_page_metadata()
    {
        var fixture = CreateFixture();

        var result = await fixture.Service.GetHistoryAsync(
            7, 9, PronunciationHistoryKind.All, 1, 20);

        result.TotalCount.Should().Be(2);
        result.TotalPages.Should().Be(1);
        result.TotalScoredCount.Should().Be(1);
        result.TotalTechnicalFailureCount.Should().Be(1);
        result.Items[0].Should().Match<PronunciationHistoryDto>(x =>
            x.EntryType == "SCORED_RESULT" && x.TargetAccent == "en-GB" &&
            x.PolicyVersion == "pronunciation-score-v2" && x.PronunciationScore == 91);
        result.Items[1].Should().Match<PronunciationHistoryDto>(x =>
            x.EntryType == "TECHNICAL_FAULT" && x.OutcomeNature == "TechnicalFault" &&
            x.PronunciationScore == null &&
            x.FailureCode == "PROVIDER_TECHNICAL_FAILURE");
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 51)]
    public async Task History_rejects_invalid_pagination(int page, int pageSize)
    {
        var fixture = CreateFixture();

        await Assert.ThrowsAsync<BadRequestException>(() => fixture.Service.GetHistoryAsync(
            7, 9, PronunciationHistoryKind.All, page, pageSize));

        fixture.Attempts.Verify(x => x.GetHistoryPageAsync(It.IsAny<int>(), It.IsAny<int>(),
            It.IsAny<PronunciationHistoryKind>(), It.IsAny<int>(), It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Trend_splits_contiguous_segments_and_never_compares_unverified_policy_boundaries()
    {
        var fixture = CreateFixture();
        var day = DateTime.UtcNow.Date.AddDays(-3);
        fixture.Attempts.Setup(x => x.GetTrendRowsAsync(7, It.IsAny<DateTime>(), It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                TrendRow(1, day.AddHours(1), "score-v1", 90, PronunciationResult.Perfect),
                TrendRow(2, day.AddHours(2), "score-v1", 70, PronunciationResult.NearMiss),
                TrendRow(3, day.AddDays(1).AddHours(1), "score-v1", 80, PronunciationResult.Perfect),
                TrendRow(4, day.AddDays(1).AddHours(2), "score-v1", 60, PronunciationResult.Wrong),
                TrendRow(5, day.AddDays(1).AddHours(3), "score-v1", 75, PronunciationResult.NearMiss),
                TrendRow(6, day.AddDays(2), "score-v2", 85, PronunciationResult.Perfect),
                TrendRow(7, day.AddDays(2).AddHours(1), "score-v1", 88, PronunciationResult.Perfect)
            ]);

        var result = await fixture.Service.GetTrendAsync(7, 30);

        result.SampleState.Should().Be("Sufficient");
        result.Segments.Should().HaveCount(3);
        result.Segments[0].AttemptCount.Should().Be(5);
        result.Segments[0].Points.Should().HaveCount(2);
        result.Segments[0].Points[0].AveragePronunciationScore.Should().Be(80);
        result.Segments[2].PolicyVersion.Should().Be("score-v1");
        result.Segments[2].Sequence.Should().Be(3);
        result.Boundaries.Should().HaveCount(2).And.OnlyContain(x =>
            !x.ComparisonAllowed && x.ComparisonStatus == "UNVERIFIED_EQUIVALENCE" &&
            x.ChangeReasons.Contains("POLICY_CHANGED"));
    }

    [Theory]
    [InlineData(6)]
    [InlineData(91)]
    public async Task Trend_rejects_window_outside_supported_range(int windowDays)
    {
        var fixture = CreateFixture();

        await Assert.ThrowsAsync<BadRequestException>(() => fixture.Service.GetTrendAsync(7, windowDays));

        fixture.Attempts.Verify(x => x.GetTrendRowsAsync(It.IsAny<int>(), It.IsAny<DateTime>(),
            It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(40, 95, 90, 75, 55, "ACCURACY_GUARD_TRIGGERED", "SUBSTANDARD")]
    [InlineData(90, 85, 50, 88, 60, "COMPLETENESS_GUARD_TRIGGERED", "SUBSTANDARD")]
    [InlineData(90, 40, 90, 90, 72, "FLUENCY_PENALTY_SOFTENED", "GOOD")]
    public async Task Component_conflicts_apply_deterministic_cap_and_reason(double accuracy, double fluency,
        double completeness, double overall, double expectedScore, string expectedReason, string expectedClassification)
    {
        var fixture = CreateFixture(output: Output(accuracy, fluency, completeness, overall));
        var result = await fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);

        result.PronunciationScore.Should().Be(expectedScore);
        result.ScoreCapReason.Should().Be(expectedReason);
        result.Classification.Should().Be(expectedClassification);
    }

    [Theory]
    [InlineData("audio/ogg")]
    [InlineData("audio/webm")]
    public async Task Spoofed_mime_is_rejected(string mime)
    {
        var fixture = CreateFixture();
        await Assert.ThrowsAsync<BadRequestException>(() => fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), mime, null));
    }

    [Theory]
    [InlineData(499)]
    [InlineData(6001)]
    public async Task Invalid_word_duration_is_rejected(int durationMs)
    {
        var fixture = CreateFixture();
        await Assert.ThrowsAsync<BadRequestException>(() => fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", durationMs, Wav(), "audio/wav", null));
    }

    [Theory]
    [InlineData(44, 1000)]
    [InlineData(100, 1000)]
    [InlineData(7000, 1000)]
    public async Task InvalidSampleData_IsRejectedBeforeAttemptOrProvider(int samplesDuration, int claimedDuration)
    {
        var fixture = CreateFixture();
        var bytes = samplesDuration == 44 ? PronunciationPcmAudioTests.Wave()[..44] :
            PronunciationPcmAudioTests.Wave(samplesDuration);
        await Assert.ThrowsAsync<BadRequestException>(() => fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", claimedDuration, new MemoryStream(bytes), "audio/wav", null));
        fixture.Attempts.Verify(x => x.TryReserveQuotaAsync(
            It.IsAny<PronunciationAttempt>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(),
            It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        fixture.Provider.Verify(x => x.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Practice_list_uses_M05_attempt_summary_instead_of_memory_profile_columns()
    {
        var fixture = CreateFixture();

        var words = await fixture.Service.GetWordsForPracticeAsync(7);

        words.Should().ContainSingle().Which.Should().Match<PronunciationWordDto>(x =>
            x.VocabularyId == 9 && x.PronunciationWrongCount == 3 &&
            x.LastPronunciationAt != null && x.MemoryState == "Learning");
        fixture.Attempts.Verify(x => x.GetPracticeSummariesAsync(7,
            It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Practice_list_exposes_only_verified_accent_variants_with_default_first()
    {
        var fixture = CreateFixture();
        var water = Vocabulary(true);
        fixture.Progress.Setup(x => x.GetAllUserVocabularyProgressByUserAsync(
                7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new UserVocabularyProgress
            {
                UserId = 7, VocabularyId = 9, MemoryState = "Learning", Vocabulary = water
            }]);

        var word = (await fixture.Service.GetWordsForPracticeAsync(7)).Single();

        word.DefaultAccentCode.Should().Be("en-US");
        word.AccentVariants.Select(x => x.AccentCode).Should().Equal("en-US", "en-GB");
        word.AccentVariants.Should().OnlyContain(x => x.Provenance.License.Length > 0);
    }

    [Fact]
    public async Task Assessment_rejects_ineligible_vocabulary_before_calling_provider()
    {
        var fixture = CreateFixture(eligibleVocabulary: false);

        var exception = await Assert.ThrowsAsync<PronunciationWordNotEligibleException>(() =>
            fixture.Service.AssessPronunciationAsync(
                7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null));

        exception.ReasonCodes.Should().Contain(PronunciationEligibilityReasonCodes.AudioRightsNotCleared);
        fixture.Provider.Verify(x => x.AssessAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Practice_list_auto_excludes_vocabulary_without_cleared_audio_rights()
    {
        var fixture = CreateFixture(eligibleVocabulary: false);

        var words = await fixture.Service.GetWordsForPracticeAsync(7);

        words.Should().BeEmpty();
    }

    [Fact]
    public async Task Practice_list_orders_by_priority_and_exposes_explanation()
    {
        var fixture = CreateFixture();
        var weak = Vocabulary(true); weak.Id = 10; weak.Word = "think"; weak.Pronunciation = "/θɪŋk/";
        var strong = Vocabulary(true); strong.Id = 11; strong.Word = "table"; strong.Pronunciation = "/ˈteɪbəl/";
        fixture.Progress.Setup(x => x.GetAllUserVocabularyProgressByUserAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new UserVocabularyProgress { UserId = 7, VocabularyId = 11, MemoryState = "Learning", FirstLearnedAt = DateTime.UtcNow.AddDays(-20), Vocabulary = strong },
                new UserVocabularyProgress { UserId = 7, VocabularyId = 10, MemoryState = "Learning", FirstLearnedAt = DateTime.UtcNow.AddDays(-1), Vocabulary = weak }
            ]);
        fixture.Attempts.Setup(x => x.GetPracticeSummariesAsync(7, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new PronunciationPracticeSummary(10, 4, DateTime.UtcNow.AddDays(-1), 5, 40),
                new PronunciationPracticeSummary(11, 0, DateTime.UtcNow.AddDays(-1), 5, 95)
            ]);

        var words = await fixture.Service.GetWordsForPracticeAsync(7);

        words.Select(x => x.VocabularyId).Should().Equal(10, 11);
        words[0].PracticePriorityScore.Should().BeGreaterThan(words[1].PracticePriorityScore);
        words[0].PriorityExplanation.PolicyVersion.Should().Be(PronunciationPriorityCalculator.Version);
    }

    [Fact]
    public async Task New_user_receives_eligible_starter_words_without_synthetic_progress()
    {
        var fixture = CreateFixture();
        fixture.Progress.Setup(x => x.GetAllUserVocabularyProgressByUserAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var cat = VocabularyFromAsset(20, PronunciationStarterCatalog.Assets.Single(x => x.Word == "cat"));
        fixture.Vocab.Setup(x => x.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([cat]);
        fixture.Vocab.Setup(x => x.GetAllVocabulariesAsync(null, null, null,
                It.IsAny<CEFRLevel?>(), 1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        fixture.Attempts.Setup(x => x.GetPracticeSummariesAsync(7, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var words = await fixture.Service.GetWordsForPracticeAsync(7);

        words.Should().ContainSingle().Which.Should().Match<PronunciationWordDto>(x =>
            x.Word == "cat" && x.PracticeQueueMode == "STARTER" && x.StarterPosition == 1 &&
            x.StarterCatalogVersion == PronunciationStarterCatalog.Version &&
            x.AudioModelSample != null && x.AudioModelSample.AccentCode == "en-US" &&
            x.AudioModelSample.WaveformPeaks.Count == 50 &&
            x.AudioAttribution != null && x.AudioAttribution.License == "CC BY-SA 4.0");
        fixture.Progress.Verify(x => x.CreateUserVocabularyProgressAsync(
            It.IsAny<UserVocabularyProgress>(), It.IsAny<CancellationToken>()), Times.Never);
        fixture.UnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Five_completed_starter_words_switch_queue_to_adaptive_order()
    {
        var fixture = CreateFixture();
        fixture.Progress.Setup(x => x.GetAllUserVocabularyProgressByUserAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var cat = Vocabulary(true); cat.Id = 20; cat.Word = "cat"; cat.CEFRLevel = CEFRLevel.A1;
        var dog = Vocabulary(true); dog.Id = 21; dog.Word = "dog"; dog.CEFRLevel = CEFRLevel.A1;
        var sun = Vocabulary(true); sun.Id = 22; sun.Word = "sun"; sun.CEFRLevel = CEFRLevel.A1;
        var book = Vocabulary(true); book.Id = 23; book.Word = "book"; book.CEFRLevel = CEFRLevel.A1;
        var pen = Vocabulary(true); pen.Id = 24; pen.Word = "pen"; pen.CEFRLevel = CEFRLevel.A1;
        fixture.Vocab.Setup(x => x.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([cat, dog, sun, book, pen]);
        fixture.Vocab.Setup(x => x.GetAllVocabulariesAsync(null, null, null,
                It.IsAny<CEFRLevel?>(), 1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        fixture.Attempts.Setup(x => x.GetPracticeSummariesAsync(7, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new PronunciationPracticeSummary(20, 0, DateTime.UtcNow.AddDays(-1), 1, 95),
                new PronunciationPracticeSummary(21, 1, DateTime.UtcNow.AddDays(-1), 1, 40),
                new PronunciationPracticeSummary(22, 0, DateTime.UtcNow.AddDays(-1), 1, 80),
                new PronunciationPracticeSummary(23, 0, DateTime.UtcNow.AddDays(-1), 1, 80),
                new PronunciationPracticeSummary(24, 0, DateTime.UtcNow.AddDays(-1), 1, 80)
            ]);

        var words = await fixture.Service.GetWordsForPracticeAsync(7);

        words.First().VocabularyId.Should().Be(21);
        words.Should().OnlyContain(x => x.PracticeQueueMode == "ADAPTIVE_STARTER");
    }

    [Fact]
    public async Task Practice_pages_clamp_to_minimum_and_do_not_repeat_words_across_cursors()
    {
        var fixture = CreateFixture();
        var vocabularies = LearnedVocabularies(12);
        fixture.Progress.Setup(x => x.GetAllUserVocabularyProgressByUserAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vocabularies.Select(vocabulary => new UserVocabularyProgress
            {
                UserId = 7, VocabularyId = vocabulary.Id, MemoryState = "Learning",
                FirstLearnedAt = DateTime.UtcNow.AddDays(-10), Vocabulary = vocabulary
            }).ToList());
        var snapshotTimes = new List<DateTime>();
        fixture.Attempts.Setup(x => x.GetPracticeSummariesAsync(7, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .Callback<int, DateTime, CancellationToken>((_, snapshot, _) => snapshotTimes.Add(snapshot))
            .ReturnsAsync([]);

        var first = await fixture.Service.GetWordsForPracticePageAsync(7,
            new GetPracticeWordsRequestDto { PageSize = 2 });
        var second = await fixture.Service.GetWordsForPracticePageAsync(7,
            new GetPracticeWordsRequestDto { PageSize = 5, Cursor = first.NextCursor });

        first.PageSize.Should().Be(5);
        first.Items.Should().HaveCount(5);
        first.HasMore.Should().BeTrue();
        first.NextCursor.Should().NotBeNullOrWhiteSpace();
        second.Items.Should().HaveCount(5);
        first.Items.Select(x => x.VocabularyId).Should().NotIntersectWith(
            second.Items.Select(x => x.VocabularyId));
        snapshotTimes.Should().HaveCount(2);
        snapshotTimes[1].Should().Be(snapshotTimes[0]);
    }

    [Theory]
    [InlineData(null, 10)]
    [InlineData(-1, 5)]
    [InlineData(2, 5)]
    [InlineData(10, 10)]
    [InlineData(50, 20)]
    public void Practice_page_size_is_normalized_to_contract_bounds(int? requested, int expected)
    {
        PronunciationPracticePagination.NormalizePageSize(requested).Should().Be(expected);
    }

    [Fact]
    public async Task Starter_pages_preserve_canonical_order_without_duplicates()
    {
        var fixture = CreateFixture();
        var starters = PronunciationStarterCatalog.Assets.Take(12).Select((asset, index) =>
        {
            var vocabulary = Vocabulary(true);
            vocabulary.Id = index + 100;
            vocabulary.Word = asset.Word;
            vocabulary.CEFRLevel = CEFRLevel.A1;
            return vocabulary;
        }).ToList();
        fixture.Progress.Setup(x => x.GetAllUserVocabularyProgressByUserAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        fixture.Vocab.Setup(x => x.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(starters);
        fixture.Vocab.Setup(x => x.GetAllVocabulariesAsync(null, null, null,
                It.IsAny<CEFRLevel?>(), 1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        fixture.Attempts.Setup(x => x.GetPracticeSummariesAsync(7, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var first = await fixture.Service.GetWordsForPracticePageAsync(7,
            new GetPracticeWordsRequestDto { PageSize = 5 });
        var second = await fixture.Service.GetWordsForPracticePageAsync(7,
            new GetPracticeWordsRequestDto { PageSize = 5, Cursor = first.NextCursor });

        first.Items.Concat(second.Items).Select(item => item.Word).Should().Equal(
            PronunciationStarterCatalog.CanonicalWords.Take(10));
        first.Items.Select(item => item.VocabularyId).Should().NotIntersectWith(
            second.Items.Select(item => item.VocabularyId));
    }

    [Fact]
    public async Task Practice_page_clamps_oversized_request_to_twenty()
    {
        var fixture = CreateFixture();
        var vocabularies = LearnedVocabularies(21);
        fixture.Progress.Setup(x => x.GetAllUserVocabularyProgressByUserAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vocabularies.Select(vocabulary => new UserVocabularyProgress
            {
                UserId = 7, VocabularyId = vocabulary.Id, MemoryState = "Learning",
                FirstLearnedAt = DateTime.UtcNow.AddDays(-10), Vocabulary = vocabulary
            }).ToList());
        fixture.Attempts.Setup(x => x.GetPracticeSummariesAsync(7, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var page = await fixture.Service.GetWordsForPracticePageAsync(7,
            new GetPracticeWordsRequestDto { PageSize = 50 });

        page.PageSize.Should().Be(20);
        page.Items.Should().HaveCount(20);
        page.HasMore.Should().BeTrue();
    }

    [Fact]
    public async Task Practice_page_returns_completed_today_state_when_every_eligible_word_was_scored_today()
    {
        var fixture = CreateFixture();
        var vocabularies = LearnedVocabularies(2);
        fixture.Progress.Setup(x => x.GetAllUserVocabularyProgressByUserAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vocabularies.Select(vocabulary => new UserVocabularyProgress
            {
                UserId = 7, VocabularyId = vocabulary.Id, MemoryState = "Learning", Vocabulary = vocabulary
            }).ToList());
        fixture.Attempts.Setup(x => x.GetPracticeSummariesAsync(7, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(vocabularies.Select(vocabulary => new PronunciationPracticeSummary(
                vocabulary.Id, 0, DateTime.UtcNow, 1, 90)).ToList());

        var page = await fixture.Service.GetWordsForPracticePageAsync(7, new GetPracticeWordsRequestDto());

        page.Items.Should().BeEmpty();
        page.EmptyState.Should().Be(PronunciationPracticePagination.AllPracticeCompletedToday);
        page.HasMore.Should().BeFalse();
    }

    [Fact]
    public async Task Recalled_word_is_absent_before_pagination_is_applied()
    {
        var fixture = CreateFixture();
        var vocabularies = LearnedVocabularies(6);
        vocabularies[^1].PublicationStatus = VocabularyPublicationStatus.Recalled;
        var recalledVocabularyId = vocabularies[^1].Id;
        fixture.Progress.Setup(x => x.GetAllUserVocabularyProgressByUserAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vocabularies.Select(vocabulary => new UserVocabularyProgress
            {
                UserId = 7, VocabularyId = vocabulary.Id, MemoryState = "Learning", Vocabulary = vocabulary
            }).ToList());
        fixture.Attempts.Setup(x => x.GetPracticeSummariesAsync(7, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var page = await fixture.Service.GetWordsForPracticePageAsync(7,
            new GetPracticeWordsRequestDto { PageSize = 5 });

        page.Items.Should().HaveCount(5);
        page.Items.Should().NotContain(item => item.VocabularyId == recalledVocabularyId);
        page.HasMore.Should().BeFalse();
    }

    [Fact]
    public async Task Malformed_practice_cursor_is_rejected()
    {
        var fixture = CreateFixture();

        var action = () => fixture.Service.GetWordsForPracticePageAsync(7,
            new GetPracticeWordsRequestDto { Cursor = "not-a-cursor" });

        await action.Should().ThrowAsync<BadRequestException>();
    }

    private static Fixture CreateFixture(bool consented = true, bool providerFailure = false,
        PronunciationAssessmentOutput? output = null, bool quotaAvailable = true,
        bool eligibleVocabulary = true, bool blockProvider = false,
        TaskCompletionSource? providerStarted = null, bool metricsFailure = false,
        bool assessmentEnabled = true, ISpeechProviderGuard? speechProviderGuard = null,
        bool providerRequiresEgressGuard = false)
    {
        var uow = new Mock<IUnitOfWork>();
        var activityLog = new Mock<IActivityLogRepository>();
        activityLog.Setup(x => x.CreateActivityLogAsync(It.IsAny<ActivityLog>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        uow.SetupGet(x => x.ActivityLog).Returns(activityLog.Object);
        var consentRepo = new Mock<IVoiceConsentRepository>();
        consentRepo.Setup(x => x.GetLatestAsync(7, "voice-v1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(consented ? new VoiceConsentRecord { UserId = 7, PolicyVersion = "voice-v1", Decision = VoiceConsentDecision.Granted } : null);
        consentRepo.Setup(x => x.AddAsync(It.IsAny<VoiceConsentRecord>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.SetupGet(x => x.VoiceConsent).Returns(consentRepo.Object);
        var progressRepo = new Mock<IUserVocabularyProgressRepository>();
        progressRepo.Setup(x => x.GetUserVocabularyProgressAsync(7, 9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserVocabularyProgress { UserId = 7, VocabularyId = 9, MemoryState = "Learning" });
        progressRepo.Setup(x => x.GetAllUserVocabularyProgressByUserAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new UserVocabularyProgress
            {
                UserId = 7, VocabularyId = 9, MemoryState = "Learning", RetentionScore = 70,
                Vocabulary = Vocabulary(eligibleVocabulary, "xin chào")
            }]);
        uow.SetupGet(x => x.UserVocabularyProgress).Returns(progressRepo.Object);
        var vocabRepo = new Mock<IVocabularyRepository>();
        vocabRepo.Setup(x => x.GetVocabularyByIdAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Vocabulary(eligibleVocabulary));
        uow.SetupGet(x => x.Vocabulary).Returns(vocabRepo.Object);
        PronunciationAttempt? stored = null;
        var attempts = new Mock<IPronunciationAttemptRepository>();
        attempts.Setup(x => x.GetByAudioAttemptIdAsync(7, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => stored);
        attempts.Setup(x => x.TryReserveQuotaAsync(It.IsAny<PronunciationAttempt>(), It.IsAny<DateTime>(),
                It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .Callback<PronunciationAttempt, DateTime, DateTime, DateTime, int, int, CancellationToken>(
                (a, _, _, _, _, _, _) => { if (quotaAvailable) stored = a; })
            .ReturnsAsync((PronunciationAttempt _, DateTime _, DateTime windowEndUtc, DateTime _, int _, int _, CancellationToken _) =>
                quotaAvailable
                    ? new PronunciationQuotaReservationResult(true, null, 0, windowEndUtc)
                    : new PronunciationQuotaReservationResult(false, "VOCABULARY_DAILY", 10, windowEndUtc));
        attempts.Setup(x => x.CompleteWithStreakAsync(It.IsAny<PronunciationAttempt>(), It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .Callback<PronunciationAttempt, bool, CancellationToken>((attempt, qualifies, _) =>
            {
                attempt.ConsecutivePerfectCount = qualifies ? 1 : 0;
                attempt.StreakDisposition = qualifies ? "INCREMENTED" : "RESET_NOT_MASTERED";
            })
            .ReturnsAsync((PronunciationAttempt attempt, bool _, CancellationToken _) =>
                new PronunciationStreakUpdateResult(attempt.ConsecutivePerfectCount,
                    attempt.StreakDisposition!, attempt.PolicyVersion));
        attempts.Setup(x => x.GetHistoryPageAsync(7, 9, PronunciationHistoryKind.All, 1, 20,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PronunciationHistoryPageData([
                HistoryAttempt(PronunciationAttemptStatus.Completed, "en-GB", "pronunciation-score-v2"),
                HistoryAttempt(PronunciationAttemptStatus.TechnicalFailure, "en-US", "pronunciation-score-v1")
            ], 2, 1, 1, 0));
        attempts.Setup(x => x.GetPracticeSummariesAsync(7, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new PronunciationPracticeSummary(9, 3, DateTime.UtcNow.AddDays(-1))]);
        uow.SetupGet(x => x.PronunciationAttempt).Returns(attempts.Object);
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var provider = new Mock<IPronunciationAssessmentProvider>();
        provider.SetupGet(x => x.Name).Returns("test"); provider.SetupGet(x => x.Version).Returns("1");
        provider.SetupGet(x => x.RequiresEgressGuard).Returns(providerRequiresEgressGuard);
        var call = provider.Setup(x => x.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()));
        if (blockProvider)
            call.Returns(async (ReadOnlyMemory<byte> _, string _, string _, string _, CancellationToken token) =>
            {
                providerStarted?.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
                return output ?? Output(90, 88, 100, 91);
            });
        else if (providerFailure) call.ThrowsAsync(new TimeoutException());
        else call.ReturnsAsync(output ?? Output(90, 88, 100, 91));
        var operationRegistry = new PronunciationOperationRegistry();
        var operationalMetrics = new Mock<IPronunciationOperationalMetrics>();
        if (metricsFailure)
        {
            operationalMetrics.Setup(x => x.RecordProviderCall(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<double>(),
                    It.IsAny<double>(), It.IsAny<string>()))
                .Throws(new InvalidOperationException("metric sink unavailable"));
            operationalMetrics.Setup(x => x.RecordAttemptOutcome(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                    It.IsAny<string>(), It.IsAny<string>()))
                .Throws(new InvalidOperationException("metric sink unavailable"));
        }
        var service = new PronunciationPracticeService(provider.Object, uow.Object,
            Options.Create(new PronunciationOptions { Enabled = assessmentEnabled }),
            operationRegistry, operationalMetrics.Object,
            NullLogger<PronunciationPracticeService>.Instance,
            speechProviderGuard ?? new NoOpSpeechProviderGuard());
        return new Fixture(service, provider, consentRepo, attempts, progressRepo, vocabRepo, activityLog,
            uow, operationalMetrics);
    }

    private static Vocabulary Vocabulary(bool eligible, string? meaning = null)
    {
        var asset = PronunciationStarterCatalog.Assets.Single(x => x.Word == "water");
        var vocabulary = VocabularyFromAsset(9, asset);
        vocabulary.Meaning = meaning ?? asset.Meaning;
        vocabulary.PronunciationAudioRightsCleared = eligible;
        return vocabulary;
    }

    private static Vocabulary VocabularyFromAsset(int id, PronunciationStarterAsset asset) => new()
    {
        Id = id,
        Word = asset.Word,
        Meaning = asset.Meaning,
        Pronunciation = asset.Ipa,
        PronunciationUrl = asset.MediaUrl,
        CEFRLevel = CEFRLevel.A1,
        PublicationStatus = VocabularyPublicationStatus.Published,
        PronunciationAudioRightsCleared = true,
        PronunciationAudioSourceUrl = asset.SourceUrl,
        PronunciationAudioLicense = asset.License,
        PronunciationAudioLicenseUrl = asset.LicenseUrl,
        PronunciationAudioAttribution = asset.Attribution,
        PronunciationAudioSourceSha1 = asset.SourceSha1
    };

    private static List<Vocabulary> LearnedVocabularies(int count)
    {
        string[] words =
        [
            "alpha", "bravo", "charlie", "delta", "echo", "foxtrot", "golf", "hotel", "india",
            "juliet", "kilo", "lima", "mike", "november", "oscar", "papa", "quebec", "romeo",
            "sierra", "tango", "uniform"
        ];
        return words.Take(count).Select((word, index) =>
        {
            var vocabulary = Vocabulary(true);
            vocabulary.Id = index + 1;
            vocabulary.Word = word;
            return vocabulary;
        }).ToList();
    }

    private static MemoryStream Wav()
    {
        return new MemoryStream(PronunciationPcmAudioTests.Wave());
    }
    private static PronunciationAssessmentOutput Output(double accuracy, double fluency,
        double completeness, double overall, params PhonemeAssessmentDetail[] phonemes) => new()
    {
        AccuracyScore = accuracy,
        FluencyScore = fluency,
        CompletenessScore = completeness,
        PronunciationScore = overall,
        Confidence = .9,
        Phonemes = phonemes
    };
    private static PronunciationAttempt HistoryAttempt(PronunciationAttemptStatus status, string accent,
        string policyVersion) => new()
    {
        AudioAttemptId = Guid.NewGuid(), UserId = 7, VocabularyId = 9,
        Fingerprint = Guid.NewGuid().ToString("N"), Status = status, TargetAccent = accent,
        ReferenceTextSnapshot = "hello", PolicyVersion = policyVersion,
        QuotaPolicyVersion = "pronunciation-quota-v1", Provider = "fake", ProviderVersion = "1",
        AccuracyScore = status == PronunciationAttemptStatus.Completed ? 90 : null,
        FluencyScore = status == PronunciationAttemptStatus.Completed ? 88 : null,
        CompletenessScore = status == PronunciationAttemptStatus.Completed ? 100 : null,
        PronunciationScore = status == PronunciationAttemptStatus.Completed ? 91 : null,
        Result = status == PronunciationAttemptStatus.Completed ? PronunciationResult.Perfect : null,
        Classification = status == PronunciationAttemptStatus.Completed ? "MASTERED" : null,
        FailureCode = status == PronunciationAttemptStatus.TechnicalFailure ? "PROVIDER_TECHNICAL_FAILURE" : null
    };
    private static PronunciationTrendSourceRow TrendRow(int id, DateTime at, string policyVersion,
        double score, PronunciationResult result) =>
        new(id, at, "en-US", policyVersion, "fake", "1", score, result);
    private sealed record Fixture(PronunciationPracticeService Service, Mock<IPronunciationAssessmentProvider> Provider,
        Mock<IVoiceConsentRepository> Consent, Mock<IPronunciationAttemptRepository> Attempts,
        Mock<IUserVocabularyProgressRepository> Progress, Mock<IVocabularyRepository> Vocab,
        Mock<IActivityLogRepository> ActivityLog,
        Mock<IUnitOfWork> UnitOfWork,
        Mock<IPronunciationOperationalMetrics> OperationalMetrics);
}
