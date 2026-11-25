using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using System;
using System.Text.Json;
using System.Data;
using WordSoul.Application.Common;
using WordSoul.Application.DTOs.AnswerRecord;
using WordSoul.Application.DTOs.LearningSession;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.DTOs.QuizQuestion;
using WordSoul.Application.DTOs.SRS;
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
            IReviewOutcomeProcessor reviewOutcomeProcessor)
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

            var petCatchRate = GetPetCatchRate(rewardSelection.Pet.Rarity);

            return await CreateSessionAsync(
                userId, setId, SessionType.Learning, vocabularies,
                rewardSelection.Pet.Id, petCatchRate, rewardSelection, ct);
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

            var dueDtos = await _srsService.GetDueVocabulariesAsync(userId, wordCount, ct);

            if (!dueDtos.Any())
            {
                _logger.LogInformation("No due vocabularies for user {UserId}", userId);
                throw new InvalidOperationException("No vocabularies due for review");
            }

            // Lấy Vocabulary entities từ DB
            var vocabIds = dueDtos.Select(d => d.VocabularyId).ToList();

            var vocabularies = await _uow.Vocabulary
                .GetVocabulariesByIdsAsync(vocabIds, ct);

            return await CreateSessionAsync(userId, null, SessionType.Review, vocabularies, null, null, null, ct);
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

        private LearningSessionDto BuildSessionDto(
            LearningSession session,
            IReadOnlyCollection<SessionVocabulary> sessionVocabs,
            int currentCorrectAnswered)
        {
            var progress = ComputeSessionProgress(session, sessionVocabs);
            return new LearningSessionDto
            {
                Id = session.Id,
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

            return BuildSessionDto(
                existingSession,
                existingSession.SessionVocabularies,
                correctAnswerNumber);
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
            CancellationToken ct)
        {
            var petBuff = await _petBuffService.GetActivePetBuffAsync(userId, ct);
            var contextCreatedAtUtc = _timeProvider.UtcNow;
            var contextExpiresAtUtc = contextCreatedAtUtc.AddHours(1);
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
                    ? QuestionFlowVersions.Adaptive
                    : QuestionFlowVersions.Current,
                StartTime = contextCreatedAtUtc,
                EndTime = contextExpiresAtUtc,
                IsCompleted = false,
                SessionVocabularies = vocabularies.Select((v, index) => new SessionVocabulary
                {
                    VocabularyId = v.Id,
                    Order = index + 1,
                    CurrentStageIndex = 0,
                    IsCompleted = false,
                    ContentSnapshotJson = CreateContentSnapshot(v).Serialize(),
                    ContentRevisionDigest = CreateContentSnapshot(v).Digest()
                }).ToList(),
                PetId = petId,
                BuffPetId = petBuff?.PetId,
                CatchRate = catchRate,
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
                PetEffectValidUntilUtc = petBuff is null ? null : contextExpiresAtUtc,

            };

            session.CatchRate += session.PetCatchBonus;

            var savedSession = await _uow.LearningSession.CreateLearningSessionAsync(session, ct);
            await _uow.SaveChangesAsync(ct);

            await _activityLogService.TrackStartLearningSessionAsync(userId, savedSession.Id, ct);

            return BuildSessionDto(savedSession, savedSession.SessionVocabularies, currentCorrectAnswered: 0);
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

            return BuildSessionDto(session, sessionVocabs, correctAnswerNumber);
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

            return await GetSessionQuestionsCoreAsync(session, isListeningMuted, ct);
        }

        public async Task<ListeningModeResponseDto> SetListeningModeAsync(
            int userId,
            int sessionId,
            bool isMuted,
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
                throw new InvalidOperationException("Cannot update listening mode for a completed session.");

            DateTime? mutedUntilUtc = null;
            if (isMuted)
            {
                var cooldownMinutes = Math.Clamp(
                    await _sysConfig.GetValueAsync("ListeningMuteCooldownMinutes", 30, ct),
                    1,
                    1440);
                mutedUntilUtc = _timeProvider.UtcNow.AddMinutes(cooldownMinutes);
            }

            await _uow.User.UpdateListeningMutedUntilAsync(userId, mutedUntilUtc, ct);
            await _uow.SaveChangesAsync(ct);

            var questions = (await GetSessionQuestionsCoreAsync(session, isMuted, ct)).ToList();

            return new ListeningModeResponseDto
            {
                IsListeningMuted = isMuted,
                ListeningMutedUntilUtc = mutedUntilUtc,
                Questions = questions
            };
        }

        private async Task<IReadOnlyList<QuizQuestionDto>> GetSessionQuestionsCoreAsync(
            LearningSession session,
            bool isListeningMuted,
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

                var baseStep = flowPolicy.GetStep(sv.CurrentStageIndex);
                var flowStep = ResolveEffectiveFlowStep(baseStep, isListeningMuted);
                questions.Add(CreateQuizQuestionDto(
                    vocab,
                    flowStep,
                    allWords,
                    allMeanings,
                    flowStep.IsRemediation));
            }

                        // Lấy lịch sử AnswerRecord trong session để nhận diện các từ vừa bị trả lời sai
            var sessionAnswerRecords = await _uow.AnswerRecord
                .GetAnswerRecordsForSessionAsync(session.Id, ct);

            var recentlyFailedVocabIds = sessionAnswerRecords
                .GroupBy(ar => ar.VocabularyId)
                .Where(g =>
                {
                    var latest = g.OrderByDescending(ar => ar.CreatedAt).First();
                    return !latest.IsCorrect
                        || latest.Outcome == AnswerOutcome.Forgotten
                        || latest.Outcome == AnswerOutcome.WrongWord;
                })
                .Select(g => g.Key)
                .ToHashSet();

            // Sắp xếp câu hỏi ban đầu theo Order của SessionVocabulary
            var orderedByOrder = questions
                .OrderBy(q => sessionVocabs.First(sv => sv.VocabularyId == q.VocabularyId).Order)
                .ToList();

            // Áp dụng Spacing Effect (Expanding Retry) & Interleaving Effect
            return QuestionInterleaver.Interleave(orderedByOrder, recentlyFailedVocabIds);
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
            bool isRetry)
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
                    // ── Inverted MCQ: xem Word tiếng Anh → chọn Meaning tiếng Việt ──
                    questionPrompt = word;
                    var correctMeaning = vocab.Meaning ?? string.Empty;
                    var distractors = allMeanings
                        .Where(m => !string.Equals(m, correctMeaning, StringComparison.OrdinalIgnoreCase))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(_ => Guid.NewGuid())
                        .Take(3)
                        .ToList();

                    while (distractors.Count < 3)
                        distractors.Add("—");

                    options = distractors.Append(correctMeaning).OrderBy(_ => Guid.NewGuid()).ToList();
                    hintOptionsToEliminate = distractors
                        .Where(option => allMeanings.Contains(option, StringComparer.OrdinalIgnoreCase))
                        .Take(2)
                        .ToList();
                }
                else
                {
                    // ── Standard MCQ: xem Meaning tiếng Việt → chọn Word tiếng Anh ──
                    questionPrompt = vocab.Meaning;
                    var distractors = allWords
                        .Where(w => !string.Equals(w, word, StringComparison.OrdinalIgnoreCase))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(_ => Guid.NewGuid())
                        .Take(3)
                        .ToList();

                    while (distractors.Count < 3)
                        distractors.Add("—");

                    options = distractors.Append(word).OrderBy(_ => Guid.NewGuid()).ToList();
                    hintOptionsToEliminate = distractors
                        .Where(option => allWords.Contains(option, StringComparer.OrdinalIgnoreCase))
                        .Take(2)
                        .ToList();
                }
            }
            else if (type == QuestionType.FillInBlank)
            {
                if (!string.IsNullOrWhiteSpace(vocab.Description) &&
                    vocab.Description.Contains(word, StringComparison.OrdinalIgnoreCase))
                {
                    questionPrompt = BuildContextSentence(vocab.Description, word);
                }
            }

            var revealsAnswer = flowStep.RevealsAnswer;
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
                Word = revealsAnswer ? word : null,
                Meaning = vocab.Meaning,
                Pronunciation = revealsAnswer ? vocab.Pronunciation : null,
                PronunciationUrl =
                    type == QuestionType.Listening || revealsAnswer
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

        private async Task<PetEffectCompositionDto?> ResolvePinnedLearningEffectsAsync(
            LearningSession session,
            CancellationToken ct)
        {
            if (session.BuffPetId is not { } petId ||
                session.PetEffectPolicyVersion is not { } policyVersion ||
                !policyVersion.StartsWith("PET-EFFECTS-", StringComparison.Ordinal))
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

        private static bool IsListeningCooldownActive(User? user, DateTime utcNow) =>
            user?.ListeningMutedUntilUtc is DateTime mutedUntil && mutedUntil > utcNow;

        private static bool IsListeningCooldownOrGraceActive(User? user, DateTime utcNow) =>
            user?.ListeningMutedUntilUtc is DateTime mutedUntil &&
            mutedUntil.AddMinutes(5) > utcNow;

        private static FlowStep ResolveEffectiveFlowStep(
            FlowStep baseStep,
            bool useAudioFallback) =>
            useAudioFallback && baseStep.QuestionType == QuestionType.Listening
                ? baseStep with
                {
                    QuestionType = QuestionType.FillInBlank,
                    Variant = QuestionVariant.RecallFromMeaning
                }
                : baseStep;

        private static FlowStep ResolveEffectiveSubmitStep(
            FlowStep baseStep,
            SubmitAnswerRequestDto request,
            User? user,
            DateTime utcNow)
        {
            var canUseFallback = baseStep.QuestionType == QuestionType.Listening
                && request.QuestionType == QuestionType.FillInBlank
                && request.Variant == QuestionVariant.RecallFromMeaning
                && IsListeningCooldownOrGraceActive(user, utcNow);

            return ResolveEffectiveFlowStep(baseStep, canUseFallback);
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
                ? await _sysConfig.GetValueAsync("XpRewardNewSession", 20, ct)
                : await _sysConfig.GetValueAsync("XpRewardReviewSession", 100, ct);
            var runtimePetEffects = await ResolvePinnedLearningEffectsAsync(session, ct);
            var runtimeXpMultiplier = runtimePetEffects is null
                ? (decimal)session.PetXpMultiplier
                : GetEffectValue(
                    runtimePetEffects,
                    PetContextSnapshotPolicy.LearningXpMultiplier,
                    1m);
            var runtimeCatchBonus = runtimePetEffects is null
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

                    var vocabularies = await _uow.SetVocabulary.GetUnlearnedVocabulariesFromSetAsync(userId, session.VocabularySetId.Value, 1, ct);
                    if (!vocabularies.Any()) userVocabularySet.IsCompleted = true;

                    await _uow.UserVocabularySet.UpdateUserVocabularySetAsync(userVocabularySet, ct);
                }
            }

            // Pet reward logic
            if (rewardsAllowed && sessionType == SessionType.Learning && session.PetId.HasValue && session.CatchRate.HasValue)
            {
                if (!session.VocabularySetId.HasValue) throw new InvalidOperationException("VocabularySetId is required for learning session");

                petGrantResult = await _userOwnedPetService.GrantPetAsync(
                    userId,
                    session.PetId.Value,
                    Math.Max(
                        0,
                        session.CatchRate.Value - session.PetCatchBonus + (double)runtimeCatchBonus),
                    "M03",
                    $"learning-session:{session.Id}",
                    ct);
                isPetRewardGranted = petGrantResult.IsSuccess;
                isPetAlreadyOwned = petGrantResult.AlreadyOwned;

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
                }
            }

            // Update user XP/AP
            var user = await _uow.User.GetUserByIdAsync(userId, ct);
            if (user == null) throw new InvalidOperationException("User not found");

            if (rewardsAllowed)
                await _uow.User.UpdateUserXPAndAPAsync(userId, xpEarned, apEarned, ct);

            // Upgrade active pet (if any)
            var activePet = await _uow.UserOwnedPet.GetActiveOwnedPetByUserIdAsync(userId, ct);
            var petUpgraded = new UpgradePetDto();
            if (rewardsAllowed && activePet != null)
            {
                petUpgraded = await _userOwnedPetService.AwardPetExperienceAsync(
                    userId,
                    activePet.Id,
                    100,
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
                SessionId = session.Id, UserId = userId, SessionType = sessionType,
                OccurredAtUtc = session.EndTime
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

            var replay = await FindExistingSubmissionAsync(sessionId, request, ct);
            if (replay != null)
            {
                LogSubmissionReplay(sessionId, request);
                return replay;
            }

            await using var transaction = await _uow.BeginTransactionAsync(ct);
            try
            {
                replay = await FindExistingSubmissionAsync(sessionId, request, ct);
                if (replay != null)
                {
                    await transaction.CommitAsync(ct);
                    LogSubmissionReplay(sessionId, request);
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
                    sessionVocab.CurrentStageIndex);
                var user = _uow.User is null
                    ? null
                    : await _uow.User.GetUserByIdAsync(userId, ct);
                var flowStep = ResolveEffectiveSubmitStep(
                    baseStep,
                    request,
                    user,
                    _timeProvider.UtcNow);
                var previousStageIndex = sessionVocab.CurrentStageIndex;
                var expectedQuestionType = flowStep.QuestionType;
                if (request.QuestionType != expectedQuestionType)
                    throw new InvalidOperationException(
                        $"Question type mismatch. Expected {expectedQuestionType}, received {request.QuestionType}.");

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
                var isCorrect = verdict.AcademicCorrect;

                // Đảm bảo UserVocabularyProgress tồn tại
                await EnsureUserVocabularyProgressAsync(userId, vocab.Id, ct);

                var progress = await _uow.UserVocabularyProgress
                .GetUserVocabularyProgressAsync(userId, vocab.Id, ct);

                if (progress != null && flowStep.CountsAsRecall && !request.IsBonusChallenge)
                {
                    if (session.FlowVersion == QuestionFlowVersions.Current || session.FlowVersion == QuestionFlowVersions.Adaptive)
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

                // Lưu AnswerRecord
                // Cập nhật SessionVocabulary
                var isNearMissRetry = verdict.Outcome == AnswerOutcome.NearMiss &&
                    (session.Type == SessionType.Learning || flowStep.IsRemediation);

                if (request.IsBonusChallenge)
                {
                    // Bonus Challenge does not alter the learning flow stages
                    sessionVocab.CurrentStageIndex = previousStageIndex;
                    sessionVocab.IsCompleted = false;
                }
                else if (isNearMissRetry)
                {
                    // Near-miss (minor typo): keep current stage for immediate in-place retry
                    sessionVocab.CurrentStageIndex = previousStageIndex;
                    sessionVocab.IsCompleted = false;
                }
                else
                {
                    var transition = flowPolicy is IAdaptiveFlowPolicy adaptivePolicy
                        ? adaptivePolicy.EvaluateAdaptive(
                            sessionVocab.CurrentStageIndex,
                            verdict,
                            request.ResponseTimeSeconds,
                            request.HintCount)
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

                if (request.IsBonusChallenge)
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
                    runtimePetEffects = await ResolvePinnedLearningEffectsAsync(session, ct);
                    var reducePenalty = runtimePetEffects is null
                        ? session.PetReducePenalty
                        : GetEffectValue(
                            runtimePetEffects,
                            PetContextSnapshotPolicy.WrongAnswerPenaltyShield,
                            0m) >= 1m;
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
                    request,
                    verdict,
                    session.FlowVersion,
                    request.IsBonusChallenge ? QuestionPhase.BonusChallenge : flowStep.Phase,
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

                ReviewOutcomeResult? reviewOutcome = null;
                if (initialRecall != null)
                {
                    reviewOutcome = await _reviewOutcomeProcessor.ProcessAsync(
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

                    // Tính toán grade SM-2
                    // Legacy sessions retain the previous aggregate grading behavior.
                    int grade = CalculateSm2Grade(
                        isCorrect: sessionVocab.IsCompleted,
                        attemptCount: allAttempts.Count,
                        avgResponseTime: allAttempts.Average(a => a.ResponseTimeSeconds),
                        totalHints: allAttempts.Sum(a => a.HintCount),
                        requiredCorrectAnswers: flowPolicy.TotalStages
                    );

                    //cần xem lại phần tính accuracy, có thể chỉ tính cho lần thử cuối cùng hoặc tính theo công thức khác để phản ánh đúng hơn mức độ ghi nhớ của người dùng
                    double accuracy =
                        allAttempts.Count(a => a.IsCorrect)
                        / (double)allAttempts.Count;

                    await _dailyQuestService.UpdateQuestProgressAsync(
                        userId,
                        QuestType.Accuracy,
                        1,
                        accuracy,
                        ct);

                    // Cập nhật SRS
                    var srsResult = await _srsService.UpdateAfterReviewAsync(
                        userId,
                        vocab.Id,
                        grade,
                        ct);

                    _logger.LogInformation(
                        "Updated SRS for User {UserId}, Vocab {VocabId}: Grade={Grade}, NextReview={NextReview}",
                        userId, vocab.Id, grade, srsResult.NextReviewDate);


                    // Lưu lịch sử ôn tập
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

                var feedbackHint = request.IsBonusChallenge
                    ? (isCorrect
                        ? "Thử thách Pet thành công! +5% Tỷ lệ bắt Pet!"
                        : "Thử thách Pet chưa đạt, tiến độ học tập vẫn được giữ nguyên!")
                    : BuildFeedbackHint(verdict.Outcome, verdict.ConfusedWithWord);
                var response = new SubmitAnswerResponseDto
                {
                    IsCorrect = isCorrect,
                    CorrectAnswer = targetAnswer,
                    Variant = flowStep.Variant,
                    IsBonusChallenge = request.IsBonusChallenge,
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
                    PetEffectBoundaryPolicyVersion = LearningPetEffectBoundaryPolicy.ContractVersion,
                    PetEffectPolicyVersion = answerRecord.PetEffectPolicyVersion,
                    PetEffectCompositionVersion = answerRecord.PetEffectCompositionVersion,
                    AppliedPetEffects = appliedPetEffects
                };

                await transaction.CommitAsync(ct);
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
            catch (DbUpdateConcurrencyException ex)
            {
                await transaction.RollbackAsync(ct);
                _uow.ClearTrackedChanges();

                replay = await FindExistingSubmissionAsync(sessionId, request, ct);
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

                replay = await FindExistingSubmissionAsync(sessionId, request, ct);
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

        private void LogSubmissionReplay(
            int sessionId,
            SubmitAnswerRequestDto request)
        {
            _logger.LogInformation(
                SubmissionReplayEvent,
                "Answer submission replayed: SessionId={SessionId}, "
                + "VocabularyId={VocabularyId}, SubmissionId={SubmissionId}, "
                + "QuestionType={QuestionType}",
                sessionId,
                request.VocabularyId,
                request.SubmissionId,
                request.QuestionType);
        }

        private async Task<SubmitAnswerResponseDto?> FindExistingSubmissionAsync(
            int sessionId,
            SubmitAnswerRequestDto request,
            CancellationToken ct)
        {
            var existingAnswer = await _uow.AnswerRecord
                .GetBySubmissionIdAsync(sessionId, request.SubmissionId, ct);

            if (existingAnswer == null)
                return null;

            if (existingAnswer.VocabularyId != request.VocabularyId
                || existingAnswer.QuestionType != request.QuestionType
                || (request.Variant.HasValue && existingAnswer.Variant.HasValue && existingAnswer.Variant != request.Variant)
                || !string.Equals(
                    existingAnswer.Answer,
                    request.Answer,
                    StringComparison.Ordinal))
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
                FeedbackHint = BuildFeedbackHint(existingAnswer.Outcome, existingAnswer.ConfusedWithWord),
                AllowImmediateRetry = existingAnswer.Outcome == AnswerOutcome.NearMiss,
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
            SubmitAnswerRequestDto request,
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
                .GetAttemptCountAsync(sessionId, vocabId, request.QuestionType, ct);

            var record = new AnswerRecord
            {
                SubmissionId = request.SubmissionId,
                LearningSessionId = sessionId,
                VocabularyId = vocabId,
                QuestionType = request.QuestionType,
                QuestionPhase = questionPhase,
                FlowVersion = flowVersion,
                StageIndexBefore = stageIndexBefore,
                Answer = request.Answer,
                AttemptCount = attempt + 1,
                IsCorrect = verdict.AcademicCorrect,
                Outcome = verdict.Outcome,
                LevenshteinDistance = verdict.LevenshteinDistance,
                ConfusedWithWord = verdict.ConfusedWithWord,
                Variant = request.Variant,
                ResultingLevel = resultingLevel,
                IsVocabularyCompleted = isVocabularyCompleted,
                HintCount = request.HintCount,
                ResponseTimeSeconds = request.ResponseTimeSeconds,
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
