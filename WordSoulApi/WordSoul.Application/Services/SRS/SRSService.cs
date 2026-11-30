using Microsoft.Extensions.Logging;
using WordSoul.Application.Common;
using WordSoul.Application.DTOs.SRS;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services.SRS
{
    public class SRSService : ISRSService
    {
        private const int MinimumPolicyHealthSamples = 20;
        private static readonly TimeSpan PolicyHealthLookbackWindow = TimeSpan.FromDays(7);

        private readonly IUnitOfWork _uow;
        private readonly SRSAlgorithm _algorithm;
        private readonly ILogger<SRSService> _logger;
        private readonly ITimeProvider _timeProvider;
        private readonly ISrsAlgorithmSettingsProvider _settingsProvider;
        private readonly SrsPolicyRecoveryPolicy _recoveryPolicy;
        private readonly IUserAchievementService? _achievementService;
        private readonly FsrsAlgorithm _fsrsAlgorithm;
        private readonly SrsSpeakingChannelGuardPolicy _channelGuardPolicy;

        public SRSService(
            IUnitOfWork uow,
            SRSAlgorithm algorithm,
            ILogger<SRSService> logger,
            ITimeProvider timeProvider,
            ISrsAlgorithmSettingsProvider settingsProvider,
            SrsPolicyRecoveryPolicy? recoveryPolicy = null,
            IUserAchievementService? achievementService = null,
            FsrsAlgorithm? fsrsAlgorithm = null,
            SrsSpeakingChannelGuardPolicy? channelGuardPolicy = null)
        {
            _uow = uow;
            _algorithm = algorithm;
            _logger = logger;
            _timeProvider = timeProvider;
            _settingsProvider = settingsProvider;
            _recoveryPolicy = recoveryPolicy ?? new SrsPolicyRecoveryPolicy();
            _achievementService = achievementService;
            _fsrsAlgorithm = fsrsAlgorithm ?? new FsrsAlgorithm();
            _channelGuardPolicy = channelGuardPolicy ?? new SrsSpeakingChannelGuardPolicy();
        }

        public Task<SRSUpdateResult> UpdateAfterReviewAsync(
            int userId,
            int vocabularyId,
            int grade,
            CancellationToken ct = default) =>
            UpdateAfterReviewAsync(userId, vocabularyId, grade, recallQuestionType: null, ct);

        public async Task<SRSUpdateResult> UpdateAfterReviewAsync(
            int userId,
            int vocabularyId,
            int grade,
            QuestionType? recallQuestionType,
            CancellationToken ct = default)
        {
            var progress = await _uow.UserVocabularyProgress
                .GetUserVocabularyProgressAsync(userId, vocabularyId, ct);

            if (progress == null)
            {
                throw new KeyNotFoundException(
                    $"Progress not found for User {userId}, Vocab {vocabularyId}");
            }

            var now = _timeProvider.UtcNow;
            var settings = await ResolveEffectiveSettingsAsync(ct);
            var oldEF = progress.EasinessFactor;
            var oldInterval = progress.Interval;
            var oldRep = progress.Repetition;
            var oldNextReview = progress.NextReviewTime;

            var lastReviewAnchorUtc = SRSAlgorithm.ResolveEffectiveLastReviewUtc(
                oldNextReview,
                oldInterval,
                progress.FirstLearnedAt,
                progress.LastUpdated,
                latestHistoryReviewTimeUtc: null,
                now,
                progress.LastReviewedAt);

            var srsResult = _algorithm.CalculateNext(
                grade,
                progress.EasinessFactor,
                progress.Interval,
                progress.Repetition,
                now,
                settings);

            var speakingGuard = _channelGuardPolicy.Evaluate(
                progress,
                grade,
                recallQuestionType,
                now,
                settings);

            FsrsShadowResult? fsrsShadow = null;
            if (settings.FsrsShadowEnabled)
            {
                fsrsShadow = _fsrsAlgorithm.CalculateShadow(
                    grade,
                    progress.Difficulty,
                    progress.Stability,
                    lastReviewAnchorUtc,
                    now,
                    settings.DesiredRetention);

                progress.Difficulty = fsrsShadow.DifficultyAfter;
                progress.Stability = fsrsShadow.StabilityAfter;
                progress.Retrievability = fsrsShadow.PredictedRetrievability;
            }

            var effectiveEf = speakingGuard.Applied
                ? speakingGuard.EffectiveEaseFactor
                : srsResult.NewEaseFactor;
            var effectiveInterval = speakingGuard.Applied
                ? speakingGuard.EffectiveIntervalDays
                : srsResult.NewInterval;
            var effectiveRepetition = speakingGuard.Applied
                ? speakingGuard.EffectiveRepetition
                : srsResult.NewRepetition;
            var effectiveNextReview = speakingGuard.Applied
                ? speakingGuard.NextReviewUtc
                : srsResult.NextReviewDate;
            var effectiveMemoryState = speakingGuard.Applied
                ? speakingGuard.EffectiveMemoryState
                : srsResult.MemoryState;

            progress.EasinessFactor = effectiveEf;
            progress.Interval = effectiveInterval;
            progress.Repetition = effectiveRepetition;
            progress.NextReviewTime = effectiveNextReview;
            progress.LastGrade = grade;
            progress.LastUpdated = now;
            progress.LastReviewedAt = now;

            var retentionScore = CalculateRetentionScore(progress, settings);
            progress.RetentionScore = retentionScore;

            var isNewlyMastered = false;
            if (effectiveMemoryState == "Mastered" && progress.MasteredAt == null)
            {
                progress.MasteredAt = now;
                isNewlyMastered = true;
                _logger.LogInformation(
                    "User {UserId} mastered vocabulary {VocabId}",
                    userId, vocabularyId);
            }

            if (speakingGuard.Applied)
            {
                _logger.LogInformation(
                    "Speaking channel guard ({PolicyVersion}) preserved Mastered state for User {UserId}, Vocab {VocabId}, NextReview={NextReview}",
                    SrsSpeakingChannelGuardPolicy.PolicyVersion,
                    userId,
                    vocabularyId,
                    effectiveNextReview);
            }

            progress.MemoryState = effectiveMemoryState;

            if (progress.FirstLearnedAt == null)
            {
                progress.FirstLearnedAt = now;
            }

            await _uow.UserVocabularyProgress.UpdateSrsParametersAsync(progress, ct);

            if (isNewlyMastered && _achievementService is not null)
            {
                await _achievementService.UpdateAchievementProgressAsync(
                    userId,
                    ConditionType.MasterWords,
                    1,
                    ct);
            }

            return new SRSUpdateResult
            {
                Success = true,
                PolicyVersion = settings.PolicyVersion,
                NewEaseFactor = effectiveEf,
                NewInterval = effectiveInterval,
                NextReviewDate = effectiveNextReview,
                MemoryState = effectiveMemoryState,
                RetentionScore = retentionScore,
                Message = GetEncouragingMessage(grade, effectiveMemoryState),
                OldEaseFactor = oldEF,
                OldInterval = oldInterval,
                OldRepetition = oldRep,
                OldNextReviewDate = oldNextReview,
                LastReviewedAt = progress.LastReviewedAt,
                FsrsShadow = fsrsShadow,
            };
        }

        public async Task<List<VocabularyDueDto>> GetDueVocabulariesAsync(
            int userId,
            int limit = 20,
            CancellationToken ct = default)
        {
            var now = _timeProvider.UtcNow;
            var settings = await ResolveEffectiveSettingsAsync(ct);

            var dueProgresses = await _uow.UserVocabularyProgress
                .GetDueVocabulariesAsync(userId, now, ct);

            if (dueProgresses.Count == 0)
                return [];

            var latestReviewByVocab = _uow.VocabularyReviewHistory is not null
                ? await _uow.VocabularyReviewHistory.GetLatestReviewTimesByUserAsync(
                    userId,
                    dueProgresses.Select(p => p.VocabularyId),
                    ct)
                : [];

            var ranked = dueProgresses
                .Select(p =>
                {
                    DateTime? latestReview = latestReviewByVocab.TryGetValue(p.VocabularyId, out var reviewTime)
                        ? reviewTime
                        : null;
                    var lastReviewedUtc = SRSAlgorithm.ResolveEffectiveLastReviewUtc(
                        p.NextReviewTime,
                        p.Interval,
                        p.FirstLearnedAt,
                        p.LastUpdated,
                        latestReview,
                        now,
                        p.LastReviewedAt);
                    var retrievability = _algorithm.CalculateEstimatedRetrievability(
                        p.Interval,
                        lastReviewedUtc,
                        now);
                    var retentionScore = CalculateRetentionScore(p, settings);

                    return new
                    {
                        Progress = p,
                        EstimatedRetrievability = retrievability,
                        RetentionScore = retentionScore
                    };
                })
                .OrderBy(item => item.EstimatedRetrievability)
                .ThenBy(item => item.Progress.NextReviewTime)
                .ThenBy(item => item.RetentionScore)
                .Take(limit)
                .Select(item => new VocabularyDueDto
                {
                    VocabularyId = item.Progress.VocabularyId,
                    Word = item.Progress.Vocabulary?.Word,
                    Meaning = item.Progress.Vocabulary?.Meaning,
                    MemoryState = item.Progress.MemoryState,
                    NextReviewDate = item.Progress.NextReviewTime,
                    Repetition = item.Progress.Repetition,
                    RetentionScore = item.RetentionScore,
                    EstimatedRetrievability = item.EstimatedRetrievability,
                    DaysOverdue = (int)(now - item.Progress.NextReviewTime).TotalDays
                })
                .ToList();

            return ranked;
        }

        public async Task<decimal> GetOverallRetentionScoreAsync(
            int userId,
            CancellationToken ct = default)
        {
            var allProgresses = await _uow.UserVocabularyProgress
                .GetAllUserVocabularyProgressByUserAsync(userId, ct);

            if (!allProgresses.Any())
                return 0;

            var settings = await ResolveEffectiveSettingsAsync(ct);
            var scores = allProgresses
                .Select(p => CalculateRetentionScore(p, settings))
                .ToList();

            return scores.Average();
        }

        private async Task<SrsAlgorithmSettings> ResolveEffectiveSettingsAsync(
            CancellationToken ct)
        {
            var configured = await _settingsProvider.GetSettingsAsync(ct);

            if (configured.PolicyVersion == SrsAlgorithmSettings.Default.PolicyVersion
                || _uow.VocabularyReviewHistory is null)
            {
                return configured;
            }

            var sinceUtc = _timeProvider.UtcNow.Subtract(PolicyHealthLookbackWindow);
            var (totalCount, relapseCount) = await _uow.VocabularyReviewHistory
                .GetRecentPolicyHealthMetricsAsync(configured.PolicyVersion, sinceUtc, ct);

            if (totalCount < MinimumPolicyHealthSamples)
                return configured;

            var relapseRatePercent = Math.Round((decimal)relapseCount / totalCount * 100m, 2);
            var decision = _recoveryPolicy.Evaluate(relapseRatePercent, errorRatePercent: 0m);
            if (decision.EffectiveSettings is null)
                return configured;

            _logger.LogWarning(
                "SRS policy rollback triggered ({AlertCode} / {ReasonCode}) for policy version {PolicyVersion}: relapseRate={RelapseRate}% ({RelapseCount}/{TotalCount}). Falling back to safe defaults.",
                decision.AlertCode,
                decision.ReasonCode,
                configured.PolicyVersion,
                relapseRatePercent,
                relapseCount,
                totalCount);

            return decision.EffectiveSettings;
        }

        private decimal CalculateRetentionScore(
            UserVocabularyProgress p,
            SrsAlgorithmSettings settings)
        {
            return _algorithm.CalculateRetentionScore(
                p.InitialRecallCorrectCount,
                p.InitialRecallCount - p.InitialRecallCorrectCount,
                p.Repetition,
                settings);
        }

        private static string GetEncouragingMessage(int grade, string memoryState)
        {
            return grade switch
            {
                5 => "Perfect! You've mastered this word! 🌟",
                4 => "Excellent recall! Keep it up! 💪",
                3 => "Good job! You remembered it! 👍",
                2 => "Not bad! A bit more practice and you'll get it! 📚",
                1 => "You're making progress! Keep reviewing! 🎯",
                0 => "Don't worry! This happens. Let's review this again soon! 💙",
                _ => "Keep learning!"
            };
        }
    }
}
