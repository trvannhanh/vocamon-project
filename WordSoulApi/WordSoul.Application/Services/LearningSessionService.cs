using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using System;
using System.Globalization;
using System.Text.Json;
using System.Data;
using WordSoul.Application.Common;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.AnswerRecord;
using WordSoul.Application.DTOs.LearningSession;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.DTOs.QuizQuestion;
using WordSoul.Application.DTOs.SRS;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Learning.InitialRecall;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Application.Learning.ReviewOutcome;
using WordSoul.Application.Models;
using WordSoul.Application.Policies;
using WordSoul.Application.Services.SRS;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services
{
    /// <summary>
    /// Service quản lý LearningSession: tạo session, lấy câu hỏi, submit answer, complete session.
    /// Sử dụng IUnitOfWork để gọi repository và commit transaction.
    /// </summary>
    public class LearningSessionService : ILearningSessionService
    {
        private static readonly EventId FlowTransitionEvent =
            new(4100, "QuestionFlowTransition");
        private static readonly EventId InitialRecallEvent =
            new(4101, "InitialRecallCaptured");
        private static readonly EventId SubmissionReplayEvent =
            new(4102, "AnswerSubmissionReplayed");

        private readonly IUnitOfWork _uow;
        private readonly ILogger<LearningSessionService> _logger;
        private readonly IUserOwnedPetService _userOwnedPetService;
        private readonly IUserVocabularyProgressService _userVocabularyProgressService;
        private readonly IActivityLogService _activityLogService;
        private readonly ISetRewardPetService _setRewardPetService;
        private readonly ISRSService _srsService;
        private readonly IDailyQuestService _dailyQuestService;
        private readonly ITimeProvider _timeProvider;
        private readonly IPetBuffService _petBuffService;
        private readonly IPetEffectCatalogService _petEffectCatalogService;
        private readonly IGymLeaderService _gymLeaderService;
        private readonly ISystemConfigurationService _sysConfig;
        private readonly IQuestionFlowResolver _questionFlowResolver;
        private readonly IInitialRecallRecorder _initialRecallRecorder;
        private readonly IReviewOutcomeProcessor _reviewOutcomeProcessor;
        private readonly IPronunciationAssessmentProvider? _pronunciationProvider;
        private readonly ISpeechProviderGuard? _speechProviderGuard;
        private readonly PronunciationOptions? _pronunciationOptions;
        private readonly ReviewQueueHandoffPolicy _reviewQueueHandoffPolicy;
        private readonly ReviewModalitySelector _reviewModalitySelector;

        /// <summary>
        /// Khởi tạo LearningSessionService.
        /// </summary>
        public LearningSessionService(
            IUnitOfWork uow,
            ILogger<LearningSessionService> logger,
            IUserOwnedPetService userOwnedPetService,
            IUserVocabularyProgressService userVocabularyProgressService,
            IActivityLogService activityLogService,
            ISetRewardPetService setRewardPetService,
            ISRSService srsService,
            IDailyQuestService dailyQuestService,
            IPetBuffService petBuffService,
            IPetEffectCatalogService petEffectCatalogService,
            ITimeProvider timeProvider,
            IGymLeaderService gymLeaderService,
            ISystemConfigurationService sysConfig,
            IQuestionFlowResolver questionFlowResolver,
            IInitialRecallRecorder initialRecallRecorder,
            IReviewOutcomeProcessor reviewOutcomeProcessor,
            IPronunciationAssessmentProvider? pronunciationProvider = null,
            ISpeechProviderGuard? speechProviderGuard = null,
            IOptions<PronunciationOptions>? pronunciationOptions = null,
            ReviewQueueHandoffPolicy? reviewQueueHandoffPolicy = null,
            ReviewModalitySelector? reviewModalitySelector = null)
        {
            _uow = uow;
            _logger = logger;
            _userOwnedPetService = userOwnedPetService;
            _userVocabularyProgressService = userVocabularyProgressService;
            _activityLogService = activityLogService;
            _setRewardPetService = setRewardPetService;
            _srsService = srsService;
            _dailyQuestService = dailyQuestService;
            _timeProvider = timeProvider;
            _petBuffService = petBuffService;
            _petEffectCatalogService = petEffectCatalogService;
            _gymLeaderService = gymLeaderService;
            _sysConfig = sysConfig;
            _questionFlowResolver = questionFlowResolver;
            _initialRecallRecorder = initialRecallRecorder;
            _reviewOutcomeProcessor = reviewOutcomeProcessor;
            _pronunciationProvider = pronunciationProvider;
            _speechProviderGuard = speechProviderGuard;
            _pronunciationOptions = pronunciationOptions?.Value;
            _reviewQueueHandoffPolicy = reviewQueueHandoffPolicy ?? new ReviewQueueHandoffPolicy();
            _reviewModalitySelector = reviewModalitySelector ?? new ReviewModalitySelector();
        }

        // ------------------------------------CREATE-----------------------------------------

        /// <summary>
        /// Tạo một phiên học mới cho user dựa trên VocabularySet đã chọn.
        /// Nếu user đã có session chưa hoàn thành sẽ trả về session hiện tại.
        /// </summary>
        public Task<LearningSessionDto> CreateLearningSessionAsync(
            int userId,
            int setId,
            CancellationToken ct = default) =>
            CreateLearningSessionAsync(userId, setId, request: null, ct);

        /// <summary>
        /// Tạo một phiên học mới với danh sách VocabularyIds tùy chọn từ màn hình xem trước.
        /// Nếu request là null hoặc không truyền VocabularyIds, giữ hành vi tự động chọn N từ chưa học đầu tiên.
        /// </summary>
        public async Task<LearningSessionDto> CreateLearningSessionAsync(
            int userId,
            int setId,
            CreateLearningSessionRequestDto? request,
            CancellationToken ct = default)
        {
            ValidateLearningIdentifiers(userId, setId);

            var wordCount = await GetConfiguredWordsPerSessionAsync(ct);

            var existingSession = await _uow.LearningSession
                .GetExistingLearningSessionUnCompletedForUserAsync(userId, setId, ct);

            if (existingSession != null)
            {
                _logger.LogInformation("User {UserId} already has an existing uncompleted learning session for set {SetId}", userId, setId);
                return await BuildExistingSessionDtoAsync(existingSession, ct);
            }

            var exists = await ValidateLearningSetEligibilityAsync(userId, setId, ct);

            var vocabularies = await ResolveSessionVocabulariesAsync(userId, setId, wordCount, request, ct);

            var rewardSelection = await _setRewardPetService.SelectRewardPetAsync(setId, exists.TotalCompletedSession, ct);
            if (rewardSelection == null)
            {
                _logger.LogInformation("No pets in set {SetId}", setId);
                throw new InvalidOperationException("No pets available in this set");
            }

            var baseCatchRate = GetPetCatchRate(rewardSelection.Pet.Rarity);
            var pityCatchBonus = await _userOwnedPetService.GetPityCatchBonusAsync(
                userId, rewardSelection.Pet.Id, ct);
            var petCatchRate = Math.Min(1.0, baseCatchRate + pityCatchBonus);

            return await CreateSessionAsync(
                userId, setId, SessionType.Learning, vocabularies,
                rewardSelection.Pet.Id, petCatchRate, rewardSelection, ct,
                pityCatchBonus: pityCatchBonus);
        }

        /// <summary>
        /// Xem trước danh sách từ vựng sẽ được tạo thành phiên học mới (hoặc phiên đang học dở).
        /// Không lưu bản ghi LearningSession hay roll phần thưởng Pet.
        /// </summary>
        public async Task<LearningSessionPreviewDto> GetLearningSessionPreviewAsync(
            int userId,
            int setId,
            CancellationToken ct = default)
        {
            ValidateLearningIdentifiers(userId, setId);

            var wordCount = await GetConfiguredWordsPerSessionAsync(ct);

            var existingSession = await _uow.LearningSession
                .GetExistingLearningSessionUnCompletedForUserAsync(userId, setId, ct);

            if (existingSession != null)
            {
                var activeItems = existingSession.SessionVocabularies
                    .OrderBy(sv => sv.Order)
                    .Select(GetPinnedVocabulary)
                    .Where(v => v is not null)
                    .Select(v => MapToPreviewVocabularyItemDto(v!))
                    .ToList();

                return new LearningSessionPreviewDto
                {
                    VocabularySetId = setId,
                    HasActiveSession = true,
                    CanSwap = false,
                    Vocabularies = activeItems
                };
            }

            await ValidateLearningSetEligibilityAsync(userId, setId, ct);

            // Fetch one extra item to determine whether swap candidates remain in a single query.
            var fetched = (await _uow.SetVocabulary
                .GetUnlearnedVocabulariesExcludingAsync(userId, setId, [], wordCount + 1, ct))
                .ToList();

            if (!fetched.Any())
            {
                _logger.LogInformation("No unlearned vocabularies for user {UserId} in set {SetId}", userId, setId);
                throw new InvalidOperationException("No unlearned vocabularies available in this set");
            }

            return new LearningSessionPreviewDto
            {
                VocabularySetId = setId,
                HasActiveSession = false,
                CanSwap = fetched.Count > wordCount,
                Vocabularies = fetched
                    .Take(wordCount)
                    .Select(MapToPreviewVocabularyItemDto)
                    .ToList()
            };
        }

        /// <summary>
        /// Đổi 1 từ trong danh sách xem trước lấy 1 từ khác chưa học thuộc bộ từ vựng.
        /// </summary>
        public async Task<SwapPreviewVocabularyResponseDto> SwapPreviewVocabularyAsync(
            int userId,
            int setId,
            SwapPreviewVocabularyRequestDto request,
            CancellationToken ct = default)
        {
            ValidateLearningIdentifiers(userId, setId);
            if (request == null) throw new ArgumentNullException(nameof(request));

            var existingSession = await _uow.LearningSession
                .GetExistingLearningSessionUnCompletedForUserAsync(userId, setId, ct);
            if (existingSession != null)
            {
                throw new InvalidOperationException("Cannot swap preview words while an uncompleted learning session exists.");
            }

            await ValidateLearningSetEligibilityAsync(userId, setId, ct);

            var excludeIds = (request.ExcludeVocabularyIds ?? [])
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            // Fetch 2 items: first is the replacement, second tells us if another swap remains.
            var candidates = (await _uow.SetVocabulary
                .GetUnlearnedVocabulariesExcludingAsync(userId, setId, excludeIds, take: 2, ct))
                .ToList();

            if (!candidates.Any())
            {
                throw new InvalidOperationException("No more unlearned vocabularies available to swap in this set");
            }

            return new SwapPreviewVocabularyResponseDto
            {
                ReplacementVocabulary = MapToPreviewVocabularyItemDto(candidates[0]),
                CanSwap = candidates.Count > 1
            };
        }

        /// <summary>
        /// Tạo một phiên học ôn tập mới cho user.
        /// </summary>
        public async Task<LearningSessionDto> CreateReviewingSessionAsync(
            int userId,
            CancellationToken ct = default)
        {
            // Validation
            if (userId <= 0) throw new ArgumentException("UserId must be greater than zero.", nameof(userId));

            var wordCount = await GetConfiguredWordsPerSessionAsync(ct);

            // Kiểm tra session ôn tập chưa hoàn thành hiện có
            var existingSession = await _uow.LearningSession
                .GetExistingReviewSessionUnCompletedForUserAsync(userId, ct);

            // Nếu có session chưa hoàn thành, trả về session đó
            if (existingSession != null)
            {
                _logger.LogInformation("User {UserId} already has an existing uncompleted review session", userId);
                return await BuildExistingSessionDtoAsync(existingSession, ct);
            }

            // có thêm biến đầu vào setID để lấy từ vựng từ bộ cụ thể...

            var candidateLimit = Math.Min(
                ReviewQueueHandoffPolicy.MaximumItems,
                Math.Max(wordCount, wordCount * 2));
            var dueDtos = await _srsService.GetDueVocabulariesAsync(userId, candidateLimit, ct);

            if (!dueDtos.Any())
            {
                _logger.LogInformation("No due vocabularies for user {UserId}", userId);
                throw new InvalidOperationException("No vocabularies due for review");
            }

            var handoffToken = Guid.NewGuid();
            var handoffCreatedAt = _timeProvider.UtcNow;
            var handoffSnapshot = _reviewQueueHandoffPolicy.Create(
                handoffToken,
                userId,
                handoffCreatedAt,
                dueDtos,
                recalledVocabularyIds: new HashSet<int>());
            var replayedSnapshot = _reviewQueueHandoffPolicy.Replay(
                handoffSnapshot,
                handoffToken,
                userId,
                handoffCreatedAt);

            var selectedDueDtos = replayedSnapshot.Items
                .Take(wordCount)
                .ToList();
            if (selectedDueDtos.Count == 0)
            {
                _logger.LogInformation("No due vocabularies for user {UserId}", userId);
                throw new InvalidOperationException("No vocabularies due for review");
            }

            // Lấy Vocabulary entities từ DB và bảo toàn thứ tự ưu tiên từ handoff snapshot
            var vocabIds = selectedDueDtos.Select(d => d.VocabularyId).ToList();

            var vocabulariesById = (await _uow.Vocabulary
                .GetVocabulariesByIdsAsync(vocabIds, ct))
                .ToDictionary(v => v.Id);
            var vocabularies = vocabIds
                .Where(vocabulariesById.ContainsKey)
                .Select(id => vocabulariesById[id])
                .ToList();

            var user = _uow.User is null
                ? null
                : await _uow.User.GetUserByIdAsync(userId, ct);
            var utcNow = _timeProvider.UtcNow;
            var listeningAvailable = !IsListeningCooldownActive(user, utcNow);
            var speakingAvailable = _pronunciationProvider is not null
                && !IsSpeakingCooldownActive(user, utcNow)
                && !IsSpeakingDisabledByServer();

            var progressByVocabId = _uow.UserVocabularyProgress is null
                ? new Dictionary<int, UserVocabularyProgress>()
                : (await _uow.UserVocabularyProgress.GetAllUserVocabularyProgressByUserAsync(userId, ct))
                    .GroupBy(p => p.VocabularyId)
                    .ToDictionary(g => g.Key, g => g.First());

            var configuredSecondInterval = _sysConfig is null
                ? SrsAlgorithmSettings.Default.SecondIntervalDays
                : await _sysConfig.GetValueAsync(
                    SrsAlgorithmSettings.SecondIntervalKey,
                    SrsAlgorithmSettings.Default.SecondIntervalDays,
                    ct);
            var secondIntervalDays = configuredSecondInterval > 0
                ? configuredSecondInterval
                : SrsAlgorithmSettings.Default.SecondIntervalDays;

            var configuredMasteredInterval = _sysConfig is null
                ? SrsAlgorithmSettings.Default.MasteredIntervalDays
                : await _sysConfig.GetValueAsync(
                    SrsAlgorithmSettings.MasteredIntervalKey,
                    SrsAlgorithmSettings.Default.MasteredIntervalDays,
                    ct);
            var masteredIntervalDays = Math.Max(
                secondIntervalDays,
                configuredMasteredInterval > 0
                    ? configuredMasteredInterval
                    : SrsAlgorithmSettings.Default.MasteredIntervalDays);

            var initialReviewModalities = vocabularies.ToDictionary(
                v => v.Id,
                v => _reviewModalitySelector.SelectInitialRecallModality(
                    progressByVocabId.GetValueOrDefault(v.Id),
                    v,
                    speakingAvailable,
                    listeningAvailable,
                    secondIntervalDays,
                    masteredIntervalDays));

            return await CreateSessionAsync(
                userId, null, SessionType.Review, vocabularies, null, null, null, ct, initialReviewModalities);
        }

        private static void ValidateLearningIdentifiers(int userId, int setId)
        {
            if (userId <= 0) throw new ArgumentException("UserId must be greater than zero.", nameof(userId));
            if (setId <= 0) throw new ArgumentException("VocabularySetId must be greater than zero.", nameof(setId));
        }

        private async Task<int> GetConfiguredWordsPerSessionAsync(CancellationToken ct)
        {
            var wordCount = await _sysConfig.GetValueAsync("WordsPerSession", 5, ct);
            return wordCount <= 0 ? 5 : wordCount;
        }

        private async Task<UserVocabularySet> ValidateLearningSetEligibilityAsync(
            int userId,
            int setId,
            CancellationToken ct)
        {
            var exists = await _uow.UserVocabularySet.GetUserVocabularySetAsync(userId, setId, ct);
            if (exists == null)
            {
                _logger.LogWarning("User {UserId} doesn't own VocabularySet {SetId}", userId, setId);
                throw new InvalidOperationException("VocabularySet doesn't exist for this user");
            }

            var vocabularySet = await _uow.VocabularySet.GetVocabularySetByIdAsync(setId, ct);
            if (vocabularySet is null || !vocabularySet.IsActive)
            {
                _logger.LogWarning(
                    "User {UserId} attempted to start a new session for recalled VocabularySet {SetId}",
                    userId, setId);
                throw new InvalidOperationException("VocabularySet has been recalled; new learning sessions are unavailable");
            }

            return exists;
        }

        private async Task<List<Vocabulary>> ResolveSessionVocabulariesAsync(
            int userId,
            int setId,
            int wordCount,
            CreateLearningSessionRequestDto? request,
            CancellationToken ct)
        {
            if (request?.VocabularyIds is { } requestedIds)
            {
                if (requestedIds.Count == 0)
                    throw new ArgumentException("VocabularyIds must contain at least one vocabulary ID when specified.", nameof(request));

                if (requestedIds.Any(id => id <= 0))
                    throw new ArgumentException("VocabularyIds must contain positive integers.", nameof(request));

                if (requestedIds.Distinct().Count() != requestedIds.Count)
                    throw new ArgumentException("VocabularyIds must not contain duplicate values.", nameof(request));

                if (requestedIds.Count > wordCount)
                    throw new ArgumentException($"Cannot include more than {wordCount} vocabularies in a learning session.", nameof(request));

                var resolved = await _uow.SetVocabulary
                    .GetUnlearnedVocabulariesByIdsFromSetAsync(userId, setId, requestedIds, ct);

                var byId = resolved.ToDictionary(v => v.Id);
                if (byId.Count != requestedIds.Count)
                {
                    throw new ArgumentException("One or more selected vocabularies are invalid, already learned, or do not belong to this vocabulary set.", nameof(request));
                }

                return requestedIds.Select(id => byId[id]).ToList();
            }

            var defaultVocabularies = (await _uow.SetVocabulary
                .GetUnlearnedVocabulariesFromSetAsync(userId, setId, wordCount, ct))
                .ToList();

            if (!defaultVocabularies.Any())
            {
                _logger.LogInformation("No unlearned vocabularies for user {UserId} in set {SetId}", userId, setId);
                throw new InvalidOperationException("No unlearned vocabularies available in this set");
            }

            return defaultVocabularies;
        }

        private sealed record SessionProgressSnapshot(
            int CompletedVocabularies,
            int TotalVocabularies,
            int CompletedStageSteps,
            int TotalStageSteps,
            double ProgressPercent);

        private SessionProgressSnapshot ComputeSessionProgress(
            LearningSession session,
            IReadOnlyCollection<SessionVocabulary> sessionVocabs)
        {
            var flowPolicy = _questionFlowResolver.Resolve(
                session.Type,
                session.FlowVersion);
            var totalStages = Math.Max(1, flowPolicy.TotalStages);
            var totalVocabularies = sessionVocabs.Count;
            var totalStageSteps = totalVocabularies * totalStages;
            var completedVocabularies = session.IsCompleted
                ? totalVocabularies
                : sessionVocabs.Count(sv => sv.IsCompleted);
            var completedStageSteps = session.IsCompleted
                ? totalStageSteps
                : sessionVocabs.Sum(sv =>
                    sv.IsCompleted
                        ? totalStages
                        : Math.Clamp(sv.CurrentStageIndex, 0, totalStages));

            var progressPercent = session.IsCompleted
                ? 100.0
                : totalStageSteps > 0
                    ? Math.Round(completedStageSteps * 100.0 / totalStageSteps, 1)
                    : 0.0;

            return new SessionProgressSnapshot(
                completedVocabularies,
                totalVocabularies,
                completedStageSteps,
                totalStageSteps,
                progressPercent);
        }

        private async Task<VocabularySet?> ResolveSessionVocabularySetAsync(
            LearningSession session,
            CancellationToken ct)
        {
            if (session.VocabularySet != null)
                return session.VocabularySet;

            if (!session.VocabularySetId.HasValue || _uow.VocabularySet == null)
                return null;

            return await _uow.VocabularySet.GetVocabularySetByIdAsync(session.VocabularySetId.Value, ct);
        }

        private LearningSessionDto BuildSessionDto(
            LearningSession session,
            IReadOnlyCollection<SessionVocabulary> sessionVocabs,
            int currentCorrectAnswered,
            VocabularySet? vocabularySet = null)
        {
            var resolvedSet = vocabularySet ?? session.VocabularySet;
            var progress = ComputeSessionProgress(session, sessionVocabs);
            return new LearningSessionDto
            {
                Id = session.Id,
                VocabularySetId = session.VocabularySetId,
                VocabularySetTitle = resolvedSet?.Title,
                VocabularySetTheme = resolvedSet?.Theme.ToString(),
                BackgroundImageUrl = string.IsNullOrWhiteSpace(resolvedSet?.ImageUrl) ? null : resolvedSet.ImageUrl,
                IsCompleted = session.IsCompleted,
                VocabularyIds = sessionVocabs
                    .OrderBy(sv => sv.Order)
                    .Select(v => v.VocabularyId)
                    .ToList(),
                PetId = session.PetId,
                BuffPetId = session.BuffPetId,
                CatchRate = session.CatchRate,
                CurrentCorrectAnswered = currentCorrectAnswered,
                CompletedVocabularies = progress.CompletedVocabularies,
                TotalVocabularies = progress.TotalVocabularies,
                CompletedStageSteps = progress.CompletedStageSteps,
                TotalStageSteps = progress.TotalStageSteps,
                ProgressPercent = progress.ProgressPercent,
                BuffName = session.BuffName,
                BuffDescription = session.BuffDescription,
                BuffIcon = session.BuffIcon,
                PetXpMultiplier = session.PetXpMultiplier,
                PetCatchBonus = session.PetCatchBonus,
                PetHintShield = session.PetHintShield,
                PetHintShieldConsumed = session.PetHintShieldConsumed,
                PetReducePenalty = session.PetReducePenalty,
                PetSnapshotContractVersion = session.PetSnapshotContractVersion,
                PetEffectPolicyVersion = session.PetEffectPolicyVersion,
                PetEffectCompositionVersion = session.PetEffectCompositionVersion,
                PetEffectsEmergencyDisabled = session.PetEffectsEmergencyDisabled,
                PetEffectSnapshottedAtUtc = session.PetEffectSnapshottedAtUtc,
                PetEffectValidUntilUtc = session.PetEffectValidUntilUtc,
            };
        }

        private async Task<LearningSessionDto> BuildExistingSessionDtoAsync(
            LearningSession existingSession,
            CancellationToken ct)
        {
            var correctAnswerNumber = await _uow.AnswerRecord
                .GetCorrectAnswerRecordNumberFromSession(existingSession.Id, ct);

            var vocabularySet = await ResolveSessionVocabularySetAsync(existingSession, ct);
            return BuildSessionDto(
                existingSession,
                existingSession.SessionVocabularies,
                correctAnswerNumber,
                vocabularySet);
        }

        private static PreviewVocabularyItemDto MapToPreviewVocabularyItemDto(Vocabulary vocab) => new()
        {
            Id = vocab.Id,
            Word = vocab.Word ?? string.Empty,
            Meaning = vocab.Meaning ?? string.Empty,
            Pronunciation = vocab.Pronunciation,
            PartOfSpeech = vocab.PartOfSpeech?.ToString(),
            CEFRLevel = vocab.CEFRLevel?.ToString(),
            ExampleSentence = vocab.ExampleSentence,
            PronunciationUrl = vocab.PronunciationUrl
        };

        /// <summary>
        /// Helper: tạo session và persist qua UnitOfWork.
        /// </summary>
        private async Task<LearningSessionDto> CreateSessionAsync(
            int userId, // Id người dùng
            int? setId, // Id bộ từ vựng (nếu có)
            SessionType type, // Loại session (Learning/Review)
            IEnumerable<Vocabulary> vocabularies, // Danh sách từ vựng trong session
            int? petId, // Id pet (nếu có)
            double? catchRate, // Tỷ lệ bắt pet (nếu có)
            PetRewardSelection? rewardSelection,
            CancellationToken ct,
            IReadOnlyDictionary<int, (QuestionType QuestionType, QuestionVariant Variant)>? initialReviewModalities = null,
            double pityCatchBonus = 0)
        {
            var petBuff = await _petBuffService.GetActivePetBuffAsync(userId, ct);
            var contextCreatedAtUtc = _timeProvider.UtcNow;
            var sessionWindowExpiresAtUtc = contextCreatedAtUtc.AddHours(1);
            var petEffectValidUntilUtc = contextCreatedAtUtc.AddHours(24);
            var petEffects = petBuff is null
                ? null
                : await _petEffectCatalogService.ComposeAsync(BuildLearningEffectRequest(petBuff), ct);
            if (petEffects is not null)
                LearningPetEffectBoundaryPolicy.EnsureCompositionAllowed(petEffects);
            var xpMultiplier = GetEffectValue(
                petEffects, PetContextSnapshotPolicy.LearningXpMultiplier, 1m);
            var catchBonus = GetEffectValue(
                petEffects, PetContextSnapshotPolicy.CatchRateBonus, 0m);
            var hintShield = GetEffectValue(
                petEffects, PetContextSnapshotPolicy.SessionHintShield, 0m) >= 1m;
            var reducePenalty = GetEffectValue(
                petEffects, PetContextSnapshotPolicy.WrongAnswerPenaltyShield, 0m) >= 1m;
            var effectsEnabled = petEffects is not null && !petEffects.IsEmergencyDisabled;

            // Tạo đối tượng LearningSession mới
            var session = new LearningSession
            {
                UserId = userId,
                VocabularySetId = setId,
                Type = type,
                FlowVersion = type == SessionType.Learning
                    ? QuestionFlowVersions.AdaptiveV5
                    : QuestionFlowVersions.ReviewV6,
                StartTime = contextCreatedAtUtc,
                EndTime = sessionWindowExpiresAtUtc,
                IsCompleted = false,
                SessionVocabularies = vocabularies.Select((v, index) =>
                {
                    var pinnedModality = type == SessionType.Review
                        && initialReviewModalities != null
                        && initialReviewModalities.TryGetValue(v.Id, out var modality)
                            ? modality
                            : ((QuestionType QuestionType, QuestionVariant Variant)?)null;

                    return new SessionVocabulary
                    {
                        VocabularyId = v.Id,
                        Order = index + 1,
                        CurrentStageIndex = 0,
                        IsCompleted = false,
                        InitialQuestionType = pinnedModality?.QuestionType,
                        InitialVariant = pinnedModality?.Variant,
                        ContentSnapshotJson = CreateContentSnapshot(v).Serialize(),
                        ContentRevisionDigest = CreateContentSnapshot(v).Digest()
                    };
                }).ToList(),
                PetId = petId,
                BuffPetId = petBuff?.PetId,
                CatchRate = catchRate,
                PityCatchBonus = pityCatchBonus,
                PetRewardPolicyVersion = rewardSelection?.PolicyVersion,
                PetRewardConfigVersion = rewardSelection?.ConfigVersion,
                PetRewardConfigDigest = rewardSelection?.ConfigDigest,
                PetRewardConfigSnapshotJson = rewardSelection?.ConfigurationSnapshotJson,
                PetRewardRoll = rewardSelection?.Roll,
                PetRewardTotalWeight = rewardSelection?.TotalWeight,
                PetRewardSelectedAtUtc = rewardSelection?.SelectedAtUtc,

                BuffName = effectsEnabled ? petBuff?.BuffName : null,
                BuffDescription = effectsEnabled ? petBuff?.BuffDescription : null,
                BuffIcon = effectsEnabled ? petBuff?.BuffIcon : null,


                PetXpMultiplier = (double)xpMultiplier,
                PetCatchBonus = (double)catchBonus,
                PetHintShield = hintShield,
                PetReducePenalty = reducePenalty,
                PetSnapshotContractVersion = petBuff is null ? null : PetContextSnapshotPolicy.Version,
                PetEffectPolicyVersion = petEffects?.PolicyVersion,
                PetEffectCompositionVersion = petEffects?.ContractVersion,
                PetEffectsEmergencyDisabled = petEffects?.IsEmergencyDisabled ?? false,
                PetEffectSnapshottedAtUtc = petBuff is null ? null : contextCreatedAtUtc,
                PetEffectValidUntilUtc = petBuff is null ? null : petEffectValidUntilUtc,

            };

            session.CatchRate += session.PetCatchBonus;

            var savedSession = await _uow.LearningSession.CreateLearningSessionAsync(session, ct);
            await _uow.SaveChangesAsync(ct);

            await _activityLogService.TrackStartLearningSessionAsync(userId, savedSession.Id, ct);

            var vocabularySet = await ResolveSessionVocabularySetAsync(savedSession, ct);
            return BuildSessionDto(savedSession, savedSession.SessionVocabularies, currentCorrectAnswered: 0, vocabularySet);
        }

        //------------------------------------READ-------------------------------------------

        public async Task<LearningSessionDto> GetLearningSessionByIdAsync(
            int userId,
            int sessionId,
            CancellationToken ct = default)
        {
            if (userId <= 0)
                throw new ArgumentException("UserId must be greater than zero.", nameof(userId));
            if (sessionId <= 0)
                throw new ArgumentException("SessionId must be greater than zero.", nameof(sessionId));

            var session = await _uow.LearningSession.GetLearningSessionByIdAsync(sessionId, ct)
                ?? throw new KeyNotFoundException("Learning session not found.");
            if (session.UserId != userId)
                throw new UnauthorizedAccessException("User does not have access to this session.");

            var sessionVocabs = (await _uow.SessionVocabulary
                .GetSessionVocabulariesBySessionIdAsync(sessionId, ct))
                .ToList();
            var correctAnswerNumber = await _uow.AnswerRecord
                .GetCorrectAnswerRecordNumberFromSession(sessionId, ct);

            var vocabularySet = await ResolveSessionVocabularySetAsync(session, ct);
            return BuildSessionDto(session, sessionVocabs, correctAnswerNumber, vocabularySet);
        }

        /// <summary>
        /// Lấy danh sách câu hỏi quiz cho một phiên học cụ thể.
        /// Nếu session đã complete thì trả về rỗng.
        /// </summary>
        public async Task<IEnumerable<QuizQuestionDto>> GetSessionQuestionsAsync(
            int userId,
            int sessionId,
            CancellationToken ct = default)
        {
            if (userId <= 0)
                throw new ArgumentException("UserId must be greater than zero.", nameof(userId));
            if (sessionId <= 0)
                throw new ArgumentException("SessionId must be greater than zero.", nameof(sessionId));

            var session = await _uow.LearningSession.GetLearningSessionByIdAsync(sessionId, ct);
            if (session == null)
                throw new KeyNotFoundException("Learning session not found.");
            if (session.UserId != userId)
                throw new UnauthorizedAccessException("User does not have access to this session.");
            if (session.IsCompleted) return Enumerable.Empty<QuizQuestionDto>();

            var user = _uow.User is null
                ? null
                : await _uow.User.GetUserByIdAsync(userId, ct);
            var isListeningMuted = IsListeningCooldownActive(user, _timeProvider.UtcNow);
            var isSpeakingMuted = IsSpeakingCooldownActive(user, _timeProvider.UtcNow) || IsSpeakingDisabledByServer();

            return await GetSessionQuestionsCoreAsync(session, isListeningMuted, isSpeakingMuted, ct);
        }

        public async Task<ListeningModeResponseDto> SetListeningModeAsync(
            int userId,
            int sessionId,
            bool isMuted,
            CancellationToken ct = default)
        {
            var (mutedUntilUtc, questions) = await UpdateMediaMuteCooldownAsync(
                userId,
                sessionId,
                isMuted,
                cooldownConfigKey: "ListeningMuteCooldownMinutes",
                persistCooldownAsync: until => _uow.User.UpdateListeningMutedUntilAsync(userId, until, ct),
                resolveListeningMuted: (_, _) => isMuted,
                resolveSpeakingMuted: (user, utcNow) => IsSpeakingCooldownActive(user, utcNow) || IsSpeakingDisabledByServer(),
                ct);

            return new ListeningModeResponseDto
            {
                IsListeningMuted = isMuted,
                ListeningMutedUntilUtc = mutedUntilUtc,
                Questions = questions
            };
        }

        public async Task<SpeakingModeResponseDto> SetSpeakingModeAsync(
            int userId,
            int sessionId,
            bool isMuted,
            CancellationToken ct = default)
        {
            var (mutedUntilUtc, questions) = await UpdateMediaMuteCooldownAsync(
                userId,
                sessionId,
                isMuted,
                cooldownConfigKey: "SpeakingMuteCooldownMinutes",
                persistCooldownAsync: until => _uow.User.UpdateSpeakingMutedUntilAsync(userId, until, ct),
                resolveListeningMuted: (user, utcNow) => IsListeningCooldownActive(user, utcNow),
                resolveSpeakingMuted: (_, _) => isMuted || IsSpeakingDisabledByServer(),
                ct);

            return new SpeakingModeResponseDto
            {
                IsSpeakingMuted = isMuted,
                SpeakingMutedUntilUtc = mutedUntilUtc,
                Questions = questions
            };
        }

        public async Task<ConsumeSessionHintResponseDto> ConsumeSessionHintAsync(
            int userId,
            int sessionId,
            CancellationToken ct = default)
        {
            if (userId <= 0)
                throw new ArgumentException("UserId must be greater than zero.", nameof(userId));
            if (sessionId <= 0)
                throw new ArgumentException("SessionId must be greater than zero.", nameof(sessionId));

            var session = await _uow.LearningSession.GetLearningSessionByIdAsync(sessionId, ct)
                ?? throw new KeyNotFoundException("Learning session not found.");
            if (session.UserId != userId)
                throw new UnauthorizedAccessException("User does not have access to this session.");
            if (session.IsCompleted)
                throw new InvalidOperationException("Cannot consume hint for a completed session.");

            var user = await _uow.User.GetUserByIdAsync(userId, ct)
                ?? throw new KeyNotFoundException("User not found.");

            var petEffectsExpired = IsPinnedPetEffectsExpired(session);
            var runtimePetEffects = await ResolvePinnedLearningEffectsAsync(session, ct);
            var hasHintShield = !petEffectsExpired &&
                !session.PetEffectsEmergencyDisabled &&
                (runtimePetEffects is null
                    ? session.PetHintShield
                    : GetEffectValue(
                        runtimePetEffects,
                        PetContextSnapshotPolicy.SessionHintShield,
                        0m) >= 1m);

            if (hasHintShield && !session.PetHintShieldConsumed)
            {
                session.PetHintShieldConsumed = true;
                await _uow.LearningSession.UpdateLearningSessionAsync(session, ct);
                await _uow.SaveChangesAsync(ct);

                _logger.LogInformation(
                    "User {UserId} consumed companion hint shield in session {SessionId}. HintBalance preserved at {HintBalance}",
                    userId, sessionId, user.HintBalance);

                return new ConsumeSessionHintResponseDto
                {
                    UsedPetShield = true,
                    PetHintShieldConsumed = true,
                    RemainingHintBalance = user.HintBalance,
                    Message = "Used free companion hint shield."
                };
            }

            if (user.HintBalance <= 0)
            {
                throw new InvalidOperationException("Insufficient hint balance.");
            }

            user.HintBalance -= 1;
            await _uow.User.UpdateUserAsync(user, ct);
            await _uow.SaveChangesAsync(ct);

            _logger.LogInformation(
                "User {UserId} consumed hint balance in session {SessionId}. Remaining: {HintBalance}",
                userId, sessionId, user.HintBalance);

            return new ConsumeSessionHintResponseDto
            {
                UsedPetShield = false,
                PetHintShieldConsumed = session.PetHintShieldConsumed,
                RemainingHintBalance = user.HintBalance,
                Message = "Consumed 1 hint from balance."
            };
        }

        private async Task<(DateTime? MutedUntilUtc, List<QuizQuestionDto> Questions)> UpdateMediaMuteCooldownAsync(
            int userId,
            int sessionId,
            bool isMuted,
            string cooldownConfigKey,
            Func<DateTime?, Task> persistCooldownAsync,
            Func<User?, DateTime, bool> resolveListeningMuted,
            Func<User?, DateTime, bool> resolveSpeakingMuted,
            CancellationToken ct)
        {
            if (userId <= 0)
                throw new ArgumentException("UserId must be greater than zero.", nameof(userId));
            if (sessionId <= 0)
                throw new ArgumentException("SessionId must be greater than zero.", nameof(sessionId));

            var session = await _uow.LearningSession.GetLearningSessionByIdAsync(sessionId, ct)
                ?? throw new KeyNotFoundException("Learning session not found.");
            if (session.UserId != userId)
                throw new UnauthorizedAccessException("User does not have access to this session.");
            if (session.IsCompleted)
                throw new InvalidOperationException("Cannot update media mode for a completed session.");

            var utcNow = _timeProvider.UtcNow;
            DateTime? mutedUntilUtc = null;
            if (isMuted)
            {
                var cooldownMinutes = Math.Clamp(
                    await _sysConfig.GetValueAsync(cooldownConfigKey, 30, ct),
                    1,
                    1440);
                mutedUntilUtc = utcNow.AddMinutes(cooldownMinutes);
            }

            await persistCooldownAsync(mutedUntilUtc);
            await _uow.SaveChangesAsync(ct);

            var user = _uow.User is null
                ? null
                : await _uow.User.GetUserByIdAsync(userId, ct);
            var questions = (await GetSessionQuestionsCoreAsync(
                session,
                resolveListeningMuted(user, utcNow),
                resolveSpeakingMuted(user, utcNow),
                ct)).ToList();

            return (mutedUntilUtc, questions);
        }

        private async Task<IReadOnlyList<QuizQuestionDto>> GetSessionQuestionsCoreAsync(
            LearningSession session,
            bool isListeningMuted,
            bool isSpeakingMuted,
            CancellationToken ct)
        {
            // Lấy tất cả từ vựng trong session
            var sessionVocabs = await _uow.SessionVocabulary.GetSessionVocabulariesBySessionIdAsync(session.Id, ct);
            // Lọc từ vựng chưa hoàn thành
            var incompleteVocabs = sessionVocabs.Where(sv => !sv.IsCompleted).ToList();
            // Nếu tất cả từ vựng đã hoàn thành, trả về rỗng
            if (!incompleteVocabs.Any())
            {
                _logger.LogInformation("All vocabularies completed for session {SessionId}", session.Id);
                return Array.Empty<QuizQuestionDto>();
            }

            // Tạo danh sách câu hỏi quiz từ từ vựng chưa hoàn thành
            var allWords = sessionVocabs
                .Select(GetPinnedVocabulary)
                .Select(vocabulary => vocabulary?.Word)
                .Where(word => !string.IsNullOrWhiteSpace(word))
                .Select(word => word!)
                .ToList();
            var allMeanings = sessionVocabs
                .Select(GetPinnedVocabulary)
                .Select(vocabulary => vocabulary?.Meaning)
                .Where(meaning => !string.IsNullOrWhiteSpace(meaning))
                .Select(meaning => meaning!)
                .ToList();
            var flowPolicy = _questionFlowResolver.Resolve(
                session.Type,
                session.FlowVersion);

            var questions = new List<QuizQuestionDto>();

            // Tạo câu hỏi cho từng từ vựng chưa hoàn thành
            foreach (var sv in incompleteVocabs)
            {
                var vocab = GetPinnedVocabulary(sv);
                if (vocab == null) continue;

                var baseStep = flowPolicy.GetStep(sv.CurrentStageIndex, sv);
                var flowStep = ResolveEffectiveFlowStep(baseStep, isListeningMuted, isSpeakingMuted);
                questions.Add(CreateQuizQuestionDto(
                    vocab,
                    flowStep,
                    allWords,
                    allMeanings,
                    flowStep.IsRemediation,
                    session.FlowVersion));
            }

            // Lấy lịch sử AnswerRecord trong session để điều phối interleaving và contrast bonus
            var sessionAnswerRecords = (await _uow.AnswerRecord
                .GetAnswerRecordsForSessionAsync(session.Id, ct)) ?? [];
            var orderedRecords = sessionAnswerRecords
                .OrderBy(ar => ar.CreatedAt)
                .ThenBy(ar => ar.Id)
                .ToList();
            var nonBonusRecords = orderedRecords
                .Where(ar => ar.QuestionPhase != QuestionPhase.BonusChallenge)
                .ToList();

            // Sắp xếp câu hỏi ban đầu theo Order của SessionVocabulary
            var orderLookup = sessionVocabs.ToDictionary(sv => sv.VocabularyId, sv => sv.Order);
            var orderedByOrder = questions
                .OrderBy(q => orderLookup[q.VocabularyId])
                .ToList();

            // Áp dụng Spacing Effect (Dynamic ở v5+, cố định ở v1-v4) & Interleaving Effect
            List<QuizQuestionDto> sequencedQuestions;
            if (session.FlowVersion >= QuestionFlowVersions.AdaptiveV5)
            {
                var dynamicSpacings = QuestionInterleaver.ComputeDynamicRetrySpacings(nonBonusRecords);
                sequencedQuestions = QuestionInterleaver
                    .InterleaveWithDynamicSpacing(orderedByOrder, dynamicSpacings)
                    .ToList();

                sequencedQuestions = InjectContrastiveWrongWordBonusQuestions(
                    sequencedQuestions,
                    incompleteVocabs,
                    orderedRecords,
                    allWords);
            }
            else
            {
                var recentlyFailedVocabIds = nonBonusRecords
                    .GroupBy(ar => ar.VocabularyId)
                    .Where(g =>
                    {
                        var latest = g.Last();
                        return !latest.IsCorrect
                            || latest.Outcome == AnswerOutcome.Forgotten
                            || latest.Outcome == AnswerOutcome.WrongWord;
                    })
                    .Select(g => g.Key)
                    .ToHashSet();

                sequencedQuestions = QuestionInterleaver
                    .Interleave(orderedByOrder, recentlyFailedVocabIds)
                    .ToList();
            }

            return sequencedQuestions;
        }

        private static Vocabulary? GetPinnedVocabulary(SessionVocabulary sessionVocabulary)
        {
            if (string.IsNullOrWhiteSpace(sessionVocabulary.ContentSnapshotJson))
                return sessionVocabulary.Vocabulary;
            VocabularyContentSnapshot? snapshot;
            try { snapshot = VocabularyContentSnapshot.Deserialize(sessionVocabulary.ContentSnapshotJson); }
            catch (JsonException)
            {
                throw new InvalidOperationException("SESSION_CONTENT_SNAPSHOT_INVALID");
            }
            if (snapshot is null || string.IsNullOrWhiteSpace(sessionVocabulary.ContentRevisionDigest))
                throw new InvalidOperationException("SESSION_CONTENT_SNAPSHOT_INVALID");
            snapshot.Validate(sessionVocabulary.VocabularyId, sessionVocabulary.ContentRevisionDigest);
            return snapshot.ToVocabulary();
        }

        private static VocabularyContentSnapshot CreateContentSnapshot(Vocabulary vocabulary)
        {
            var snapshot = VocabularyContentSnapshot.From(vocabulary);
            snapshot.Validate(vocabulary.Id);
            return snapshot;
        }

        // Helper: tạo QuizQuestionDto từ Vocabulary và QuestionType
        private QuizQuestionDto CreateQuizQuestionDto(
            Vocabulary vocab,
            FlowStep flowStep,
            List<string> allWords,
            List<string> allMeanings,
            bool isRetry,
            int flowVersion = QuestionFlowVersions.Current)
        {
            var type = flowStep.QuestionType;
            var variant = flowStep.Variant;
            var word = vocab.Word
                ?? throw new InvalidOperationException(
                    $"Vocabulary {vocab.Id} does not have a word.");

            string? questionPrompt = null;
            List<string>? options = null;
            List<string>? hintOptionsToEliminate = null;

            if (type == QuestionType.MultipleChoice)
            {
                if (variant == QuestionVariant.MeaningFromWord)
                {
                    questionPrompt = word;
                    (options, hintOptionsToEliminate) = BuildMultipleChoiceOptions(
                        vocab.Meaning ?? string.Empty,
                        allMeanings);
                }
                else
                {
                    questionPrompt = vocab.Meaning;
                    (options, hintOptionsToEliminate) = BuildMultipleChoiceOptions(
                        word,
                        allWords);
                }
            }
            else if (type == QuestionType.FillInBlank)
            {
                if (!(flowVersion >= QuestionFlowVersions.ReviewV6 && variant == QuestionVariant.WordFromMeaning))
                {
                    var contextSource = ContextSentenceResolver.ResolvePromptSource(vocab);
                    if (contextSource is not null)
                    {
                        questionPrompt = BuildContextSentence(contextSource, word);
                    }
                }
            }

            var revealsAnswer = flowStep.RevealsAnswer;
            var showsPromptWord = revealsAnswer || type == QuestionType.Speaking;
            var hidesMeaning = !revealsAnswer && variant == QuestionVariant.MeaningFromWord;
            var hideSpeakingSampleAudio =
                type == QuestionType.Speaking && flowStep.Phase == QuestionPhase.InitialRecall;
            string? hintText = variant switch
            {
                QuestionVariant.FillWithFirstLetter => BuildFirstLetterHint(word),
                _ => BuildAnswerShapeHint(word)
            };

            return new QuizQuestionDto
            {
                VocabularyId = vocab.Id,
                Phase = flowStep.Phase,
                Variant = variant,
                RevealsAnswer = revealsAnswer,
                CountsAsRecall = flowStep.CountsAsRecall,
                Word = showsPromptWord ? word : null,
                Meaning = hidesMeaning ? null : vocab.Meaning,
                Pronunciation = showsPromptWord ? vocab.Pronunciation : null,
                PronunciationUrl =
                    !hideSpeakingSampleAudio &&
                    (type is QuestionType.Listening or QuestionType.Speaking || revealsAnswer)
                        ? vocab.PronunciationUrl
                        : null,
                ImageUrl = vocab.ImageUrl,
                Description = revealsAnswer ? vocab.Description : null,
                ExampleSentence = revealsAnswer ? vocab.ExampleSentence : null,
                ExampleSentenceAudioUrl =
                    revealsAnswer ? vocab.ExampleSentenceAudioUrl : null,
                PartOfSpeech = vocab.PartOfSpeech?.ToString(),
                CEFRLevel = vocab.CEFRLevel?.ToString(),
                QuestionType = type,
                Options = options,
                HintOptionsToEliminate = hintOptionsToEliminate,
                HintText = hintText,
                IsRetry = isRetry,
                QuestionPrompt = questionPrompt,
            };
        }

        private static (List<string> Options, List<string> HintOptionsToEliminate) BuildMultipleChoiceOptions(
            string correctText,
            IReadOnlyList<string> candidatePool,
            string? prioritizedDistractor = null)
        {
            var distractors = new List<string>();
            if (!string.IsNullOrWhiteSpace(prioritizedDistractor) &&
                !string.Equals(prioritizedDistractor.Trim(), correctText.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                distractors.Add(prioritizedDistractor);
            }

            var additionalDistractors = candidatePool
                .Where(c =>
                    !string.Equals(c, correctText, StringComparison.OrdinalIgnoreCase) &&
                    !distractors.Contains(c, StringComparer.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(_ => Guid.NewGuid())
                .Take(3 - distractors.Count);

            distractors.AddRange(additionalDistractors);

            var realDistractors = distractors.ToList();
            while (distractors.Count < 3)
                distractors.Add("—");

            var options = distractors.Append(correctText).OrderBy(_ => Guid.NewGuid()).ToList();
            var hintOptionsToEliminate = realDistractors
                .Where(d => string.IsNullOrWhiteSpace(prioritizedDistractor) ||
                            !string.Equals(d, prioritizedDistractor, StringComparison.OrdinalIgnoreCase))
                .Concat(realDistractors.Where(d =>
                    !string.IsNullOrWhiteSpace(prioritizedDistractor) &&
                    string.Equals(d, prioritizedDistractor, StringComparison.OrdinalIgnoreCase)))
                .Take(2)
                .ToList();

            return (options, hintOptionsToEliminate);
        }

        private List<QuizQuestionDto> InjectContrastiveWrongWordBonusQuestions(
            List<QuizQuestionDto> sequencedQuestions,
            IReadOnlyList<SessionVocabulary> incompleteVocabs,
            IReadOnlyList<AnswerRecord> orderedRecords,
            IReadOnlyList<string> allWords)
        {
            if (orderedRecords.Count == 0)
                return sequencedQuestions;

            var pendingBonusByVocabId = new Dictionary<int, QuizQuestionDto>();
            foreach (var sv in incompleteVocabs)
            {
                var confusedWithWord = GetPendingConfusedWrongWord(orderedRecords, sv.VocabularyId);
                if (string.IsNullOrWhiteSpace(confusedWithWord))
                    continue;

                var vocab = GetPinnedVocabulary(sv);
                if (vocab?.Word is null)
                    continue;

                pendingBonusByVocabId[sv.VocabularyId] = CreateContrastiveBonusChallengeDto(
                    vocab,
                    confusedWithWord,
                    allWords);
            }

            if (pendingBonusByVocabId.Count == 0)
                return sequencedQuestions;

            var withBonuses = new List<QuizQuestionDto>(sequencedQuestions.Count + pendingBonusByVocabId.Count);
            foreach (var question in sequencedQuestions)
            {
                if (pendingBonusByVocabId.Remove(question.VocabularyId, out var bonusQuestion))
                {
                    withBonuses.Add(bonusQuestion);
                }

                withBonuses.Add(question);
            }

            return withBonuses;
        }

        private static string? GetPendingConfusedWrongWord(
            IReadOnlyList<AnswerRecord> orderedRecords,
            int vocabularyId)
        {
            var latestNonBonusIndex = -1;
            AnswerRecord? latestNonBonus = null;
            for (var i = orderedRecords.Count - 1; i >= 0; i--)
            {
                var record = orderedRecords[i];
                if (record.VocabularyId == vocabularyId && record.QuestionPhase != QuestionPhase.BonusChallenge)
                {
                    latestNonBonusIndex = i;
                    latestNonBonus = record;
                    break;
                }
            }

            if (latestNonBonus is not { Outcome: AnswerOutcome.WrongWord } ||
                string.IsNullOrWhiteSpace(latestNonBonus.ConfusedWithWord))
            {
                return null;
            }

            for (var i = latestNonBonusIndex + 1; i < orderedRecords.Count; i++)
            {
                var record = orderedRecords[i];
                if (record.VocabularyId == vocabularyId && record.QuestionPhase == QuestionPhase.BonusChallenge)
                {
                    return null;
                }
            }

            return latestNonBonus.ConfusedWithWord;
        }

        private static QuizQuestionDto CreateContrastiveBonusChallengeDto(
            Vocabulary vocab,
            string confusedWithWord,
            IReadOnlyList<string> allWords)
        {
            var word = vocab.Word
                ?? throw new InvalidOperationException($"Vocabulary {vocab.Id} does not have a word.");

            var (options, hintOptionsToEliminate) = BuildMultipleChoiceOptions(
                word,
                allWords,
                confusedWithWord);

            return new QuizQuestionDto
            {
                VocabularyId = vocab.Id,
                QuestionType = QuestionType.MultipleChoice,
                Phase = QuestionPhase.BonusChallenge,
                Variant = QuestionVariant.WordFromMeaning,
                IsBonusChallenge = true,
                RevealsAnswer = false,
                CountsAsRecall = false,
                Word = null,
                Meaning = vocab.Meaning,
                Pronunciation = null,
                PronunciationUrl = null,
                ImageUrl = vocab.ImageUrl,
                Description = null,
                ExampleSentence = null,
                ExampleSentenceAudioUrl = null,
                PartOfSpeech = vocab.PartOfSpeech?.ToString(),
                CEFRLevel = vocab.CEFRLevel?.ToString(),
                Options = options,
                HintOptionsToEliminate = hintOptionsToEliminate,
                HintText = BuildAnswerShapeHint(word),
                IsRetry = false,
                QuestionPrompt = vocab.Meaning
            };
        }

        private static ComposePetEffectsRequestDto BuildLearningEffectRequest(PetBuffDto buff) =>
            BuildLearningEffectRequest(
                buff.PetId,
                (decimal)buff.XpMultiplier,
                (decimal)buff.CatchRateBonus,
                buff.HasHintShield,
                buff.ReducePenalty);

        private static ComposePetEffectsRequestDto BuildLearningEffectRequest(
            int petId,
            decimal xpMultiplier,
            decimal catchRateBonus,
            bool hasHintShield,
            bool reducePenalty,
            string? policyVersion = null)
        {
            var sourceKey = $"ACTIVE-PET:{petId}";
            var contributions = new List<PetEffectContributionDto>();
            if (xpMultiplier != 1m)
                contributions.Add(Contribution(
                    PetContextSnapshotPolicy.LearningXpMultiplier, sourceKey, xpMultiplier));
            if (catchRateBonus != 0m)
                contributions.Add(Contribution(
                    PetContextSnapshotPolicy.CatchRateBonus, sourceKey, catchRateBonus));
            if (hasHintShield)
                contributions.Add(Contribution(PetContextSnapshotPolicy.SessionHintShield, sourceKey, 1m));
            if (reducePenalty)
                contributions.Add(Contribution(PetContextSnapshotPolicy.WrongAnswerPenaltyShield, sourceKey, 1m));

            return new ComposePetEffectsRequestDto
            {
                ConsumerModule = "M03",
                PolicyVersion = policyVersion,
                RequiredEffectCodes =
                [
                    PetContextSnapshotPolicy.LearningXpMultiplier,
                    PetContextSnapshotPolicy.CatchRateBonus,
                    PetContextSnapshotPolicy.SessionHintShield,
                    PetContextSnapshotPolicy.WrongAnswerPenaltyShield
                ],
                Contributions = contributions
            };
        }

        private bool IsPinnedPetEffectsExpired(LearningSession session) =>
            session.PetEffectValidUntilUtc.HasValue &&
            _timeProvider.UtcNow > session.PetEffectValidUntilUtc.Value;

        internal static int CalculateSessionPetExperience(
            IReadOnlyCollection<AnswerRecord> answerRecords,
            int wordCount)
        {
            var effectiveWordCount = Math.Max(1, wordCount);
            var nonBonusAnswers = answerRecords
                .Where(a => a.QuestionPhase != QuestionPhase.BonusChallenge)
                .ToList();

            var accuracy = nonBonusAnswers.Count == 0
                ? 1.0
                : (double)nonBonusAnswers.Count(a => a.IsCorrect) / nonBonusAnswers.Count;
            var volumeScale = Math.Clamp(effectiveWordCount / 5.0, 0.5, 1.5);
            var rawExp = (50.0 + 50.0 * accuracy) * volumeScale;
            return Math.Clamp((int)Math.Round(rawExp, MidpointRounding.AwayFromZero), 25, 150);
        }

        private async Task<PetEffectCompositionDto?> ResolvePinnedLearningEffectsAsync(
            LearningSession session,
            CancellationToken ct)
        {
            if (session.BuffPetId is not { } petId ||
                session.PetEffectPolicyVersion is not { } policyVersion ||
                !policyVersion.StartsWith("PET-EFFECTS-", StringComparison.Ordinal) ||
                IsPinnedPetEffectsExpired(session))
            {
                return null;
            }

            var composition = await _petEffectCatalogService.ComposeAsync(
                BuildLearningEffectRequest(
                    petId,
                    (decimal)session.PetXpMultiplier,
                    (decimal)session.PetCatchBonus,
                    session.PetHintShield,
                    session.PetReducePenalty,
                    policyVersion),
                ct);
            LearningPetEffectBoundaryPolicy.EnsureCompositionAllowed(composition);
            return composition;
        }

        private static PetEffectContributionDto Contribution(
            string effectCode, string sourceKey, decimal value) => new()
            {
                EffectCode = effectCode,
                SourceKey = sourceKey,
                Value = value
            };

        private static decimal GetEffectValue(
            PetEffectCompositionDto? composition, string effectCode, decimal fallback) =>
            composition?.Effects.SingleOrDefault(x => x.EffectCode == effectCode)?.Value ?? fallback;

                private static string? BuildFirstLetterHint(string? word)
        {
            if (string.IsNullOrWhiteSpace(word))
                return null;

            var trimmedWord = word.Trim();
            if (trimmedWord.Length == 1)
                return $"Chữ cái: {char.ToUpperInvariant(trimmedWord[0])}";

            var masked = $"{char.ToUpperInvariant(trimmedWord[0])} " + string.Join(" ", Enumerable.Repeat("_", trimmedWord.Length - 1));
            return $"Gợi ý chữ cái đầu: {masked} ({trimmedWord.Length} chữ cái)";
        }

        private static string? BuildAnswerShapeHint(string? word)
        {
            if (string.IsNullOrWhiteSpace(word))
                return null;

            var trimmedWord = word.Trim();
            return trimmedWord.Length == 1
                ? $"1 ký tự: {char.ToUpperInvariant(trimmedWord[0])}"
                : $"Bắt đầu: {char.ToUpperInvariant(trimmedWord[0])} · "
                    + $"Kết thúc: {char.ToUpperInvariant(trimmedWord[^1])} · "
                    + $"{trimmedWord.Length} ký tự";
        }

        /// <summary>
        /// Tạo câu ví dụ (context sentence) bằng cách thay thế từ cần học bằng "___".
        /// So sánh case-insensitive để tìm vị trí từ trong câu.
        /// </summary>
        private static string BuildContextSentence(string description, string word)
        {
            // Dùng regex để thay thế toàn bộ word boundary một cách an toàn
            var pattern = System.Text.RegularExpressions.Regex.Escape(word);
            return System.Text.RegularExpressions.Regex.Replace(
                description,
                pattern,
                "___",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }

        private bool IsSpeakingDisabledByServer() =>
            _pronunciationOptions is { Enabled: false };

        private static bool IsListeningCooldownActive(User? user, DateTime utcNow) =>
            user?.ListeningMutedUntilUtc is DateTime mutedUntil && mutedUntil > utcNow;

        private static bool IsListeningCooldownOrGraceActive(User? user, DateTime utcNow) =>
            user?.ListeningMutedUntilUtc is DateTime mutedUntil &&
            mutedUntil.AddMinutes(5) > utcNow;

        private static bool IsSpeakingCooldownActive(User? user, DateTime utcNow) =>
            user?.SpeakingMutedUntilUtc is DateTime mutedUntil && mutedUntil > utcNow;

        private static bool IsSpeakingCooldownOrGraceActive(User? user, DateTime utcNow) =>
            user?.SpeakingMutedUntilUtc is DateTime mutedUntil &&
            mutedUntil.AddMinutes(5) > utcNow;

        private static FlowStep ResolveEffectiveFlowStep(
            FlowStep baseStep,
            bool useAudioFallback,
            bool useSpeakingFallback)
        {
            if (useAudioFallback && baseStep.QuestionType == QuestionType.Listening)
            {
                return baseStep with
                {
                    QuestionType = QuestionType.FillInBlank,
                    Variant = QuestionVariant.RecallFromMeaning
                };
            }

            if (useSpeakingFallback && baseStep.QuestionType == QuestionType.Speaking)
            {
                return baseStep with
                {
                    QuestionType = QuestionType.FillInBlank,
                    Variant = QuestionVariant.TypeInsteadOfSpeaking
                };
            }

            return baseStep;
        }

        private FlowStep ResolveEffectiveSubmitStep(
            FlowStep baseStep,
            SubmitAnswerRequestDto request,
            User? user,
            DateTime utcNow)
        {
            var canUseAudioFallback = baseStep.QuestionType == QuestionType.Listening
                && request.QuestionType == QuestionType.FillInBlank
                && request.Variant == QuestionVariant.RecallFromMeaning
                && IsListeningCooldownOrGraceActive(user, utcNow);

            var canUseSpeakingFallback = baseStep.QuestionType == QuestionType.Speaking
                && request.QuestionType == QuestionType.FillInBlank
                && request.Variant == QuestionVariant.TypeInsteadOfSpeaking
                && (IsSpeakingCooldownOrGraceActive(user, utcNow) || IsSpeakingDisabledByServer());

            return ResolveEffectiveFlowStep(baseStep, canUseAudioFallback, canUseSpeakingFallback);
        }

        private static FlowStep ResolveBonusChallengeStep(
            FlowStep baseStep,
            SubmitAnswerRequestDto request)
        {
            if (request.QuestionType == QuestionType.Flashcard)
            {
                throw new InvalidOperationException(
                    $"Invalid question type {request.QuestionType} for bonus challenge.");
            }

            var isCompatibleType = request.QuestionType == QuestionType.MultipleChoice
                || request.QuestionType == baseStep.QuestionType;
            if (!isCompatibleType)
            {
                throw new InvalidOperationException(
                    $"Question type mismatch. Expected {baseStep.QuestionType}, received {request.QuestionType}.");
            }

            var variant = request.QuestionType == QuestionType.MultipleChoice
                ? request.Variant ?? QuestionVariant.WordFromMeaning
                : request.Variant ?? baseStep.Variant;

            return new FlowStep(
                QuestionType: request.QuestionType,
                Phase: QuestionPhase.BonusChallenge,
                RevealsAnswer: false,
                CountsAsRecall: false,
                IsRemediation: false,
                Variant: variant);
        }

        //------------------------------------UPDATE-----------------------------------------

        /// <summary>
        /// Hoàn thành session: cập nhật trạng thái, cộng XP/AP, grant pet, upgrade pet, update progress.
        /// Trả về DTO tuỳ theo SessionType.
        /// </summary>
        public async Task<object> CompleteSessionAsync(int userId, int sessionId,
            SessionType sessionType, CancellationToken ct = default)
        {
            if (userId <= 0) throw new ArgumentException("UserId must be greater than zero.", nameof(userId));
            if (sessionId <= 0) throw new ArgumentException("SessionId must be greater than zero.", nameof(sessionId));
            await using var transaction = await _uow.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            try
            {
                var result = await CompleteSessionCoreAsync(userId, sessionId, sessionType, ct);
                await transaction.CommitAsync(ct);
                return result;
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                _uow.ClearTrackedChanges();
                var committed = await _uow.LearningSession.GetLearningSessionByIdAsync(sessionId, ct);
                if (committed is not null && committed.UserId == userId &&
                    committed.Type == sessionType && committed.IsCompleted)
                    return ReadCompletionSummary(committed);
                throw new InvalidOperationException("SESSION_FINALIZATION_CONFLICT");
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                _uow.ClearTrackedChanges();
                throw;
            }
        }

        private static object ReadCompletionSummary(LearningSession session)
        {
            if (string.IsNullOrWhiteSpace(session.CompletionSummaryJson))
                throw new InvalidOperationException("Session is already completed; legacy summary is unavailable.");
            object? result = session.Type == SessionType.Learning
                ? JsonSerializer.Deserialize<CompleteLearningSessionResponseDto>(session.CompletionSummaryJson)
                : JsonSerializer.Deserialize<CompleteReviewingSessionResponseDto>(session.CompletionSummaryJson);
            return result ?? throw new InvalidOperationException("SESSION_COMPLETION_SUMMARY_INVALID");
        }

        private async Task<object> CompleteSessionCoreAsync(
            int userId,
            int sessionId,
            SessionType sessionType,
            CancellationToken ct = default)
        {
            if (userId <= 0) throw new ArgumentException("UserId must be greater than zero.", nameof(userId));
            if (sessionId <= 0) throw new ArgumentException("SessionId must be greater than zero.", nameof(sessionId));

            var session = await _uow.LearningSession.GetLearningSessionByIdAsync(sessionId, ct);
            if (session == null || session.UserId != userId) throw new UnauthorizedAccessException("User does not have access to this session");

            if (session.Type != sessionType)
                throw new InvalidOperationException(
                    $"Session type mismatch. Expected {session.Type}, received {sessionType}.");
            if (session.IsCompleted) return ReadCompletionSummary(session);

            var sessionVocabs = await _uow.SessionVocabulary.GetSessionVocabulariesBySessionIdAsync(sessionId, ct);
            if (!sessionVocabs.Any()) throw new InvalidOperationException("Session has no vocabulary evidence to complete.");
            if (sessionVocabs.Any(sv => !sv.IsCompleted)) throw new InvalidOperationException("Not all vocabularies are completed in this session");

            // Update session
            session.IsCompleted = true;
            session.FinalizationConcurrencyToken = Guid.NewGuid();
            session.EndTime = _timeProvider.UtcNow;
            await _uow.LearningSession.UpdateLearningSessionAsync(session, ct);
            // Claim completion with optimistic concurrency, holding its write lock until commit.
            await _uow.SaveChangesAsync(ct);

            await _activityLogService.TrackFinishLearningSessionAsync(userId, sessionId, ct);

            var rewardsAllowed = true;
            if (sessionType == SessionType.Learning && session.VocabularySetId.HasValue)
            {
                var currentSet = await _uow.VocabularySet.GetVocabularySetByIdAsync(
                    session.VocabularySetId.Value, ct);
                rewardsAllowed = currentSet?.IsActive == true;
            }

            int baseXp = sessionType == SessionType.Learning
                ? await _sysConfig.GetValueAsync("XpRewardNewSession", 70, ct)
                : await _sysConfig.GetValueAsync("XpRewardReviewSession", 100, ct);
            var petEffectsExpired = IsPinnedPetEffectsExpired(session);
            var runtimePetEffects = await ResolvePinnedLearningEffectsAsync(session, ct);
            var runtimeXpMultiplier = petEffectsExpired
                ? 1m
                : runtimePetEffects is null
                    ? (decimal)session.PetXpMultiplier
                    : GetEffectValue(
                        runtimePetEffects,
                        PetContextSnapshotPolicy.LearningXpMultiplier,
                        1m);
            var runtimeCatchBonus = petEffectsExpired
                ? 0m
                : runtimePetEffects is null
                    ? (decimal)session.PetCatchBonus
                    : GetEffectValue(
                        runtimePetEffects,
                        PetContextSnapshotPolicy.CatchRateBonus,
                        0m);
            var appliedSessionEffects = new List<AppliedLearningPetEffectDto>();
            var xpEffect = runtimePetEffects?.Effects.SingleOrDefault(
                effect => effect.EffectCode == PetContextSnapshotPolicy.LearningXpMultiplier &&
                          effect.Value != 1m);
            if (xpEffect is not null)
                appliedSessionEffects.Add(MapAppliedPetEffect(xpEffect));
            var catchEffect = runtimePetEffects?.Effects.SingleOrDefault(
                effect => effect.EffectCode == PetContextSnapshotPolicy.CatchRateBonus &&
                          effect.Value != 0m);
            if (sessionType == SessionType.Learning &&
                session.PetId.HasValue &&
                session.CatchRate.HasValue &&
                catchEffect is not null)
            {
                appliedSessionEffects.Add(MapAppliedPetEffect(catchEffect));
            }
            session.AppliedPetEffectsJson = JsonSerializer.Serialize(appliedSessionEffects);
            int xpEarned = (int)Math.Round(baseXp * (double)runtimeXpMultiplier);

            // D-011 / CT-07: AP is frozen; preserve its historical balance.
            const int apEarned = 0;
            if (!rewardsAllowed)
            {
                xpEarned = 0;
                appliedSessionEffects.Clear();
                session.AppliedPetEffectsJson = "[]";
            }

            // Learning-specific updates
            bool isPetRewardGranted = false;
            bool isPetAlreadyOwned = false;
            bool isNewPetCaught = false;
            bool isVocabularySetNewlyCompleted = false;
            int petId = 0;
            string? petName = null;
            string? petDescription = null;
            string? petImageUrl = null;
            string? petRarity = null;
            string? petType = null;
            PetGrantResult? petGrantResult = null;

            if (sessionType == SessionType.Learning && session.VocabularySetId.HasValue)
            {
                var userVocabularySet = await _uow.UserVocabularySet.GetUserVocabularySetAsync(userId, session.VocabularySetId.Value, ct);
                if (userVocabularySet != null)
                {
                    userVocabularySet.TotalCompletedSession += 1;

                    var wasSetCompleted = userVocabularySet.IsCompleted;
                    var vocabularies = await _uow.SetVocabulary.GetUnlearnedVocabulariesFromSetAsync(userId, session.VocabularySetId.Value, 1, ct);
                    if (!vocabularies.Any())
                    {
                        userVocabularySet.IsCompleted = true;
                        if (!wasSetCompleted && rewardsAllowed)
                            isVocabularySetNewlyCompleted = true;
                    }

                    await _uow.UserVocabularySet.UpdateUserVocabularySetAsync(userVocabularySet, ct);
                }
            }

            // Pet reward logic
            EffortCompensationResultDto? effortCompensation = null;
            if (rewardsAllowed && sessionType == SessionType.Learning && session.PetId.HasValue && session.CatchRate.HasValue)
            {
                if (!session.VocabularySetId.HasValue) throw new InvalidOperationException("VocabularySetId is required for learning session");

                var effectiveCatchRate = Math.Clamp(
                    session.CatchRate.Value - session.PetCatchBonus + (double)runtimeCatchBonus,
                    0.0,
                    1.0);
                petGrantResult = await _userOwnedPetService.GrantPetAsync(
                    userId,
                    session.PetId.Value,
                    effectiveCatchRate,
                    "M03",
                    $"learning-session:{session.Id}",
                    ct);
                isPetRewardGranted = petGrantResult.IsSuccess;
                isPetAlreadyOwned = petGrantResult.AlreadyOwned;
                isNewPetCaught = petGrantResult.IsSuccess && !petGrantResult.AlreadyOwned;

                var pet = await _uow.Pet.GetPetByIdAsync(session.PetId.Value, ct);
                if (pet != null)
                {
                    petId = pet.Id;
                    petName = pet.Name;
                    petDescription = pet.Description;
                    petImageUrl = pet.ImageRightsCleared
                        ? pet.ImageUrl ?? PetService.DefaultPetImageUrl
                        : PetService.DefaultPetImageUrl;
                    petRarity = pet.Rarity.ToString();
                    petType = pet.Type.ToString();

                    if (petGrantResult.OutcomeCode == "NOT_GRANTED")
                    {
                        effortCompensation = await _userOwnedPetService.GrantEffortCompensationAsync(
                            userId,
                            pet.Id,
                            pet.Rarity,
                            "M03",
                            $"learning-session:{session.Id}:effort",
                            ct);
                    }
                }
            }

            // Update user XP/AP
            var user = await _uow.User.GetUserByIdAsync(userId, ct);
            if (user == null) throw new InvalidOperationException("User not found");

            if (rewardsAllowed)
                await _uow.User.UpdateUserXPAndAPAsync(userId, xpEarned, apEarned, ct);

            // Upgrade active pet (if any) using accuracy and session volume
            var activePet = await _uow.UserOwnedPet.GetActiveOwnedPetByUserIdAsync(userId, ct);
            var petUpgraded = new UpgradePetDto();
            if (rewardsAllowed && activePet != null)
            {
                var answerRecords = _uow.AnswerRecord is not null
                    ? await _uow.AnswerRecord.GetAnswerRecordsForSessionAsync(session.Id, ct)
                    : [];
                var petExp = CalculateSessionPetExperience(answerRecords ?? [], sessionVocabs.Count());
                petUpgraded = await _userOwnedPetService.AwardPetExperienceAsync(
                    userId,
                    activePet.Id,
                    petExp,
                    "M03",
                    $"learning-session:{session.Id}:active-pet-xp",
                    ct);
            }

            // Commit all changes done so far
            await _uow.SaveChangesAsync(ct);

            // Pin the exact response and event in the same transaction as rewards.
            object result;
            if (sessionType == SessionType.Learning)
            {
                result = new CompleteLearningSessionResponseDto
                {
                    XpEarned = xpEarned,
                    IsPetRewardGranted = isPetRewardGranted,
                    IsPetAlreadyOwned = isPetAlreadyOwned,
                    PetId = petId,
                    PetName = petName,
                    Description = petDescription,
                    ImageUrl = petImageUrl,
                    PetRarity = petRarity,
                    PetType = petType,
                    PetRewardOutcome = petGrantResult?.OutcomeCode,
                    PetDuplicateClaimId = petGrantResult?.DuplicateClaimId,
                    PetDuplicatePolicyVersion = petGrantResult?.DuplicatePolicyVersion,
                    PetDuplicateActions = petGrantResult?.DuplicateActions ?? [],
                    GrowthMaterialEarned = effortCompensation?.MaterialEarned ?? 0,
                    CurrentGrowthMaterialBalance = effortCompensation?.CurrentMaterialBalance ?? 0,
                    NextPityCatchBonus = effortCompensation?.NextPityCatchBonus ?? 0,
                    UserPetId = petUpgraded.PetId,
                    UserPetExperience = petUpgraded.Experience,
                    UserPetLevel = petUpgraded.Level,
                    UserPetIsLevelUp = petUpgraded.IsLevelUp,
                    UserPetIsEvolved = petUpgraded.IsEvolved,
                    PetEffectBoundaryPolicyVersion = LearningPetEffectBoundaryPolicy.ContractVersion,
                    PetEffectPolicyVersion = session.PetEffectPolicyVersion,
                    PetEffectCompositionVersion = session.PetEffectCompositionVersion,
                    AppliedPetEffects = appliedSessionEffects,
                    Message = !rewardsAllowed
                        ? "Learning session completed without rewards because this vocabulary set was recalled."
                        : petGrantResult?.OutcomeCode == "DUPLICATE_PENDING"
                        ? "Learning session completed! Choose how to use your duplicate Pet."
                        : isPetRewardGranted
                            ? "Learning session completed! You caught a Pet!"
                            : "Learning session completed! You earned XP!"
                };
            }
            else
            {
                result = new CompleteReviewingSessionResponseDto
                {
                    XpEarned = xpEarned,
                    ApEarned = apEarned,
                    UserPetId = petUpgraded.PetId,
                    UserPetExperience = petUpgraded.Experience,
                    UserPetLevel = petUpgraded.Level,
                    UserPetIsLevelUp = petUpgraded.IsLevelUp,
                    UserPetIsEvolved = petUpgraded.IsEvolved,
                    PetEffectBoundaryPolicyVersion = LearningPetEffectBoundaryPolicy.ContractVersion,
                    PetEffectPolicyVersion = session.PetEffectPolicyVersion,
                    PetEffectCompositionVersion = session.PetEffectCompositionVersion,
                    AppliedPetEffects = appliedSessionEffects,
                    Message = "Phiên ôn tập đã hoàn thành! Bạn đã nhận được kinh nghiệm và điểm nâng cấp thú!"
                };
            }
            session.CompletionSummaryJson = JsonSerializer.Serialize(result, result.GetType());
            await _uow.LearningSession.UpdateLearningSessionAsync(session, ct);
            await _uow.LearningSession.AddCompletionOutboxAsync(new LearningSessionCompletedOutboxMessage
            {
                SessionId = session.Id,
                UserId = userId,
                SessionType = sessionType,
                OccurredAtUtc = session.EndTime,
                IsNewPetCaught = isNewPetCaught,
                IsVocabularySetNewlyCompleted = isVocabularySetNewlyCompleted
            }, ct);
            await _uow.SaveChangesAsync(ct);
            return result;
        }

        /// <summary>
        /// Xử lý khi user gửi câu trả lời cho một câu hỏi trong session.
        /// Cập nhật AnswerRecord, session vocabulary, và tính level/progress.
        /// </summary>
        public async Task<SubmitAnswerResponseDto> SubmitAnswerAsync(
            int userId,
            int sessionId,
            SubmitAnswerRequestDto request,
            CancellationToken ct = default)
        {
            //Validation
            if (request == null
                || request.VocabularyId <= 0
                || request.SubmissionId == Guid.Empty
                || request.Answer == null
                || request.ResponseTimeSeconds < 0
                || request.HintCount < 0)
                throw new ArgumentException("Invalid request data");

            // Authorize before looking up an idempotent response so submissions
            // cannot be used to inspect another user's session.
            _ = await _uow.LearningSession
                .GetExistingLearningSessionForUserAsync(userId, sessionId, ct)
                ?? throw new UnauthorizedAccessException();

            var replay = await FindExistingSubmissionAsync(
                sessionId,
                request.SubmissionId,
                request.VocabularyId,
                request.QuestionType,
                request.Variant,
                request.Answer,
                ct);
            if (replay != null)
            {
                LogSubmissionReplay(sessionId, request.VocabularyId, request.SubmissionId, request.QuestionType);
                return replay;
            }

            await using var transaction = await _uow.BeginTransactionAsync(ct);
            try
            {
                replay = await FindExistingSubmissionAsync(
                    sessionId,
                    request.SubmissionId,
                    request.VocabularyId,
                    request.QuestionType,
                    request.Variant,
                    request.Answer,
                    ct);
                if (replay != null)
                {
                    await transaction.CommitAsync(ct);
                    LogSubmissionReplay(sessionId, request.VocabularyId, request.SubmissionId, request.QuestionType);
                    return replay;
                }

                var session = await _uow.LearningSession
                    .GetExistingLearningSessionForUserAsync(userId, sessionId, ct)
                    ?? throw new UnauthorizedAccessException();

                if (session.IsCompleted)
                    throw new InvalidOperationException("Cannot submit an answer to a completed session.");

                var sessionVocab = await _uow.SessionVocabulary
                    .GetSessionVocabularyAsync(sessionId, request.VocabularyId, ct)
                    ?? throw new KeyNotFoundException();

                var vocab = GetPinnedVocabulary(sessionVocab)
                    ?? throw new KeyNotFoundException();

                if (sessionVocab.IsCompleted)
                    throw new InvalidOperationException("Vocabulary is already completed in this session.");

                var flowPolicy = _questionFlowResolver.Resolve(
                    session.Type,
                    session.FlowVersion);
                var baseStep = flowPolicy.GetStep(
                    sessionVocab.CurrentStageIndex,
                    sessionVocab);
                var user = _uow.User is null
                    ? null
                    : await _uow.User.GetUserByIdAsync(userId, ct);
                var flowStep = request.IsBonusChallenge
                    ? ResolveBonusChallengeStep(baseStep, request)
                    : ResolveEffectiveSubmitStep(
                        baseStep,
                        request,
                        user,
                        _timeProvider.UtcNow);
                var previousStageIndex = sessionVocab.CurrentStageIndex;
                var expectedQuestionType = flowStep.QuestionType;
                if (request.QuestionType != expectedQuestionType)
                    throw new InvalidOperationException(
                        $"Question type mismatch. Expected {expectedQuestionType}, received {request.QuestionType}.");

                if (request.IsBonusChallenge && session.FlowVersion >= QuestionFlowVersions.AdaptiveV5)
                {
                    var sessionRecords = (await _uow.AnswerRecord
                        .GetAnswerRecordsForSessionAsync(sessionId, ct)) ?? [];
                    var orderedRecords = sessionRecords
                        .OrderBy(ar => ar.CreatedAt)
                        .ThenBy(ar => ar.Id)
                        .ToList();
                    if (GetPendingConfusedWrongWord(orderedRecords, vocab.Id) is null)
                    {
                        throw new InvalidOperationException(
                            "No pending bonus challenge for this vocabulary.");
                    }
                }

                var allSessionVocabs = await _uow.SessionVocabulary
                    .GetSessionVocabulariesBySessionIdAsync(sessionId, ct);
                var allWords = allSessionVocabs
                    .Select(GetPinnedVocabulary)
                    .Select(v => v?.Word)
                    .Where(w => !string.IsNullOrWhiteSpace(w))
                    .Select(w => w!)
                    .ToList();
                var allMeanings = allSessionVocabs
                    .Select(GetPinnedVocabulary)
                    .Select(v => v?.Meaning)
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .Select(m => m!)
                    .ToList();

                var isMeaningTarget = flowStep.Variant == QuestionVariant.MeaningFromWord;
                var targetAnswer = isMeaningTarget
                    ? vocab.Meaning ?? string.Empty
                    : vocab.Word ?? string.Empty;
                var candidates = isMeaningTarget
                    ? allMeanings
                    : allWords;

                // Academic truth is computed before any pet effect is resolved. Pet effects
                // may change assistance or rewards, never this result or the flow transition.
                var verdict = EvaluateAnswer(expectedQuestionType, request.Answer, targetAnswer, candidates, flowStep.Variant);
                var isNearMissRetry = verdict.Outcome == AnswerOutcome.NearMiss &&
                    (session.Type == SessionType.Learning || flowStep.IsRemediation);

                var response = await PersistAnswerOutcomeAsync(
                    userId,
                    sessionId,
                    session,
                    sessionVocab,
                    vocab,
                    allSessionVocabs,
                    flowPolicy,
                    flowStep,
                    previousStageIndex,
                    verdict,
                    isNearMissRetry,
                    request.IsBonusChallenge,
                    request.SubmissionId,
                    request.QuestionType,
                    request.Variant,
                    request.Answer,
                    targetAnswer,
                    request.ResponseTimeSeconds,
                    request.HintCount,
                    overrideFeedbackHint: null,
                    speakingScores: null,
                    ct);

                await transaction.CommitAsync(ct);
                return response;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                await transaction.RollbackAsync(ct);
                _uow.ClearTrackedChanges();

                replay = await FindExistingSubmissionAsync(
                    sessionId,
                    request.SubmissionId,
                    request.VocabularyId,
                    request.QuestionType,
                    request.Variant,
                    request.Answer,
                    ct);
                if (replay != null)
                    return replay;

                throw new InvalidOperationException(
                    "The question state changed while the answer was being submitted. Refresh and retry the current question.",
                    ex);
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(ct);
                _uow.ClearTrackedChanges();

                replay = await FindExistingSubmissionAsync(
                    sessionId,
                    request.SubmissionId,
                    request.VocabularyId,
                    request.QuestionType,
                    request.Variant,
                    request.Answer,
                    ct);
                if (replay != null)
                    return replay;

                throw;
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                _uow.ClearTrackedChanges();
                throw;
            }
        }

        public async Task<SubmitAnswerResponseDto> SubmitSpeakingAnswerAsync(
            int userId,
            int sessionId,
            SubmitSpeakingAnswerRequestDto request,
            CancellationToken ct = default)
        {
            if (request == null
                || request.VocabularyId <= 0
                || request.SubmissionId == Guid.Empty
                || request.ResponseTimeSeconds < 0
                || request.HintCount < 0
                || request.AudioBytes == null
                || request.AudioBytes.Length == 0)
                throw new ArgumentException("Invalid speaking answer request data.");

            var parsedAudio = PronunciationPcmAudio.Parse(request.AudioBytes, request.AudioContentType);

            _ = await _uow.LearningSession
                .GetExistingLearningSessionForUserAsync(userId, sessionId, ct)
                ?? throw new UnauthorizedAccessException();

            var replay = await FindExistingSubmissionAsync(
                sessionId,
                request.SubmissionId,
                request.VocabularyId,
                QuestionType.Speaking,
                QuestionVariant.SpeakWord,
                expectedAnswer: null,
                ct);
            if (replay != null)
            {
                LogSubmissionReplay(sessionId, request.VocabularyId, request.SubmissionId, QuestionType.Speaking);
                return replay;
            }

            var preCheckSession = await _uow.LearningSession
                .GetExistingLearningSessionForUserAsync(userId, sessionId, ct)
                ?? throw new UnauthorizedAccessException();
            if (preCheckSession.IsCompleted)
                throw new InvalidOperationException("Cannot submit an answer to a completed session.");

            var preCheckSessionVocab = await _uow.SessionVocabulary
                .GetSessionVocabularyAsync(sessionId, request.VocabularyId, ct)
                ?? throw new KeyNotFoundException();
            var preCheckVocab = GetPinnedVocabulary(preCheckSessionVocab)
                ?? throw new KeyNotFoundException();
            if (preCheckSessionVocab.IsCompleted)
                throw new InvalidOperationException("Vocabulary is already completed in this session.");

            var flowPolicy = _questionFlowResolver.Resolve(
                preCheckSession.Type,
                preCheckSession.FlowVersion);
            var baseStep = flowPolicy.GetStep(
                preCheckSessionVocab.CurrentStageIndex,
                preCheckSessionVocab);
            if (baseStep.QuestionType != QuestionType.Speaking)
                throw new InvalidOperationException(
                    $"Question type mismatch. Expected {baseStep.QuestionType}, received {QuestionType.Speaking}.");

            if (_pronunciationProvider is null || IsSpeakingDisabledByServer())
                throw new PronunciationUnavailableException("Speaking assessment is currently unavailable.");

            var targetWord = preCheckVocab.Word
                ?? throw new InvalidOperationException($"Vocabulary {preCheckVocab.Id} does not have a word.");
            var targetAccent = string.Equals(request.TargetAccent?.Trim(), "en-GB", StringComparison.OrdinalIgnoreCase)
                ? "en-GB"
                : "en-US";
            var normalizedMime = string.IsNullOrWhiteSpace(request.AudioContentType)
                ? "audio/wav"
                : request.AudioContentType.Split(';', 2)[0].Trim().ToLowerInvariant();

            var existingAttempts = (await _uow.AnswerRecord
                .GetAllAnswerRecordAttemptsForVocabInSession(sessionId, preCheckVocab.Id, ct)) ?? [];
            var trailingNearMissCount = CountTrailingNearMissAtStage(
                existingAttempts,
                preCheckSessionVocab.CurrentStageIndex);

            var providerOutput = await AssessSpeakingAudioAsync(
                request.AudioBytes,
                normalizedMime,
                targetWord,
                targetAccent,
                parsedAudio.DurationMs,
                ct);

            var hasRecognizedMismatch = providerOutput.QualityFlags.Contains(
                "RECOGNIZED_TEXT_MISMATCH",
                StringComparer.OrdinalIgnoreCase);

            PronunciationScoreDecision scoreDecision;
            if (hasRecognizedMismatch)
            {
                var cappedOverall = Math.Min(providerOutput.PronunciationScore, 35.0);
                scoreDecision = new PronunciationScoreDecision(
                    cappedOverall,
                    PronunciationFeedbackPolicy.Substandard,
                    PronunciationResult.Wrong,
                    "RECOGNIZED_TEXT_MISMATCH");
            }
            else
            {
                scoreDecision = PronunciationFeedbackPolicy.Evaluate(
                    providerOutput.AccuracyScore,
                    providerOutput.FluencyScore,
                    providerOutput.CompletenessScore,
                    providerOutput.PronunciationScore);
            }

            var passScoreThreshold = Math.Clamp(
                await _sysConfig.GetValueAsync("SpeakingPassScoreThreshold", 70.0, ct),
                1.0,
                100.0);

            var isPass = scoreDecision.OverallScore >= passScoreThreshold
                && scoreDecision.Classification != PronunciationFeedbackPolicy.Substandard;

            var allowSpeakingNearMissRetry =
                preCheckSession.Type == SessionType.Learning || baseStep.IsRemediation;
            AnswerVerdict verdict;
            bool isNearMissRetry;
            if (isPass)
            {
                verdict = new AnswerVerdict(AnswerOutcome.Correct, AcademicCorrect: true, null, null);
                isNearMissRetry = false;
            }
            else if (scoreDecision.Classification == PronunciationFeedbackPolicy.NeedsPractice
                && trailingNearMissCount == 0)
            {
                verdict = new AnswerVerdict(AnswerOutcome.NearMiss, AcademicCorrect: false, null, null);
                isNearMissRetry = allowSpeakingNearMissRetry;
            }
            else
            {
                verdict = new AnswerVerdict(AnswerOutcome.Forgotten, AcademicCorrect: false, null, null);
                isNearMissRetry = false;
            }

            var speakingScores = new SpeakingScoreSnapshot(
                Math.Round(scoreDecision.OverallScore, 1),
                Math.Round(providerOutput.AccuracyScore, 1),
                Math.Round(providerOutput.FluencyScore, 1),
                Math.Round(providerOutput.CompletenessScore, 1));
            var storedAnswerPayload = speakingScores.Format();
            var feedbackHint = BuildSpeakingFeedbackHint(
                verdict.Outcome,
                speakingScores.PronunciationScore,
                isNearMissRetry);

            await using var transaction = await _uow.BeginTransactionAsync(ct);
            try
            {
                replay = await FindExistingSubmissionAsync(
                    sessionId,
                    request.SubmissionId,
                    request.VocabularyId,
                    QuestionType.Speaking,
                    QuestionVariant.SpeakWord,
                    expectedAnswer: null,
                    ct);
                if (replay != null)
                {
                    await transaction.CommitAsync(ct);
                    LogSubmissionReplay(sessionId, request.VocabularyId, request.SubmissionId, QuestionType.Speaking);
                    return replay;
                }

                var session = await _uow.LearningSession
                    .GetExistingLearningSessionForUserAsync(userId, sessionId, ct)
                    ?? throw new UnauthorizedAccessException();
                if (session.IsCompleted)
                    throw new InvalidOperationException("Cannot submit an answer to a completed session.");

                var sessionVocab = await _uow.SessionVocabulary
                    .GetSessionVocabularyAsync(sessionId, request.VocabularyId, ct)
                    ?? throw new KeyNotFoundException();
                var vocab = GetPinnedVocabulary(sessionVocab)
                    ?? throw new KeyNotFoundException();
                if (sessionVocab.IsCompleted)
                    throw new InvalidOperationException("Vocabulary is already completed in this session.");

                var txFlowPolicy = _questionFlowResolver.Resolve(session.Type, session.FlowVersion);
                var txStep = txFlowPolicy.GetStep(sessionVocab.CurrentStageIndex, sessionVocab);
                if (txStep.QuestionType != QuestionType.Speaking)
                    throw new InvalidOperationException(
                        $"Question type mismatch. Expected {txStep.QuestionType}, received {QuestionType.Speaking}.");

                var allSessionVocabs = await _uow.SessionVocabulary
                    .GetSessionVocabulariesBySessionIdAsync(sessionId, ct);

                var response = await PersistAnswerOutcomeAsync(
                    userId,
                    sessionId,
                    session,
                    sessionVocab,
                    vocab,
                    allSessionVocabs,
                    txFlowPolicy,
                    txStep,
                    sessionVocab.CurrentStageIndex,
                    verdict,
                    isNearMissRetry,
                    isBonusChallenge: false,
                    request.SubmissionId,
                    QuestionType.Speaking,
                    txStep.Variant,
                    storedAnswerPayload,
                    targetWord,
                    request.ResponseTimeSeconds,
                    request.HintCount,
                    feedbackHint,
                    speakingScores,
                    ct);

                await transaction.CommitAsync(ct);
                return response;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                await transaction.RollbackAsync(ct);
                _uow.ClearTrackedChanges();

                replay = await FindExistingSubmissionAsync(
                    sessionId,
                    request.SubmissionId,
                    request.VocabularyId,
                    QuestionType.Speaking,
                    QuestionVariant.SpeakWord,
                    expectedAnswer: null,
                    ct);
                if (replay != null)
                    return replay;

                throw new InvalidOperationException(
                    "The question state changed while the answer was being submitted. Refresh and retry the current question.",
                    ex);
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(ct);
                _uow.ClearTrackedChanges();

                replay = await FindExistingSubmissionAsync(
                    sessionId,
                    request.SubmissionId,
                    request.VocabularyId,
                    QuestionType.Speaking,
                    QuestionVariant.SpeakWord,
                    expectedAnswer: null,
                    ct);
                if (replay != null)
                    return replay;

                throw;
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                _uow.ClearTrackedChanges();
                throw;
            }
        }

        private async Task<PronunciationAssessmentOutput> AssessSpeakingAudioAsync(
            byte[] audioBytes,
            string normalizedMime,
            string referenceText,
            string targetAccent,
            double durationMs,
            CancellationToken ct)
        {
            var provider = _pronunciationProvider
                ?? throw new PronunciationUnavailableException("Speaking assessment provider is unavailable.");

            if (provider.RequiresEgressGuard && _speechProviderGuard is not null)
            {
                var billableSeconds = Math.Max(1L, (long)Math.Ceiling(durationMs / 1000d));
                var admission = await _speechProviderGuard.TryAcquireAsync(
                    SpeechCapability.Pronunciation,
                    billableSeconds,
                    ct);
                if (!admission.Allowed)
                    throw new SpeechProviderPausedException(admission.FailureCode ?? "SPEECH_PROVIDER_PAUSED");
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(
                Math.Clamp(_pronunciationOptions?.ProviderTimeoutSeconds ?? 15, 1, 60)));

            PronunciationAssessmentOutput output;
            try
            {
                output = await provider.AssessAsync(
                    audioBytes,
                    normalizedMime,
                    referenceText,
                    targetAccent,
                    timeout.Token);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is not PronunciationUnavailableException and not SpeechProviderPausedException)
            {
                if (provider.RequiresEgressGuard)
                    _speechProviderGuard?.ReportFailure(SpeechCapability.Pronunciation);
                throw new PronunciationUnavailableException("Speaking assessment failed temporarily.", ex);
            }
            catch
            {
                if (provider.RequiresEgressGuard)
                    _speechProviderGuard?.ReportFailure(SpeechCapability.Pronunciation);
                throw;
            }

            if (PronunciationOutcomePolicy.HasBlockingAudioQualityFlag(output.QualityFlags))
            {
                if (provider.RequiresEgressGuard)
                    _speechProviderGuard?.ReportSuccess(SpeechCapability.Pronunciation);
                throw new PronunciationUnavailableException("Audio quality is insufficient for speaking assessment.");
            }

            var hasMismatch = output.QualityFlags.Contains(
                "RECOGNIZED_TEXT_MISMATCH",
                StringComparer.OrdinalIgnoreCase);
            if (!hasMismatch && output.Confidence < 0.60)
            {
                if (provider.RequiresEgressGuard)
                    _speechProviderGuard?.ReportSuccess(SpeechCapability.Pronunciation);
                throw new PronunciationUnavailableException("Speech recognition confidence was too low.");
            }

            if (provider.RequiresEgressGuard)
                _speechProviderGuard?.ReportSuccess(SpeechCapability.Pronunciation);

            return output;
        }

        private async Task<SubmitAnswerResponseDto> PersistAnswerOutcomeAsync(
            int userId,
            int sessionId,
            LearningSession session,
            SessionVocabulary sessionVocab,
            Vocabulary vocab,
            IEnumerable<SessionVocabulary> allSessionVocabs,
            IQuestionFlowPolicy flowPolicy,
            FlowStep flowStep,
            int previousStageIndex,
            AnswerVerdict verdict,
            bool isNearMissRetry,
            bool isBonusChallenge,
            Guid submissionId,
            QuestionType recordQuestionType,
            QuestionVariant? recordVariant,
            string storedAnswerText,
            string targetAnswer,
            double responseTimeSeconds,
            int hintCount,
            string? overrideFeedbackHint,
            SpeakingScoreSnapshot? speakingScores,
            CancellationToken ct)
        {
            var isCorrect = verdict.AcademicCorrect;

            // Đảm bảo UserVocabularyProgress tồn tại
            await EnsureUserVocabularyProgressAsync(userId, vocab.Id, ct);

            var progress = await _uow.UserVocabularyProgress
                .GetUserVocabularyProgressAsync(userId, vocab.Id, ct);

            if (progress != null && flowStep.CountsAsRecall && !isBonusChallenge)
            {
                if (QuestionFlowVersions.IsVersioned(session.FlowVersion))
                {
                    if (session.Type == SessionType.Learning)
                    {
                        progress.LearningPracticeAttemptCount++;
                        if (isCorrect)
                            progress.LearningPracticeSuccessCount++;
                    }
                    else if (flowStep.Phase == QuestionPhase.CorrectiveRecall)
                    {
                        progress.RemediationAttemptCount++;
                        if (isCorrect)
                            progress.RemediationSuccessCount++;
                    }
                }
                else
                {
                    // Preserve legacy metrics for sessions created before
                    // versioned learning and review outcomes.
                    progress.TotalAttempt++;
                    if (isCorrect)
                    {
                        progress.CorrectAttempt++;
                        progress.CorrectCount++;
                    }
                    else
                    {
                        progress.WrongCount++;
                    }
                }
            }

            if (isBonusChallenge)
            {
                // Bonus Challenge does not alter the learning flow stages
                sessionVocab.CurrentStageIndex = previousStageIndex;
                sessionVocab.IsCompleted = false;
            }
            else if (isNearMissRetry)
            {
                // Near-miss: keep current stage for immediate in-place retry
                sessionVocab.CurrentStageIndex = previousStageIndex;
                sessionVocab.IsCompleted = false;
            }
            else
            {
                var transition = flowPolicy is IAdaptiveFlowPolicy adaptivePolicy
                    ? adaptivePolicy.EvaluateAdaptive(
                        sessionVocab.CurrentStageIndex,
                        verdict,
                        responseTimeSeconds,
                        hintCount)
                    : flowPolicy.Evaluate(
                        sessionVocab.CurrentStageIndex,
                        isCorrect);
                sessionVocab.IsCompleted = transition.IsCompleted;
                sessionVocab.CurrentStageIndex = transition.IsCompleted
                    ? flowPolicy.TotalStages
                    : transition.NextStageIndex
                        ?? throw new InvalidOperationException(
                            "An incomplete flow transition must provide the next stage.");
            }

            PetEffectCompositionDto? runtimePetEffects = null;
            var appliedPetEffects = new List<AppliedLearningPetEffectDto>();
            double? bonusCatchRateAwarded = null;
            var isCatchRateUpdated = false;

            if (isBonusChallenge)
            {
                if (isCorrect)
                {
                    const double bonusBoost = 0.05;
                    session.CatchRate = Math.Min(1.0, (session.CatchRate ?? 0.0) + bonusBoost);
                    bonusCatchRateAwarded = bonusBoost;
                    isCatchRateUpdated = true;
                }
                // Academic Truth: Wrong answers on bonus challenges never penalize CatchRate
            }
            else if (!isCorrect && !isNearMissRetry)
            {
                var petEffectsExpired = IsPinnedPetEffectsExpired(session);
                runtimePetEffects = await ResolvePinnedLearningEffectsAsync(session, ct);
                var reducePenalty = !petEffectsExpired && (runtimePetEffects is null
                    ? session.PetReducePenalty
                    : GetEffectValue(
                        runtimePetEffects,
                        PetContextSnapshotPolicy.WrongAnswerPenaltyShield,
                        0m) >= 1m);
                var penaltyShield = runtimePetEffects?.Effects.SingleOrDefault(
                    effect => effect.EffectCode == PetContextSnapshotPolicy.WrongAnswerPenaltyShield &&
                              effect.Value >= 1m);
                if (penaltyShield is not null)
                    appliedPetEffects.Add(MapAppliedPetEffect(penaltyShield));
                if (session.CatchRate.HasValue && !reducePenalty)
                {
                    var penalty = await _sysConfig.GetValueAsync(
                        "CatchRateWrongPenalty",
                        0.05,
                        ct);
                    session.CatchRate = Math.Max(0, session.CatchRate.Value - penalty);
                    isCatchRateUpdated = true;
                }
            }

            sessionVocab.ConcurrencyToken = Guid.NewGuid();

            var answerRecord = await SaveAnswerRecordAsync(
                sessionId,
                vocab.Id,
                submissionId,
                recordQuestionType,
                recordVariant,
                storedAnswerText,
                responseTimeSeconds,
                hintCount,
                verdict,
                session.FlowVersion,
                isBonusChallenge ? QuestionPhase.BonusChallenge : flowStep.Phase,
                previousStageIndex,
                sessionVocab.CurrentStageIndex,
                sessionVocab.IsCompleted,
                session,
                appliedPetEffects,
                ct);
            answerRecord.CorrectAnswerSnapshot = targetAnswer;
            answerRecord.Variant = flowStep.Variant;

            var initialRecall = _initialRecallRecorder.Capture(
                session,
                sessionVocab,
                answerRecord,
                flowStep);

            await _uow.SessionVocabulary.UpdateSessionVocabularyAsync(sessionVocab, ct);
            if (isCatchRateUpdated)
                await _uow.LearningSession.UpdateLearningSessionAsync(session, ct);

            await _uow.SaveChangesAsync(ct);

            if (initialRecall != null)
            {
                var reviewOutcome = await _reviewOutcomeProcessor.ProcessAsync(
                    userId,
                    sessionVocab,
                    progress
                        ?? throw new InvalidOperationException(
                            "Review progress must exist before recording an outcome."),
                    initialRecall,
                    ct);

                await _uow.SaveChangesAsync(ct);
                await _activityLogService
                    .TrackVocabularyReviewedAsync(userId, vocab.Id, ct);

                _logger.LogInformation(
                    "Updated SRS from initial recall for User {UserId}, "
                    + "Vocab {VocabId}: Grade={Grade}, NextReview={NextReview}",
                    userId,
                    vocab.Id,
                    initialRecall.Grade,
                    reviewOutcome.SrsResult.NextReviewDate);
            }

            // Cập nhật SRS và lưu lịch sử ôn tập nếu là session ôn tập và từ đã hoàn thành
            if (session.Type == SessionType.Review
                && sessionVocab.IsCompleted
                && session.FlowVersion == QuestionFlowVersions.Legacy)
            {
                // Lấy tất cả các lần thử của từ này trong session
                var allAttempts = await _uow.AnswerRecord
                    .GetAllAnswerRecordAttemptsForVocabInSession(sessionId, vocab.Id, ct);

                int grade = CalculateSm2Grade(
                    isCorrect: sessionVocab.IsCompleted,
                    attemptCount: allAttempts.Count,
                    avgResponseTime: allAttempts.Average(a => a.ResponseTimeSeconds),
                    totalHints: allAttempts.Sum(a => a.HintCount),
                    requiredCorrectAnswers: flowPolicy.TotalStages
                );

                double accuracy =
                    allAttempts.Count(a => a.IsCorrect)
                    / (double)allAttempts.Count;

                await _dailyQuestService.UpdateQuestProgressAsync(
                    userId,
                    QuestType.Accuracy,
                    1,
                    accuracy,
                    ct);

                var srsResult = await _srsService.UpdateAfterReviewAsync(
                    userId,
                    vocab.Id,
                    grade,
                    ct);

                _logger.LogInformation(
                    "Updated SRS for User {UserId}, Vocab {VocabId}: Grade={Grade}, NextReview={NextReview}",
                    userId, vocab.Id, grade, srsResult.NextReviewDate);

                var reviewHistory = new VocabularyReviewHistory
                {
                    UserId = userId,
                    VocabularyId = sessionVocab.VocabularyId,
                    ReviewTime = _timeProvider.UtcNow,
                    IsCorrect = isCorrect,
                    ResponseTimeSeconds = answerRecord.ResponseTimeSeconds,
                    HintCount = answerRecord.HintCount,
                    Grade = grade,
                    SrsPolicyVersion = srsResult.PolicyVersion,
                    EaseFactorBefore = srsResult.OldEaseFactor,
                    EaseFactorAfter = srsResult.NewEaseFactor,
                    IntervalBefore = srsResult.OldInterval,
                    IntervalAfter = srsResult.NewInterval,
                    NextReviewBefore = srsResult.OldNextReviewDate,
                    NextReviewAfter = srsResult.NextReviewDate,
                    FsrsRating = srsResult.FsrsShadow?.Rating,
                    FsrsDifficultyBefore = srsResult.FsrsShadow?.DifficultyBefore,
                    FsrsDifficultyAfter = srsResult.FsrsShadow?.DifficultyAfter,
                    FsrsStabilityBefore = srsResult.FsrsShadow?.StabilityBefore,
                    FsrsStabilityAfter = srsResult.FsrsShadow?.StabilityAfter,
                    FsrsPredictedRetrievability = srsResult.FsrsShadow?.PredictedRetrievability,
                    FsrsScheduledIntervalDays = srsResult.FsrsShadow?.ScheduledIntervalDays,
                    FsrsParameterVersion = srsResult.FsrsShadow?.ParameterVersion,
                };

                await _uow.VocabularyReviewHistory.CreateReviewHistoryAsync(reviewHistory, ct);
                await _uow.SaveChangesAsync(ct);
                await _activityLogService.TrackVocabularyReviewedAsync(userId, vocab.Id, ct);
            }
            else if (session.Type == SessionType.Learning && sessionVocab.IsCompleted)
            {
                if (progress != null)
                {
                    progress.MemoryState = "Learning";
                    if (progress.FirstLearnedAt == null)
                    {
                        progress.FirstLearnedAt = _timeProvider.UtcNow;
                    }
                    await _uow.UserVocabularyProgress.UpdateSrsParametersAsync(progress, ct);
                    await _uow.SaveChangesAsync(ct);
                }
            }

            var effectiveSessionVocabs = allSessionVocabs
                .Where(sv => sv.VocabularyId != sessionVocab.VocabularyId)
                .Append(sessionVocab)
                .ToList();
            var progressSnapshot = ComputeSessionProgress(session, effectiveSessionVocabs);

            var feedbackHint = overrideFeedbackHint
                ?? (isBonusChallenge
                    ? (isCorrect
                        ? "Thử thách Pet thành công! +5% Tỷ lệ bắt Pet!"
                        : "Thử thách Pet chưa đạt, tiến độ học tập vẫn được giữ nguyên!")
                    : BuildFeedbackHint(verdict.Outcome, verdict.ConfusedWithWord));

            var response = new SubmitAnswerResponseDto
            {
                IsCorrect = isCorrect,
                CorrectAnswer = targetAnswer,
                Variant = flowStep.Variant,
                IsBonusChallenge = isBonusChallenge,
                BonusCatchRateAwarded = bonusCatchRateAwarded,
                AttemptNumber = answerRecord.AttemptCount,
                NewStageIndex = sessionVocab.CurrentStageIndex,
                IsVocabularyCompleted = sessionVocab.IsCompleted,
                CompletedVocabularies = progressSnapshot.CompletedVocabularies,
                TotalVocabularies = progressSnapshot.TotalVocabularies,
                CompletedStageSteps = progressSnapshot.CompletedStageSteps,
                TotalStageSteps = progressSnapshot.TotalStageSteps,
                ProgressPercent = progressSnapshot.ProgressPercent,
                CatchRate = session.CatchRate,
                AnswerOutcome = verdict.Outcome,
                FeedbackHint = feedbackHint,
                AllowImmediateRetry = isNearMissRetry,
                PronunciationScore = speakingScores?.PronunciationScore,
                AccuracyScore = speakingScores?.AccuracyScore,
                FluencyScore = speakingScores?.FluencyScore,
                CompletenessScore = speakingScores?.CompletenessScore,
                PetEffectBoundaryPolicyVersion = LearningPetEffectBoundaryPolicy.ContractVersion,
                PetEffectPolicyVersion = answerRecord.PetEffectPolicyVersion,
                PetEffectCompositionVersion = answerRecord.PetEffectCompositionVersion,
                AppliedPetEffects = appliedPetEffects
            };

            _logger.LogInformation(
                FlowTransitionEvent,
                "Question flow transition: SessionId={SessionId}, UserId={UserId}, "
                + "VocabularyId={VocabularyId}, SessionType={SessionType}, "
                + "FlowVersion={FlowVersion}, Phase={Phase}, FromStage={FromStage}, "
                + "ToStage={ToStage}, IsCorrect={IsCorrect}, IsCompleted={IsCompleted}, "
                + "IsRemediation={IsRemediation}",
                sessionId,
                userId,
                vocab.Id,
                session.Type,
                session.FlowVersion,
                flowStep.Phase,
                previousStageIndex,
                sessionVocab.CurrentStageIndex,
                isCorrect,
                sessionVocab.IsCompleted,
                flowStep.IsRemediation);

            if (initialRecall != null)
            {
                _logger.LogInformation(
                    InitialRecallEvent,
                    "Initial recall captured: SessionId={SessionId}, UserId={UserId}, "
                    + "VocabularyId={VocabularyId}, AnswerRecordId={AnswerRecordId}, "
                    + "FlowVersion={FlowVersion}, "
                    + "IsCorrect={IsCorrect}, Grade={Grade}, "
                    + "GradingPolicyVersion={GradingPolicyVersion}, "
                    + "GradeReason={GradeReason}, "
                    + "ResponseTimeSeconds={ResponseTimeSeconds}, HintCount={HintCount}",
                    sessionId,
                    userId,
                    vocab.Id,
                    initialRecall.AnswerRecord.Id,
                    session.FlowVersion,
                    initialRecall.IsCorrect,
                    initialRecall.Grade,
                    initialRecall.GradingPolicyVersion,
                    initialRecall.GradeReason,
                    initialRecall.AnswerRecord.ResponseTimeSeconds,
                    initialRecall.AnswerRecord.HintCount);
            }

            return response;
        }

        private void LogSubmissionReplay(
            int sessionId,
            int vocabularyId,
            Guid submissionId,
            QuestionType questionType)
        {
            _logger.LogInformation(
                SubmissionReplayEvent,
                "Answer submission replayed: SessionId={SessionId}, "
                + "VocabularyId={VocabularyId}, SubmissionId={SubmissionId}, "
                + "QuestionType={QuestionType}",
                sessionId,
                vocabularyId,
                submissionId,
                questionType);
        }

        private async Task<SubmitAnswerResponseDto?> FindExistingSubmissionAsync(
            int sessionId,
            Guid submissionId,
            int vocabularyId,
            QuestionType questionType,
            QuestionVariant? variant,
            string? expectedAnswer,
            CancellationToken ct)
        {
            var existingAnswer = await _uow.AnswerRecord
                .GetBySubmissionIdAsync(sessionId, submissionId, ct);

            if (existingAnswer == null)
                return null;

            if (existingAnswer.VocabularyId != vocabularyId
                || existingAnswer.QuestionType != questionType
                || (variant.HasValue && existingAnswer.Variant.HasValue && existingAnswer.Variant != variant)
                || (questionType != QuestionType.Speaking
                    && !string.Equals(existingAnswer.Answer, expectedAnswer, StringComparison.Ordinal)))
            {
                throw new InvalidOperationException(
                    "SubmissionId was already used for a different answer request.");
            }

            var session = await _uow.LearningSession.GetLearningSessionByIdAsync(sessionId, ct);
            var sessionVocabs = (await _uow.SessionVocabulary
                .GetSessionVocabulariesBySessionIdAsync(sessionId, ct))
                .ToList();
            var progressSnapshot = session is not null && sessionVocabs.Count > 0
                ? ComputeSessionProgress(session, sessionVocabs)
                : null;

            var speakingScores = questionType == QuestionType.Speaking
                ? SpeakingScoreSnapshot.TryParse(existingAnswer.Answer)
                : null;
            var isNearMissRetry = existingAnswer.Outcome == AnswerOutcome.NearMiss
                && existingAnswer.StageIndexBefore == existingAnswer.ResultingLevel;

            return new SubmitAnswerResponseDto
            {
                IsCorrect = existingAnswer.IsCorrect,
                CorrectAnswer = existingAnswer.CorrectAnswerSnapshot
                    ?? await GetLegacyReplayAnswerAsync(existingAnswer, ct),
                Variant = existingAnswer.Variant,
                IsBonusChallenge = existingAnswer.QuestionPhase == QuestionPhase.BonusChallenge,
                AttemptNumber = existingAnswer.AttemptCount,
                NewStageIndex = existingAnswer.ResultingLevel,
                IsVocabularyCompleted = existingAnswer.IsVocabularyCompleted,
                CompletedVocabularies = progressSnapshot?.CompletedVocabularies ?? 0,
                TotalVocabularies = progressSnapshot?.TotalVocabularies ?? 0,
                CompletedStageSteps = progressSnapshot?.CompletedStageSteps ?? 0,
                TotalStageSteps = progressSnapshot?.TotalStageSteps ?? 0,
                ProgressPercent = progressSnapshot?.ProgressPercent ?? 0,
                CatchRate = existingAnswer.CatchRateAfter,
                AnswerOutcome = existingAnswer.Outcome,
                FeedbackHint = questionType == QuestionType.Speaking
                    ? BuildSpeakingFeedbackHint(
                        existingAnswer.Outcome,
                        speakingScores?.PronunciationScore,
                        isNearMissRetry)
                    : BuildFeedbackHint(existingAnswer.Outcome, existingAnswer.ConfusedWithWord),
                AllowImmediateRetry = isNearMissRetry,
                PronunciationScore = speakingScores?.PronunciationScore,
                AccuracyScore = speakingScores?.AccuracyScore,
                FluencyScore = speakingScores?.FluencyScore,
                CompletenessScore = speakingScores?.CompletenessScore,
                PetEffectBoundaryPolicyVersion = existingAnswer.PetEffectBoundaryPolicyVersion
                    ?? LearningPetEffectBoundaryPolicy.ContractVersion,
                PetEffectPolicyVersion = existingAnswer.PetEffectPolicyVersion,
                PetEffectCompositionVersion = existingAnswer.PetEffectCompositionVersion,
                AppliedPetEffects = DeserializeAppliedPetEffects(existingAnswer.AppliedPetEffectsJson)
            };
        }

        private async Task<string> GetLegacyReplayAnswerAsync(AnswerRecord answer, CancellationToken ct)
        {
            var item = await _uow.SessionVocabulary.GetSessionVocabularyAsync(
                answer.LearningSessionId, answer.VocabularyId, ct);
            return (item is null ? answer.Vocabulary : GetPinnedVocabulary(item))?.Word ?? string.Empty;
        }

        // Helper: lấy catch rate theo rarity
        private static double GetPetCatchRate(PetRarity level)
        {
            return level switch
            {
                PetRarity.Common => 1.0,
                PetRarity.Uncommon => 0.8,
                PetRarity.Rare => 0.6,
                PetRarity.Epic => 0.4,
                PetRarity.Legendary => 0.2,
                _ => 1.0
            };
        }

        // Helper: tính grade SM-2 dựa trên số lần sai, độ chính xác, thời gian phản hồi trung bình và tổng số gợi ý đã dùng
        private static int CalculateSm2Grade(
            bool isCorrect,
            int attemptCount,
            double avgResponseTime,
            int totalHints,
            int requiredCorrectAnswers)
        {
            // Failed - grade 0 or 1
            if (!isCorrect)
            {
                return totalHints > 0 ? 1 : 0;
            }

            // Extra attempts beyond the configured flow length mean the user
            // answered incorrectly at least once during this review.
            int wrongAttempts = Math.Max(0, attemptCount - requiredCorrectAnswers);

            // Correct - calculate grade based on speed and mistakes
            // Handle invalid avgResponseTime
            if (double.IsNaN(avgResponseTime) || avgResponseTime < 0)
                avgResponseTime = 10; // Default to slow

            // Perfect recall: 0 wrong attempts, fast, no hints
            if (wrongAttempts == 0 && avgResponseTime <= 5 && totalHints == 0)
                return 5;

            // Easy recall: 0 wrong attempts, moderate speed
            if (wrongAttempts == 0 && avgResponseTime <= 10)
                return 4;

            // Good recall: 0 wrong attempts but slow/used hints, OR 1 wrong attempt
            if (wrongAttempts <= 1)
                return 3;

            // Hard recall: 2 wrong attempts
            if (wrongAttempts == 2)
                return 2;

            // Barely passed: 3+ wrong attempts
            return 1;
        }

        private static AnswerVerdict EvaluateAnswer(
            QuestionType questionType,
            string answer,
            string targetText,
            IReadOnlyList<string> sessionCandidates,
            QuestionVariant variant = QuestionVariant.WordFromMeaning) =>
            AnswerEvaluator.Evaluate(questionType, answer, targetText, sessionCandidates, variant);

        private static int CountTrailingNearMissAtStage(
            IReadOnlyList<AnswerRecord> attempts,
            int stageIndex)
        {
            var count = 0;
            for (var i = attempts.Count - 1; i >= 0; i--)
            {
                var attempt = attempts[i];
                if (attempt.StageIndexBefore != stageIndex || attempt.Outcome != AnswerOutcome.NearMiss)
                    break;
                count++;
            }
            return count;
        }

        private static string? BuildSpeakingFeedbackHint(
            AnswerOutcome? outcome,
            double? score,
            bool isNearMissRetry)
        {
            var rounded = score.HasValue ? $"{Math.Round(score.Value)}/100" : null;
            return outcome switch
            {
                AnswerOutcome.Correct => rounded is null ? "Phát âm chuẩn!" : $"Phát âm đạt {rounded}!",
                AnswerOutcome.NearMiss when isNearMissRetry => rounded is null
                    ? "Phát âm gần đạt. Hãy nói rõ hơn và thử lại ngay!"
                    : $"Phát âm gần đạt ({rounded}). Hãy nói rõ hơn và thử lại ngay!",
                AnswerOutcome.NearMiss => rounded is null
                    ? "Phát âm gần đạt (tính Soft Lapse). Hãy nghe mẫu lại và củng cố nhé!"
                    : $"Phát âm gần đạt ({rounded}). Hãy nghe mẫu lại và củng cố nhé!",
                AnswerOutcome.Forgotten => rounded is null
                    ? "Phát âm chưa đạt. Hãy nghe mẫu lại và củng cố nhé!"
                    : $"Điểm phát âm: {rounded}. Hãy nghe mẫu lại và củng cố nhé!",
                _ => null
            };
        }

        private static string? BuildFeedbackHint(AnswerOutcome? outcome, string? confusedWithWord) => outcome switch
        {
            AnswerOutcome.NearMiss => "Gần đúng rồi! Hãy kiểm tra lại chính tả.",
            AnswerOutcome.WrongWord when !string.IsNullOrWhiteSpace(confusedWithWord) =>
                $"Bạn đang nhầm với từ '{confusedWithWord}'!",
            _ => null
        };

        // Helper: kiểm tra câu trả lời đúng sai dựa trên loại câu hỏi
        private static bool CheckAnswer(
            QuestionType questionType,
            string answer,
            Vocabulary vocab)
        {
            return questionType switch
            {
                QuestionType.FillInBlank or
                QuestionType.MultipleChoice or
                QuestionType.Listening =>
                    string.Equals(
                        NormalizeAnswer(answer),
                        NormalizeAnswer(vocab.Word),
                        StringComparison.OrdinalIgnoreCase),

                QuestionType.Flashcard => true,
                _ => false
            };
        }

        private static string NormalizeAnswer(string? value)
        {
            var normalized = (value ?? string.Empty)
                .Normalize(System.Text.NormalizationForm.FormKC);
            return string.Join(
                ' ',
                normalized.Split(
                    (char[]?)null,
                    StringSplitOptions.RemoveEmptyEntries));
        }

        // Helper: đảm bảo UserVocabularyProgress tồn tại cho user và vocab
        private async Task EnsureUserVocabularyProgressAsync(
            int userId,
            int vocabId,
            CancellationToken ct)
        {
            var progress = await _uow.UserVocabularyProgress
                .GetUserVocabularyProgressAsync(userId, vocabId, ct);

            if (progress != null) return;

            var defaultEaseFactor = await _sysConfig.GetValueAsync(
                SrsAlgorithmSettings.DefaultEaseFactorKey,
                SrsAlgorithmSettings.Default.DefaultEaseFactor,
                ct);
            var firstIntervalDays = await _sysConfig.GetValueAsync(
                SrsAlgorithmSettings.FirstIntervalKey,
                SrsAlgorithmSettings.Default.FirstIntervalDays,
                ct);
            progress = new UserVocabularyProgress
            {
                UserId = userId,
                VocabularyId = vocabId,
                EasinessFactor = defaultEaseFactor,
                Interval = firstIntervalDays,
                Repetition = 0,
                NextReviewTime = _timeProvider.UtcNow.AddDays(
                    firstIntervalDays)
            };

            await _uow.UserVocabularyProgress
                .CreateUserVocabularyProgressAsync(progress, ct);
        }

        // Helper: lưu AnswerRecord cho câu trả lời
        private async Task<AnswerRecord> SaveAnswerRecordAsync(
            int sessionId,
            int vocabId,
            Guid submissionId,
            QuestionType questionType,
            QuestionVariant? variant,
            string answer,
            double responseTimeSeconds,
            int hintCount,
            AnswerVerdict verdict,
            int flowVersion,
            QuestionPhase questionPhase,
            int stageIndexBefore,
            int resultingLevel,
            bool isVocabularyCompleted,
            LearningSession session,
            IReadOnlyList<AppliedLearningPetEffectDto> appliedPetEffects,
            CancellationToken ct)
        {
            var attempt = await _uow.AnswerRecord
                .GetAttemptCountAsync(sessionId, vocabId, questionType, ct);

            var record = new AnswerRecord
            {
                SubmissionId = submissionId,
                LearningSessionId = sessionId,
                VocabularyId = vocabId,
                QuestionType = questionType,
                QuestionPhase = questionPhase,
                FlowVersion = flowVersion,
                StageIndexBefore = stageIndexBefore,
                Answer = answer,
                AttemptCount = attempt + 1,
                IsCorrect = verdict.AcademicCorrect,
                Outcome = verdict.Outcome,
                LevenshteinDistance = verdict.LevenshteinDistance,
                ConfusedWithWord = verdict.ConfusedWithWord,
                Variant = variant,
                ResultingLevel = resultingLevel,
                IsVocabularyCompleted = isVocabularyCompleted,
                HintCount = hintCount,
                ResponseTimeSeconds = responseTimeSeconds,
                CatchRateAfter = session.CatchRate,
                PetEffectBoundaryPolicyVersion = LearningPetEffectBoundaryPolicy.ContractVersion,
                PetEffectPolicyVersion = session.PetEffectPolicyVersion,
                PetEffectCompositionVersion = session.PetEffectCompositionVersion,
                AppliedPetEffectsJson = JsonSerializer.Serialize(appliedPetEffects),
                CreatedAt = _timeProvider.UtcNow
            };

            await _uow.AnswerRecord.CreateAnswerRecordAsync(record, ct);
            return record;
        }

        private static AppliedLearningPetEffectDto MapAppliedPetEffect(ComposedPetEffectDto effect) => new()
        {
            EffectCode = effect.EffectCode,
            Category = LearningPetEffectBoundaryPolicy.CategoryFor(effect.EffectCode),
            Value = effect.Value,
            ApplicationOrder = effect.ApplicationOrder
        };

        private static IReadOnlyList<AppliedLearningPetEffectDto> DeserializeAppliedPetEffects(string? json) =>
            string.IsNullOrWhiteSpace(json)
                ? []
                : JsonSerializer.Deserialize<List<AppliedLearningPetEffectDto>>(json) ?? [];

    }
}
