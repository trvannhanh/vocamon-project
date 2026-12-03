using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Buffers.Binary;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.AnswerRecord;
using WordSoul.Application.DTOs.LearningSession;
using WordSoul.Application.DTOs.SRS;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Learning.InitialRecall;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Application.Learning.ReviewOutcome;
using WordSoul.Application.Services;
using WordSoul.Application.Services.SRS;
using WordSoul.Application.Models;
using Microsoft.Extensions.Caching.Memory;
using WordSoul.Infrastructure.ExternalServices;
using WordSoul.Infrastructure.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.IntegrationTests.Fakes;

namespace WordSoul.IntegrationTests.Services
{
    [Trait("Suite", "M04CrossFunctional")]
    [Trait("Suite", "M03CrossFunctional")]
    public class LearningSessionServiceTests : IntegrationTestBase
    {
        private readonly LearningSessionService _service;
        private readonly FakeTimeProvider _timeProvider;

        public LearningSessionServiceTests()
        {
            _timeProvider = new FakeTimeProvider
            {
                UtcNow = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            _service = CreateService();
        }

        private LearningSessionService CreateService(ISetRewardPetService? rewardService = null,
            bool durableActivity = false, ISystemConfigurationService? config = null,
            IPronunciationAssessmentProvider? pronunciationProvider = null,
            IOptions<PronunciationOptions>? pronunciationOptions = null,
            IUserOwnedPetService? userOwnedPetService = null)
        {

            var srsService = new SRSService(
                _unitOfWork,
                _srsAlgorithm,
                NullLogger<SRSService>.Instance,
                _timeProvider,
                new FakeSrsAlgorithmSettingsProvider(),
                fsrsAlgorithm: new FsrsAlgorithm()
            );

            return new LearningSessionService(
                _unitOfWork,
                NullLogger<LearningSessionService>.Instance,
                userOwnedPetService ?? new FakeUserOwnedPetService(),
                new FakeUserVocabularyProgressService(),
                durableActivity
                    ? new ActivityLogService(_unitOfWork, new MemoryCache(new MemoryCacheOptions()), NullLogger<ActivityLogService>.Instance)
                    : new FakeActivityLogService(),
                rewardService ?? new FakeSetRewardPetService(),
                srsService,
                new FakeDailyQuestService(),
                new FakePetBuffService(),
                new PetEffectCatalogService(_unitOfWork, _timeProvider),
                _timeProvider,
                new FakeGymLeaderService(),
                config ?? new FakeSystemConfigurationService(),
                CreateQuestionFlowResolver(),
                CreateInitialRecallRecorder(),
                new ReviewOutcomeProcessor(
                    _unitOfWork,
                    srsService,
                    new FakeDailyQuestService(),
                    _timeProvider),
                pronunciationProvider,
                new NoOpSpeechProviderGuard(),
                pronunciationOptions
            );
        }

        [Fact]
        [Trait("Suite", "M02CrossFunctional")]
        public async Task CreateLearning_RealRepository_PinsEffectiveContentAndSetOrder()
        {
            var user = await _dataBuilder.CreateUserAsync("snapshot_learner");
            var apple = await _dataBuilder.CreateVocabularyAsync("apple", "canonical apple");
            var pear = await _dataBuilder.CreateVocabularyAsync("pear", "canonical pear");
            var set = new VocabularySet { Title = "snapshot set" };
            var pet = new Pet { Name = "snapshot pet" };
            _context.AddRange(set, pet);
            await _context.SaveChangesAsync();
            _context.AddRange(
                new UserVocabularySet { UserId = user.Id, VocabularySetId = set.Id },
                new SetVocabulary { VocabularySetId = set.Id, VocabularyId = apple.Id, Order = 2 },
                new SetVocabulary { VocabularySetId = set.Id, VocabularyId = pear.Id, Order = 1,
                    OverrideMeaning = "set pear", OverrideExampleSentence = "A pear grows here.",
                    OverridePronunciation = "/set/", OverrideDescription = "set description" });
            await _context.SaveChangesAsync();
            var service = CreateService(new FakeSetRewardPetService(pet));

            var created = await service.CreateLearningSessionAsync(user.Id, set.Id);
            _context.ChangeTracker.Clear();
            var current = await _context.Vocabularies.SingleAsync(v => v.Id == pear.Id);
            current.Word = "edited";
            current.Meaning = "edited meaning";
            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();

            var questions = (await service.GetSessionQuestionsAsync(user.Id, created.Id)).ToList();
            questions.Select(q => q.VocabularyId).Should().Equal(pear.Id, apple.Id);
            questions[0].QuestionType.Should().Be(QuestionType.MultipleChoice);
            questions[0].Word.Should().BeNull();
            questions[0].Meaning.Should().Be("set pear");
            questions[0].Options.Should().Contain("pear");
            questions[0].Options.Should().NotContain("edited");

            var answer = await service.SubmitAnswerAsync(user.Id, created.Id, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = pear.Id,
                QuestionType = QuestionType.MultipleChoice,
                Variant = QuestionVariant.WordFromMeaning,
                Answer = "pear",
                ResponseTimeSeconds = 2.0,
                HintCount = 0
            });
            answer.IsCorrect.Should().BeTrue();
            answer.CorrectAnswer.Should().Be("pear");
            answer.NewStageIndex.Should().Be(4);
            var item = await _context.SessionVocabularies.SingleAsync(
                v => v.LearningSessionId == created.Id && v.VocabularyId == pear.Id);
            var snapshot = VocabularyContentSnapshot.Deserialize(item.ContentSnapshotJson)!;
            snapshot.Pronunciation.Should().Be("/set/");
            snapshot.ExampleSentence.Should().Be("A pear grows here.");
            snapshot.Description.Should().Be("set description");
            snapshot.Digest().Should().Be(item.ContentRevisionDigest);
            _context.ChangeTracker.Clear();
            var resumed = await service.CreateLearningSessionAsync(user.Id, set.Id);
            resumed.Id.Should().Be(created.Id);
            resumed.VocabularyIds.Should().Equal(pear.Id, apple.Id);
            (await _context.LearningSessions.CountAsync()).Should().Be(1);
        }

        [Fact]
        [Trait("Suite", "M02CrossFunctional")]
        public async Task SubmitAndReplay_KeepPinnedAnswerAfterCatalogChanges()
        {
            var (user, vocab, session) = await SetupReviewSession(
                QuestionFlowVersions.Current, 0);
            var item = await _context.SessionVocabularies.SingleAsync(v => v.LearningSessionId == session.Id);
            var snapshot = VocabularyContentSnapshot.From(vocab);
            item.ContentSnapshotJson = snapshot.Serialize();
            item.ContentRevisionDigest = snapshot.Digest();
            vocab.Word = "pear";
            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();
            var request = new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(), VocabularyId = vocab.Id,
                QuestionType = QuestionType.FillInBlank, Answer = "apple", ResponseTimeSeconds = 2
            };

            var result = await _service.SubmitAnswerAsync(user.Id, session.Id, request);
            result.IsCorrect.Should().BeTrue();
            result.CorrectAnswer.Should().Be("apple");
            var current = await _context.Vocabularies.SingleAsync(v => v.Id == vocab.Id);
            current.Word = "changed again";
            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();

            var replay = await _service.SubmitAnswerAsync(user.Id, session.Id, request);
            replay.Should().BeEquivalentTo(result);
            (await _context.AnswerRecords.SingleAsync()).CorrectAnswerSnapshot.Should().Be("apple");
        }

        [Theory]
        [InlineData("digest")]
        [InlineData("identity")]
        [InlineData("empty")]
        [InlineData("null-json")]
        [InlineData("missing-digest")]
        [InlineData("invalid-json")]
        [Trait("Suite", "M02CrossFunctional")]
        public async Task Questions_RejectCorruptSnapshotWithoutFallingBackToLiveContent(string corruption)
        {
            var (user, vocab, session) = await SetupReviewSession();
            var item = await _context.SessionVocabularies.SingleAsync(v => v.LearningSessionId == session.Id);
            var snapshot = VocabularyContentSnapshot.From(vocab);
            if (corruption == "identity") snapshot = snapshot with { VocabularyId = vocab.Id + 100 };
            if (corruption == "empty") snapshot = snapshot with { Word = null };
            item.ContentSnapshotJson = snapshot.Serialize();
            item.ContentRevisionDigest = corruption == "digest" ? new string('0', 64) : snapshot.Digest();
            if (corruption == "null-json") item.ContentSnapshotJson = "null";
            if (corruption == "missing-digest") item.ContentRevisionDigest = null;
            if (corruption == "invalid-json") item.ContentSnapshotJson = "{";
            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();

            var act = () => _service.GetSessionQuestionsAsync(user.Id, session.Id);
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("SESSION_CONTENT_SNAPSHOT_INVALID");
            (await _context.AnswerRecords.CountAsync()).Should().Be(0);
        }

        [Fact]
        [Trait("Suite", "M03CrossFunctional")]
        public async Task Completion_ReplaysPersistedSummaryWithoutAwardingAgainOrChangingAp()
        {
            var (user, _, session) = await SetupReviewSession();
            user.AP = 17;
            var item = await _context.SessionVocabularies.SingleAsync(v => v.LearningSessionId == session.Id);
            item.IsCompleted = true;
            await _context.SaveChangesAsync();
            var service = CreateService(durableActivity: true);

            var result = await service.CompleteSessionAsync(user.Id, session.Id, SessionType.Review);
            _context.ChangeTracker.Clear();
            var replay = await service.CompleteSessionAsync(user.Id, session.Id, SessionType.Review);

            replay.Should().BeEquivalentTo(result);
            var persistedUser = await _context.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
            persistedUser.XP.Should().Be(100);
            persistedUser.AP.Should().Be(17);
            (await _context.LearningSessionCompletedOutboxMessages.CountAsync()).Should().Be(1);
            (await _context.ActivityLogs.CountAsync()).Should().Be(1);
        }

        [Fact]
        [Trait("Suite", "M03CrossFunctional")]
        public async Task Completion_FailureAfterActivitySaveRollsBackAllStateAndCanRetry()
        {
            var (user, _, session) = await SetupReviewSession();
            var item = await _context.SessionVocabularies.SingleAsync(v => v.LearningSessionId == session.Id);
            item.IsCompleted = true;
            await _context.SaveChangesAsync();
            var failing = CreateService(durableActivity: true,
                config: new FakeSystemConfigurationService("XpRewardReviewSession"));

            var act = () => failing.CompleteSessionAsync(user.Id, session.Id, SessionType.Review);
            await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("forced configuration failure");

            var persisted = await _context.LearningSessions.AsNoTracking().SingleAsync(s => s.Id == session.Id);
            persisted.IsCompleted.Should().BeFalse();
            persisted.CompletionSummaryJson.Should().BeNull();
            (await _context.ActivityLogs.CountAsync()).Should().Be(0);
            (await _context.LearningSessionCompletedOutboxMessages.CountAsync()).Should().Be(0);
            (await _context.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id)).XP.Should().Be(0);
            await CreateService(durableActivity: true).CompleteSessionAsync(user.Id, session.Id, SessionType.Review);
            (await _context.LearningSessionCompletedOutboxMessages.CountAsync()).Should().Be(1);
        }

        [Fact]
        public async Task Completion_EmptySessionCannotGrantRewardsOrPublishEvent()
        {
            var (user, _, session) = await SetupReviewSession();
            _context.SessionVocabularies.RemoveRange(
                await _context.SessionVocabularies.Where(v => v.LearningSessionId == session.Id).ToListAsync());
            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();

            var act = () => CreateService(durableActivity: true).CompleteSessionAsync(user.Id, session.Id, SessionType.Review);
            await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*no vocabulary evidence*");
            (await _context.LearningSessions.AsNoTracking().SingleAsync(s => s.Id == session.Id)).IsCompleted.Should().BeFalse();
            (await _context.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id)).XP.Should().Be(0);
            (await _context.ActivityLogs.CountAsync()).Should().Be(0);
            (await _context.LearningSessionCompletedOutboxMessages.CountAsync()).Should().Be(0);
        }

        [Fact]
        [Trait("Suite", "M03CrossFunctional")]
        public async Task Completion_StaleFinalizationCannotOverwriteCommittedSummary()
        {
            var (user, _, session) = await SetupReviewSession();
            var item = await _context.SessionVocabularies.SingleAsync(v => v.LearningSessionId == session.Id);
            item.IsCompleted = true;
            await _context.SaveChangesAsync();
            var stale = await _context.LearningSessions.AsNoTracking().SingleAsync(s => s.Id == session.Id);
            await _service.CompleteSessionAsync(user.Id, session.Id, SessionType.Review);
            _context.ChangeTracker.Clear();
            _context.Update(stale);
            stale.IsCompleted = true;
            stale.FinalizationConcurrencyToken = Guid.NewGuid();

            var act = () => _context.SaveChangesAsync();
            await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
            _context.ChangeTracker.Clear();
            (await _context.LearningSessions.AsNoTracking().SingleAsync(s => s.Id == session.Id))
                .CompletionSummaryJson.Should().NotBeNullOrEmpty();
        }

        [Fact]
        [Trait("Suite", "M03CrossFunctional")]
        public async Task CompletionDelivery_RollbackReplayAndUtcEventDayArePreserved()
        {
            var user = await _dataBuilder.CreateUserAsync("outbox_learner");
            var template = new DailyQuest { Title = "review", QuestType = QuestType.Review, TargetValue = 10 };
            _context.DailyQuests.Add(template);
            await _context.SaveChangesAsync();
            var prior = new UserDailyQuest { UserId = user.Id, DailyQuestId = template.Id, QuestDate = DateTime.UtcNow.Date.AddDays(-1) };
            var today = new UserDailyQuest { UserId = user.Id, DailyQuestId = template.Id, QuestDate = DateTime.UtcNow.Date };
            var message = new LearningSessionCompletedOutboxMessage
            {
                SessionId = 100, UserId = user.Id, SessionType = SessionType.Review,
                OccurredAtUtc = DateTime.UtcNow.Date.AddDays(-1).AddHours(23)
            };
            _context.AddRange(prior, today, message);
            await _context.SaveChangesAsync();
            var failing = new LearningSessionCompletionDeliveryService(_context,
                new FailingDeliveryQuestService(_context, prior.Id), new FakeGymLeaderService());
            var act = () => failing.DeliverAsync(message.EventId);
            await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("forced delivery failure");
            (await _context.UserDailyQuests.AsNoTracking().SingleAsync(q => q.Id == prior.Id)).Progress.Should().Be(0);
            (await _context.LearningSessionCompletedOutboxMessages.AsNoTracking().SingleAsync()).QuestDispatchedAtUtc.Should().BeNull();
            var retry = await _context.LearningSessionCompletedOutboxMessages.AsNoTracking().SingleAsync();
            retry.DeliveryFailureCount.Should().Be(1);
            retry.RetryAtUtc.Should().BeAfter(DateTime.UtcNow);

            var delivery = new LearningSessionCompletionDeliveryService(_context,
                new DailyQuestService(_unitOfWork, new NoInventory(), NullLogger<DailyQuestService>.Instance),
                new FakeGymLeaderService());
            await delivery.DeliverAsync(message.EventId);
            await delivery.DeliverAsync(message.EventId);
            (await _context.UserDailyQuests.AsNoTracking().SingleAsync(q => q.Id == prior.Id)).Progress.Should().Be(1);
            (await _context.UserDailyQuests.AsNoTracking().SingleAsync(q => q.Id == today.Id)).Progress.Should().Be(0);
            var delivered = await _context.LearningSessionCompletedOutboxMessages.AsNoTracking().SingleAsync();
            delivered.QuestDispatchedAtUtc.Should().NotBeNull();
            delivered.GymDispatchedAtUtc.Should().NotBeNull();
        }

        private sealed class FailingDeliveryQuestService(WordSoul.Infrastructure.Persistence.WordSoulDbContext db, int questId)
            : FakeDailyQuestService
        {
            public override async Task UpdateQuestProgressForDateAsync(int userId, QuestType questType,
                DateTime occurredAtUtc, int increment = 1, double? accuracy = null, CancellationToken ct = default)
            {
                var quest = await db.UserDailyQuests.SingleAsync(q => q.Id == questId, ct);
                quest.Progress++;
                await db.SaveChangesAsync(ct);
                throw new InvalidOperationException("forced delivery failure");
            }
        }

        private sealed class NoInventory : IUserInventoryService
        {
            public Task AddItemToUserAsync(int userId, int itemId, int quantity, CancellationToken ct = default) => throw new NotSupportedException();
            public Task RemoveItemFromUserAsync(int userId, int itemId, int quantity, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<List<UserItem>> GetUserInventoryAsync(int userId, CancellationToken ct = default) => throw new NotSupportedException();
        }

        // ======================================================
        // CASE 1 — PERFECT RECALL → Grade = 5
        // ======================================================
        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitAnswer_PerfectRecall_ShouldCreateHistory_WithGrade5()
        {
            var (user, vocab, session) = await SetupReviewSession();

            var request = new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = vocab.Id,
                Answer = vocab.Word,
                QuestionType = QuestionType.Listening,
                HintCount = 0,
                ResponseTimeSeconds = 2
            };

            await _service.SubmitAnswerAsync(user.Id, session.Id, request);

            var history = await _context.VocabularyReviewHistories.FirstOrDefaultAsync();

            history.Should().NotBeNull();
            history!.Grade.Should().Be(5);
            history.IntervalAfter.Should().BeGreaterThan(history.IntervalBefore);
        }

        // ======================================================
        // CASE 2 — ONE FINAL CORRECT AT LEVEL 3 → Grade = 5
        // ======================================================
        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitAnswer_CompleteFromLevel3_ShouldCreateHistory()
        {
            var (user, vocab, session) = await SetupReviewSession();

            // Chỉ trả lời đúng 1 lần để từ level 3 -> 4
            await _service.SubmitAnswerAsync(user.Id, session.Id,
                new SubmitAnswerRequestDto
                {
                    SubmissionId = Guid.NewGuid(),
                    VocabularyId = vocab.Id,
                    Answer = vocab.Word,
                    QuestionType = QuestionType.Listening,
                    HintCount = 0,
                    ResponseTimeSeconds = 4
                });

            var history = await _context.VocabularyReviewHistories.FirstAsync();

            history.Should().NotBeNull();
            history.IntervalAfter.Should().BeGreaterThan(history.IntervalBefore);
        }

        // ======================================================
        // CASE 3 — FAIL → NO HISTORY
        // ======================================================
        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitAnswer_Failed_ShouldNotCreateHistory()
        {
            var (user, vocab, session) = await SetupReviewSession();

            var request = new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = vocab.Id,
                Answer = "wrong",
                QuestionType = QuestionType.Listening,
                HintCount = 0,
                ResponseTimeSeconds = 5
            };

            await _service.SubmitAnswerAsync(user.Id, session.Id, request);

            _context.VocabularyReviewHistories.Should().BeEmpty();
        }

        // ======================================================
        // CASE 4 — HINT USED → Grade < 5
        // ======================================================
        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitAnswer_WithHints_ShouldLowerGrade()
        {
            var (user, vocab, session) = await SetupReviewSession();

            var request = new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = vocab.Id,
                Answer = vocab.Word,
                QuestionType = QuestionType.Listening,
                HintCount = 2,
                ResponseTimeSeconds = 2
            };

            await _service.SubmitAnswerAsync(user.Id, session.Id, request);

            var history = await _context.VocabularyReviewHistories.FirstAsync();
            history.Grade.Should().BeLessThan(5);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitAnswer_VersionedReview_FirstRecallCorrect_CompletesWithLockedGrade()
        {
            var (user, vocab, session) = await SetupReviewSession(
                QuestionFlowVersions.Current,
                currentStageIndex: 0);

            var result = await _service.SubmitAnswerAsync(
                user.Id,
                session.Id,
                new SubmitAnswerRequestDto
                {
                    SubmissionId = Guid.NewGuid(),
                    VocabularyId = vocab.Id,
                    Answer = vocab.Word,
                    QuestionType = QuestionType.FillInBlank,
                    HintCount = 0,
                    ResponseTimeSeconds = 2
                });

            result.IsVocabularyCompleted.Should().BeTrue();
            result.NewStageIndex.Should().Be(3);

            var sessionVocabulary = await _context.SessionVocabularies
                .AsNoTracking()
                .SingleAsync(item =>
                    item.LearningSessionId == session.Id
                    && item.VocabularyId == vocab.Id);
            sessionVocabulary.InitialRecallCorrect.Should().BeTrue();
            sessionVocabulary.InitialRecallGrade.Should().Be(5);
            sessionVocabulary.InitialRecallGradingPolicyVersion
                .Should().Be(InitialRecallGradingPolicy.Version);
            sessionVocabulary.InitialRecallGradeReason
                .Should().Be(ReviewGradeReason.FastUnaidedRecall);
            sessionVocabulary.InitialRecallAnswerRecordId.Should().NotBeNull();
            sessionVocabulary.InitialRecallAt.Should().Be(_timeProvider.UtcNow);

            var initialAnswer = await _context.AnswerRecords
                .AsNoTracking()
                .SingleAsync();
            initialAnswer.Id.Should().Be(
                sessionVocabulary.InitialRecallAnswerRecordId);
            initialAnswer.QuestionPhase.Should().Be(QuestionPhase.InitialRecall);
            initialAnswer.FlowVersion.Should().Be(QuestionFlowVersions.Current);
            initialAnswer.StageIndexBefore.Should().Be(0);
            initialAnswer.ResponseTimeSeconds.Should().Be(2);
            initialAnswer.HintCount.Should().Be(0);

            var history = await _context.VocabularyReviewHistories
                .AsNoTracking()
                .SingleAsync();
            history.InitialRecallAnswerRecordId.Should().Be(initialAnswer.Id);
            history.IsCorrect.Should().BeTrue();
            history.Grade.Should().Be(5);
            history.GradingPolicyVersion
                .Should().Be(InitialRecallGradingPolicy.Version);
            history.GradeReason
                .Should().Be(ReviewGradeReason.FastUnaidedRecall);
            history.SrsPolicyVersion.Should().Be(
                SrsAlgorithmSettings.Default.PolicyVersion);
            history.ResponseTimeSeconds.Should().Be(2);
            history.HintCount.Should().Be(0);

            var progress = await _context.UserVocabularyProgresses
                .AsNoTracking()
                .SingleAsync(item =>
                    item.UserId == user.Id
                    && item.VocabularyId == vocab.Id);
            progress.InitialRecallCount.Should().Be(1);
            progress.InitialRecallCorrectCount.Should().Be(1);
            progress.RemediationAttemptCount.Should().Be(0);
            progress.TotalAttempt.Should().Be(0);
            progress.CorrectAttempt.Should().Be(0);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitAnswer_VersionedReview_FailedRecall_UsesLockedGradeAfterRemediation()
        {
            var (user, vocab, session) = await SetupReviewSession(
                QuestionFlowVersions.Current,
                currentStageIndex: 0);

            var initialResult = await _service.SubmitAnswerAsync(
                user.Id,
                session.Id,
                new SubmitAnswerRequestDto
                {
                    SubmissionId = Guid.NewGuid(),
                    VocabularyId = vocab.Id,
                    Answer = "wrong",
                    QuestionType = QuestionType.FillInBlank,
                    HintCount = 0,
                    ResponseTimeSeconds = 7
                });

            initialResult.IsVocabularyCompleted.Should().BeFalse();
            initialResult.NewStageIndex.Should().Be(1);

            var outcomeAfterInitial = await _context.VocabularyReviewHistories
                .AsNoTracking()
                .SingleAsync();
            outcomeAfterInitial.IsCorrect.Should().BeFalse();
            outcomeAfterInitial.Grade.Should().Be(0);
            outcomeAfterInitial.GradingPolicyVersion
                .Should().Be(InitialRecallGradingPolicy.Version);
            outcomeAfterInitial.GradeReason
                .Should().Be(ReviewGradeReason.FailedInitialRecall);
            outcomeAfterInitial.SrsPolicyVersion.Should().Be(
                SrsAlgorithmSettings.Default.PolicyVersion);

            var progressAfterInitial = await _context.UserVocabularyProgresses
                .AsNoTracking()
                .SingleAsync(item =>
                    item.UserId == user.Id
                    && item.VocabularyId == vocab.Id);
            progressAfterInitial.LastGrade.Should().Be(0);
            progressAfterInitial.InitialRecallCount.Should().Be(1);
            progressAfterInitial.InitialRecallCorrectCount.Should().Be(0);
            progressAfterInitial.RemediationAttemptCount.Should().Be(0);
            var nextReviewAfterInitial = progressAfterInitial.NextReviewTime;

            var feedbackResult = await _service.SubmitAnswerAsync(
                user.Id,
                session.Id,
                new SubmitAnswerRequestDto
                {
                    SubmissionId = Guid.NewGuid(),
                    VocabularyId = vocab.Id,
                    Answer = string.Empty,
                    QuestionType = QuestionType.Flashcard,
                    HintCount = 0,
                    ResponseTimeSeconds = 1
                });

            feedbackResult.IsVocabularyCompleted.Should().BeFalse();
            feedbackResult.NewStageIndex.Should().Be(2);
            _context.VocabularyReviewHistories.Should().ContainSingle();

            var failedCorrectiveResult = await _service.SubmitAnswerAsync(
                user.Id,
                session.Id,
                new SubmitAnswerRequestDto
                {
                    SubmissionId = Guid.NewGuid(),
                    VocabularyId = vocab.Id,
                    Answer = "still wrong",
                    QuestionType = QuestionType.Listening,
                    HintCount = 0,
                    ResponseTimeSeconds = 3
                });

            failedCorrectiveResult.IsVocabularyCompleted.Should().BeFalse();
            failedCorrectiveResult.NewStageIndex.Should().Be(1);

            await _service.SubmitAnswerAsync(
                user.Id,
                session.Id,
                new SubmitAnswerRequestDto
                {
                    SubmissionId = Guid.NewGuid(),
                    VocabularyId = vocab.Id,
                    Answer = string.Empty,
                    QuestionType = QuestionType.Flashcard,
                    ResponseTimeSeconds = 1
                });

            var correctiveResult = await _service.SubmitAnswerAsync(
                user.Id,
                session.Id,
                new SubmitAnswerRequestDto
                {
                    SubmissionId = Guid.NewGuid(),
                    VocabularyId = vocab.Id,
                    Answer = vocab.Word,
                    QuestionType = QuestionType.Listening,
                    HintCount = 0,
                    ResponseTimeSeconds = 2
                });

            correctiveResult.IsVocabularyCompleted.Should().BeTrue();
            correctiveResult.NewStageIndex.Should().Be(3);

            var sessionVocabulary = await _context.SessionVocabularies
                .AsNoTracking()
                .SingleAsync(item =>
                    item.LearningSessionId == session.Id
                    && item.VocabularyId == vocab.Id);
            sessionVocabulary.InitialRecallCorrect.Should().BeFalse();
            sessionVocabulary.InitialRecallGrade.Should().Be(0);
            sessionVocabulary.InitialRecallGradeReason
                .Should().Be(ReviewGradeReason.FailedInitialRecall);
            sessionVocabulary.InitialRecallAnswerRecordId.Should().NotBeNull();

            var attempts = await _context.AnswerRecords
                .AsNoTracking()
                .OrderBy(answer => answer.CreatedAt)
                .ThenBy(answer => answer.Id)
                .ToListAsync();
            var initialAnswer = attempts.Single(answer =>
                answer.Id == sessionVocabulary.InitialRecallAnswerRecordId);
            initialAnswer.QuestionPhase.Should().Be(QuestionPhase.InitialRecall);
            initialAnswer.StageIndexBefore.Should().Be(0);
            attempts.Where(answer =>
                    answer.QuestionPhase == QuestionPhase.CorrectiveRecall)
                .Should().HaveCount(2)
                .And.OnlyContain(answer => answer.StageIndexBefore == 2);

            var history = await _context.VocabularyReviewHistories
                .AsNoTracking()
                .SingleAsync();
            history.InitialRecallAnswerRecordId.Should().Be(initialAnswer.Id);
            history.IsCorrect.Should().BeFalse();
            history.Grade.Should().Be(0);
            history.ResponseTimeSeconds.Should().Be(7);
            history.HintCount.Should().Be(0);

            var progress = await _context.UserVocabularyProgresses
                .AsNoTracking()
                .SingleAsync(item =>
                    item.UserId == user.Id
                    && item.VocabularyId == vocab.Id);
            progress.LastGrade.Should().Be(0);
            progress.Repetition.Should().Be(0);
            progress.NextReviewTime.Should().Be(nextReviewAfterInitial);
            progress.InitialRecallCount.Should().Be(1);
            progress.InitialRecallCorrectCount.Should().Be(0);
            progress.RemediationAttemptCount.Should().Be(2);
            progress.RemediationSuccessCount.Should().Be(1);
            progress.TotalAttempt.Should().Be(0);
            progress.CorrectAttempt.Should().Be(0);
            progress.WrongCount.Should().Be(0);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitAnswer_LearningV2_UsesPracticeCountersOnly()
        {
            var (user, vocab, session) = await SetupReviewSession(
                QuestionFlowVersions.Current,
                currentStageIndex: 1,
                sessionType: SessionType.Learning);

            await _service.SubmitAnswerAsync(
                user.Id,
                session.Id,
                new SubmitAnswerRequestDto
                {
                    SubmissionId = Guid.NewGuid(),
                    VocabularyId = vocab.Id,
                    Answer = vocab.Word,
                    QuestionType = QuestionType.FillInBlank,
                    ResponseTimeSeconds = 4
                });

            var progress = await _context.UserVocabularyProgresses
                .AsNoTracking()
                .SingleAsync(item =>
                    item.UserId == user.Id
                    && item.VocabularyId == vocab.Id);
            progress.LearningPracticeAttemptCount.Should().Be(1);
            progress.LearningPracticeSuccessCount.Should().Be(1);
            progress.InitialRecallCount.Should().Be(0);
            progress.RemediationAttemptCount.Should().Be(0);
            progress.TotalAttempt.Should().Be(0);
            _context.VocabularyReviewHistories.Should().BeEmpty();
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitAnswer_VersionedReview_ReplayKeepsSingleInitialRecall()
        {
            var (user, vocab, session) = await SetupReviewSession(
                QuestionFlowVersions.Current,
                currentStageIndex: 0);
            var request = new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = vocab.Id,
                Answer = vocab.Word,
                QuestionType = QuestionType.FillInBlank,
                HintCount = 1,
                ResponseTimeSeconds = 3
            };

            var first = await _service.SubmitAnswerAsync(user.Id, session.Id, request);
            var replay = await _service.SubmitAnswerAsync(user.Id, session.Id, request);

            replay.Should().BeEquivalentTo(first);
            var answers = await _context.AnswerRecords
                .AsNoTracking()
                .ToListAsync();
            answers.Should().ContainSingle();

            var sessionVocabulary = await _context.SessionVocabularies
                .AsNoTracking()
                .SingleAsync();
            sessionVocabulary.InitialRecallAnswerRecordId
                .Should().Be(answers[0].Id);
            sessionVocabulary.InitialRecallGrade.Should().Be(3);
            sessionVocabulary.InitialRecallGradingPolicyVersion
                .Should().Be(InitialRecallGradingPolicy.Version);
            sessionVocabulary.InitialRecallGradeReason
                .Should().Be(ReviewGradeReason.DifficultOrAssistedRecall);

            var history = await _context.VocabularyReviewHistories
                .AsNoTracking()
                .SingleAsync();
            history.InitialRecallAnswerRecordId.Should().Be(answers[0].Id);
            history.GradingPolicyVersion
                .Should().Be(InitialRecallGradingPolicy.Version);
            history.GradeReason
                .Should().Be(ReviewGradeReason.DifficultOrAssistedRecall);

            var progress = await _context.UserVocabularyProgresses
                .AsNoTracking()
                .SingleAsync(item => item.UserId == user.Id
                    && item.VocabularyId == vocab.Id);
            progress.InitialRecallCount.Should().Be(1);
            progress.InitialRecallCorrectCount.Should().Be(1);
            progress.RemediationAttemptCount.Should().Be(0);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitAnswer_DownstreamFailure_RollsBackAnswerAndProgression()
        {
            var (user, vocab, session) = await SetupReviewSession(
                QuestionFlowVersions.Current,
                currentStageIndex: 0);
            var initialConcurrencyToken = await _context.SessionVocabularies
                .Where(item => item.LearningSessionId == session.Id
                    && item.VocabularyId == vocab.Id)
                .Select(item => item.ConcurrencyToken)
                .SingleAsync();
            var service = new LearningSessionService(
                _unitOfWork,
                NullLogger<LearningSessionService>.Instance,
                new FakeUserOwnedPetService(),
                new FakeUserVocabularyProgressService(),
                new FakeActivityLogService(),
                new FakeSetRewardPetService(),
                new ThrowingSrsService(),
                new FakeDailyQuestService(),
                new FakePetBuffService(),
                new PetEffectCatalogService(_unitOfWork, _timeProvider),
                _timeProvider,
                new FakeGymLeaderService(),
                new FakeSystemConfigurationService(),
                CreateQuestionFlowResolver(),
                CreateInitialRecallRecorder(),
                new ReviewOutcomeProcessor(
                    _unitOfWork,
                    new ThrowingSrsService(),
                    new FakeDailyQuestService(),
                    _timeProvider));

            var request = new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = vocab.Id,
                Answer = vocab.Word,
                QuestionType = QuestionType.FillInBlank,
                ResponseTimeSeconds = 2
            };

            var act = () => service.SubmitAnswerAsync(user.Id, session.Id, request);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("forced SRS failure");

            var persistedSessionVocabulary = await _context.SessionVocabularies
                .AsNoTracking()
                .SingleAsync(item => item.LearningSessionId == session.Id
                    && item.VocabularyId == vocab.Id);
            persistedSessionVocabulary.CurrentStageIndex.Should().Be(0);
            persistedSessionVocabulary.IsCompleted.Should().BeFalse();
            persistedSessionVocabulary.InitialRecallAnswerRecordId.Should().BeNull();
            persistedSessionVocabulary.InitialRecallAt.Should().BeNull();
            persistedSessionVocabulary.InitialRecallGrade.Should().BeNull();
            persistedSessionVocabulary.InitialRecallGradingPolicyVersion
                .Should().BeNull();
            persistedSessionVocabulary.InitialRecallGradeReason.Should().BeNull();
            persistedSessionVocabulary.ConcurrencyToken
                .Should().Be(initialConcurrencyToken);
            var answerCount = await _context.AnswerRecords
                .AsNoTracking()
                .CountAsync(answer => answer.LearningSessionId == session.Id);
            answerCount.Should().Be(0);
            _context.VocabularyReviewHistories.Should().BeEmpty();

            var progress = await _context.UserVocabularyProgresses
                .AsNoTracking()
                .SingleAsync(item => item.UserId == user.Id
                    && item.VocabularyId == vocab.Id);
            progress.InitialRecallCount.Should().Be(0);
            progress.InitialRecallCorrectCount.Should().Be(0);
        }

        // ======================================================
        // HELPER: Setup Review Session
        // ======================================================
        private async Task<(User user, Vocabulary vocab, LearningSession session)>
            SetupReviewSession(
                int flowVersion = QuestionFlowVersions.Legacy,
                int currentStageIndex = 3,
                SessionType sessionType = SessionType.Review)
        {
            var user = await _dataBuilder.CreateUserAsync("review_user");
            var vocab = await _dataBuilder.CreateVocabularyAsync("apple", "quả táo");

            var session = new LearningSession
            {
                UserId = user.Id,
                Type = sessionType,
                FlowVersion = flowVersion,
                StartTime = _timeProvider.UtcNow,
                IsCompleted = false
            };

            _context.LearningSessions.Add(session);
            await _context.SaveChangesAsync();

            var sessionVocab = new SessionVocabulary
            {
                LearningSessionId = session.Id,
                VocabularyId = vocab.Id,
                Vocabulary = vocab,
                CurrentStageIndex = currentStageIndex,
                IsCompleted = false,
                Order = 1
            };

            var progress = new UserVocabularyProgress
            {
                UserId = user.Id,
                VocabularyId = vocab.Id,
                EasinessFactor = 2.5,
                Interval = 1,
                Repetition = 1,
                NextReviewTime = _timeProvider.UtcNow
            };

            _context.AddRange(sessionVocab, progress);
            await _context.SaveChangesAsync();

            return (user, vocab, session);
        }

        private sealed class ThrowingSrsService : ISRSService
        {
            public Task<SRSUpdateResult> UpdateAfterReviewAsync(
                int userId,
                int vocabularyId,
                int grade,
                CancellationToken ct = default)
            {
                throw new InvalidOperationException("forced SRS failure");
            }

            public Task<List<VocabularyDueDto>> GetDueVocabulariesAsync(
                int userId,
                int limit = 20,
                CancellationToken ct = default) => throw new NotSupportedException();

            public Task<decimal> GetOverallRetentionScoreAsync(
                int userId,
                CancellationToken ct = default) => throw new NotSupportedException();
        }

        private static IQuestionFlowResolver CreateQuestionFlowResolver() =>
            new QuestionFlowResolver(
                new LegacyQuestionFlowPolicy(),
                new LearningQuestionFlowPolicy(),
                new ReviewQuestionFlowPolicy(),
                new AdaptiveLearningFlowPolicy(),
                new AdaptiveSpeakingLearningFlowPolicy(),
                new AdaptiveLearningV5FlowPolicy(),
                new ReviewV6FlowPolicy());

        private static IInitialRecallRecorder CreateInitialRecallRecorder() =>
            new InitialRecallRecorder(new InitialRecallGradingPolicy());

        [Fact]
        [Trait("Suite", "M02CrossFunctional")]
        public async Task PreviewSwapAndCreateCustomSession_RealRepository_PreservesOverridesAndKeepsSkippedWordsUnlearned()
        {
            var user = await _dataBuilder.CreateUserAsync("preview_learner");
            var words = new List<Vocabulary>();
            for (var i = 1; i <= 7; i++)
            {
                words.Add(await _dataBuilder.CreateVocabularyAsync($"word{i}", $"canonical meaning {i}"));
            }
            var otherSetWord = await _dataBuilder.CreateVocabularyAsync("outsider", "outsider meaning");
            var learnedWord = await _dataBuilder.CreateVocabularyAsync("learned", "learned meaning");

            var set = new VocabularySet { Title = "preview set" };
            var otherSet = new VocabularySet { Title = "other set" };
            var pet = new Pet { Name = "preview pet" };
            _context.AddRange(set, otherSet, pet);
            await _context.SaveChangesAsync();

            _context.Add(new UserVocabularySet { UserId = user.Id, VocabularySetId = set.Id });
            _context.Add(new UserVocabularyProgress
            {
                UserId = user.Id,
                VocabularyId = learnedWord.Id,
                EasinessFactor = 2.5,
                Interval = 1,
                Repetition = 1,
                NextReviewTime = _timeProvider.UtcNow.AddDays(1)
            });
            _context.Add(new SetVocabulary { VocabularySetId = set.Id, VocabularyId = learnedWord.Id, Order = 1 });
            for (var i = 0; i < words.Count; i++)
            {
                var sv = new SetVocabulary
                {
                    VocabularySetId = set.Id,
                    VocabularyId = words[i].Id,
                    Order = i + 2,
                    OverrideMeaning = i == 5 ? "override word6 meaning" : null
                };
                _context.Add(sv);
            }
            _context.Add(new SetVocabulary { VocabularySetId = otherSet.Id, VocabularyId = otherSetWord.Id, Order = 1 });
            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();

            var service = CreateService(new FakeSetRewardPetService(pet));

            // 1. Preview returns first 5 unlearned words (excludes learnedWord), CanSwap = true
            var preview = await service.GetLearningSessionPreviewAsync(user.Id, set.Id);
            preview.HasActiveSession.Should().BeFalse();
            preview.Vocabularies.Select(v => v.Id).Should().Equal(words.Take(5).Select(w => w.Id));
            preview.CanSwap.Should().BeTrue();

            // 2. Swap word2 with word6 (override meaning should be projected)
            var excludeAfterFirst = words.Take(5).Select(w => w.Id).ToList();
            var swap1 = await service.SwapPreviewVocabularyAsync(user.Id, set.Id, new SwapPreviewVocabularyRequestDto
            {
                ExcludeVocabularyIds = excludeAfterFirst
            });
            swap1.ReplacementVocabulary.Id.Should().Be(words[5].Id);
            swap1.ReplacementVocabulary.Meaning.Should().Be("override word6 meaning");
            swap1.CanSwap.Should().BeTrue();

            // 3. Swap word3 with word7 (must exclude previously skipped word2 too)
            var excludeAfterSecond = excludeAfterFirst.Append(swap1.ReplacementVocabulary.Id).ToList();
            var swap2 = await service.SwapPreviewVocabularyAsync(user.Id, set.Id, new SwapPreviewVocabularyRequestDto
            {
                ExcludeVocabularyIds = excludeAfterSecond
            });
            swap2.ReplacementVocabulary.Id.Should().Be(words[6].Id);
            swap2.CanSwap.Should().BeFalse();

            // 4. Reject invalid IDs (outsider or already learned)
            Func<Task> outsiderAct = () => service.CreateLearningSessionAsync(user.Id, set.Id, new CreateLearningSessionRequestDto
            {
                VocabularyIds = [words[0].Id, otherSetWord.Id]
            });
            await outsiderAct.Should().ThrowAsync<ArgumentException>();

            Func<Task> learnedAct = () => service.CreateLearningSessionAsync(user.Id, set.Id, new CreateLearningSessionRequestDto
            {
                VocabularyIds = [words[0].Id, learnedWord.Id]
            });
            await learnedAct.Should().ThrowAsync<ArgumentException>();

            // 5. Create session with customized IDs [word1, word6, word7, word4, word5]
            var customIds = new List<int> { words[0].Id, words[5].Id, words[6].Id, words[3].Id, words[4].Id };
            var created = await service.CreateLearningSessionAsync(user.Id, set.Id, new CreateLearningSessionRequestDto
            {
                VocabularyIds = customIds
            });
            created.VocabularyIds.Should().Equal(customIds);

            // Verify override meaning was pinned in snapshot & skipped words remain unlearned
            _context.ChangeTracker.Clear();
            var sessionVocab6 = await _context.SessionVocabularies
                .SingleAsync(sv => sv.LearningSessionId == created.Id && sv.VocabularyId == words[5].Id);
            VocabularyContentSnapshot.Deserialize(sessionVocab6.ContentSnapshotJson)!.Meaning
                .Should().Be("override word6 meaning");

            var stillUnlearned = (await _unitOfWork.SetVocabulary
                .GetUnlearnedVocabulariesFromSetAsync(user.Id, set.Id, 10)).Select(v => v.Id).ToList();
            stillUnlearned.Should().Contain(new[] { words[1].Id, words[2].Id });
            stillUnlearned.Should().NotContain(learnedWord.Id);

            // 6. Preview while session is active reports HasActiveSession = true and disables swapping
            var activePreview = await service.GetLearningSessionPreviewAsync(user.Id, set.Id);
            activePreview.HasActiveSession.Should().BeTrue();
            activePreview.CanSwap.Should().BeFalse();
            activePreview.Vocabularies.Select(v => v.Id).Should().Equal(customIds);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SetListeningMode_UserCooldown_AppliesAcrossLearningAndReviewAndPreservesAcademicTruth()
        {
            var user = await _dataBuilder.CreateUserAsync("cant_listen_learner");
            var vocabLearning = await _dataBuilder.CreateVocabularyAsync("ephemeral", "ngắn ngủi");
            vocabLearning.Description = "Fame is ephemeral.";
            vocabLearning.PronunciationUrl = "https://audio.test/ephemeral.mp3";
            var vocabReview = await _dataBuilder.CreateVocabularyAsync("lucid", "minh bạch");
            vocabReview.Description = "A lucid explanation.";
            vocabReview.PronunciationUrl = "https://audio.test/lucid.mp3";
            await _context.SaveChangesAsync();

            await _dataBuilder.CreateProgressAsync(user.Id, vocabReview.Id);

            var learningSession = new LearningSession
            {
                UserId = user.Id,
                Type = SessionType.Learning,
                FlowVersion = QuestionFlowVersions.Adaptive,
                CatchRate = 0.70,
                IsCompleted = false
            };
            var reviewSession = new LearningSession
            {
                UserId = user.Id,
                Type = SessionType.Review,
                FlowVersion = QuestionFlowVersions.Current,
                CatchRate = 0.80,
                IsCompleted = false
            };
            _context.AddRange(learningSession, reviewSession);
            await _context.SaveChangesAsync();

            var learningSv = new SessionVocabulary
            {
                LearningSessionId = learningSession.Id,
                VocabularyId = vocabLearning.Id,
                Order = 1,
                CurrentStageIndex = 4, // Adaptive Stage 4 (Listening)
                IsCompleted = false
            };
            var reviewSv = new SessionVocabulary
            {
                LearningSessionId = reviewSession.Id,
                VocabularyId = vocabReview.Id,
                Order = 1,
                CurrentStageIndex = 2, // Review Stage 2 (CorrectiveRecall Listening)
                InitialRecallCorrect = false,
                InitialRecallGrade = 1,
                InitialRecallGradingPolicyVersion = 1,
                InitialRecallGradeReason = ReviewGradeReason.FailedInitialRecall,
                InitialRecallAt = _timeProvider.UtcNow.AddMinutes(-1),
                IsCompleted = false
            };
            _context.AddRange(learningSv, reviewSv);
            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();

            var service = CreateService();

            // 1. Activate 30-minute user cooldown via learning session
            var muteResponse = await service.SetListeningModeAsync(user.Id, learningSession.Id, isMuted: true);
            muteResponse.IsListeningMuted.Should().BeTrue();
            muteResponse.ListeningMutedUntilUtc.Should().Be(_timeProvider.UtcNow.AddMinutes(30));
            muteResponse.Questions.Should().ContainSingle().Which.Variant.Should().Be(QuestionVariant.RecallFromMeaning);

            _context.ChangeTracker.Clear();
            var dbUser = await _context.Users.SingleAsync(u => u.Id == user.Id);
            dbUser.ListeningMutedUntilUtc.Should().Be(_timeProvider.UtcNow.AddMinutes(30));

            // 2. Review session for the same user automatically switches Stage 2 Listening -> RecallFromMeaning
            var reviewQuestions = (await service.GetSessionQuestionsAsync(user.Id, reviewSession.Id)).ToList();
            var reviewQ = reviewQuestions.Should().ContainSingle().Which;
            reviewQ.QuestionType.Should().Be(QuestionType.FillInBlank);
            reviewQ.Variant.Should().Be(QuestionVariant.RecallFromMeaning);
            reviewQ.Phase.Should().Be(QuestionPhase.CorrectiveRecall);
            reviewQ.PronunciationUrl.Should().BeNull();
            reviewQ.Meaning.Should().Be("minh bạch");

            // 3. Learning Stage 4: NearMiss allows in-place retry without penalty; exact answer completes cleanly
            var nearMissResp = await service.SubmitAnswerAsync(user.Id, learningSession.Id, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = vocabLearning.Id,
                QuestionType = QuestionType.FillInBlank,
                Variant = QuestionVariant.RecallFromMeaning,
                Answer = "ephemerel",
                ResponseTimeSeconds = 4.0,
                HintCount = 0
            });
            nearMissResp.AllowImmediateRetry.Should().BeTrue();
            nearMissResp.IsVocabularyCompleted.Should().BeFalse();
            nearMissResp.CatchRate.Should().Be(0.70);

            var correctLearningResp = await service.SubmitAnswerAsync(user.Id, learningSession.Id, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = vocabLearning.Id,
                QuestionType = QuestionType.FillInBlank,
                Variant = QuestionVariant.RecallFromMeaning,
                Answer = "ephemeral",
                ResponseTimeSeconds = 5.0,
                HintCount = 0
            });
            correctLearningResp.IsCorrect.Should().BeTrue();
            correctLearningResp.IsVocabularyCompleted.Should().BeTrue();
            correctLearningResp.CatchRate.Should().Be(0.70);

            // 4. Review Stage 2: RecallFromMeaning completes corrective recall while preserving initial recall grade
            var correctReviewResp = await service.SubmitAnswerAsync(user.Id, reviewSession.Id, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = vocabReview.Id,
                QuestionType = QuestionType.FillInBlank,
                Variant = QuestionVariant.RecallFromMeaning,
                Answer = "lucid",
                ResponseTimeSeconds = 3.0,
                HintCount = 0
            });
            correctReviewResp.IsCorrect.Should().BeTrue();
            correctReviewResp.IsVocabularyCompleted.Should().BeTrue();
            correctReviewResp.CatchRate.Should().Be(0.80);

            _context.ChangeTracker.Clear();
            var updatedProgress = await _context.UserVocabularyProgresses
                .SingleAsync(p => p.UserId == user.Id && p.VocabularyId == vocabReview.Id);
            updatedProgress.RemediationAttemptCount.Should().Be(1);
            updatedProgress.RemediationSuccessCount.Should().Be(1);

            var updatedReviewSv = await _context.SessionVocabularies
                .SingleAsync(sv => sv.LearningSessionId == reviewSession.Id && sv.VocabularyId == vocabReview.Id);
            updatedProgress.Should().NotBeNull();
            updatedReviewSv.InitialRecallGrade.Should().Be(1);

            // 5. Re-enabling listening clears user cooldown immediately
            var newLearningSession = new LearningSession
            {
                UserId = user.Id,
                Type = SessionType.Learning,
                FlowVersion = QuestionFlowVersions.Current,
                IsCompleted = false
            };
            _context.Add(newLearningSession);
            await _context.SaveChangesAsync();
            _context.Add(new SessionVocabulary
            {
                LearningSessionId = newLearningSession.Id,
                VocabularyId = vocabReview.Id,
                Order = 1,
                CurrentStageIndex = 3,
                IsCompleted = false
            });
            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();

            var unmuteResp = await service.SetListeningModeAsync(user.Id, newLearningSession.Id, isMuted: false);
            unmuteResp.IsListeningMuted.Should().BeFalse();
            unmuteResp.ListeningMutedUntilUtc.Should().BeNull();
            unmuteResp.Questions.Should().ContainSingle().Which.QuestionType.Should().Be(QuestionType.Listening);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SessionProgress_RealRepository_SynchronizesAcrossCreateResumeSubmitAndCompletion()
        {
            var user = await _dataBuilder.CreateUserAsync("progress_sync_learner");
            var w1 = await _dataBuilder.CreateVocabularyAsync("ephemeral", "ngắn ngủi");
            var w2 = await _dataBuilder.CreateVocabularyAsync("lucid", "minh bạch");
            var w3 = await _dataBuilder.CreateVocabularyAsync("candid", "thẳng thắn");
            var set = new VocabularySet { Title = "progress set" };
            var pet = new Pet { Name = "ProgressPet", Rarity = PetRarity.Common };
            _context.AddRange(set, pet);
            await _context.SaveChangesAsync();
            _context.AddRange(
                new UserVocabularySet { UserId = user.Id, VocabularySetId = set.Id },
                new SetVocabulary { VocabularySetId = set.Id, VocabularyId = w1.Id, Order = 1 },
                new SetVocabulary { VocabularySetId = set.Id, VocabularyId = w2.Id, Order = 2 },
                new SetVocabulary { VocabularySetId = set.Id, VocabularyId = w3.Id, Order = 3 });
            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();

            var service = CreateService(new FakeSetRewardPetService(pet));
            var created = await service.CreateLearningSessionAsync(user.Id, set.Id);

            created.CompletedVocabularies.Should().Be(0);
            created.TotalVocabularies.Should().Be(3);
            created.CompletedStageSteps.Should().Be(0);
            created.TotalStageSteps.Should().Be(18);
            created.ProgressPercent.Should().Be(0.0);

            // Fast PreTest on w1 in AdaptiveV5 advances w1 to Stage 4 Listening (4/18 steps = 22.2%, 0/3 words)
            var step1 = await service.SubmitAnswerAsync(user.Id, created.Id, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = w1.Id,
                QuestionType = QuestionType.MultipleChoice,
                Variant = QuestionVariant.WordFromMeaning,
                Answer = "ephemeral",
                ResponseTimeSeconds = 2.0,
                HintCount = 0
            });
            step1.CompletedVocabularies.Should().Be(0);
            step1.TotalVocabularies.Should().Be(3);
            step1.CompletedStageSteps.Should().Be(4);
            step1.TotalStageSteps.Should().Be(18);
            step1.ProgressPercent.Should().Be(22.2);

            // Listening pass on w1 advances w1 to Stage 5 Speaking (5/18 steps = 27.8%)
            var step1Listen = await service.SubmitAnswerAsync(user.Id, created.Id, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = w1.Id,
                QuestionType = QuestionType.Listening,
                Variant = QuestionVariant.ListenAndType,
                Answer = "ephemeral",
                ResponseTimeSeconds = 2.5,
                HintCount = 0
            });
            step1Listen.NewStageIndex.Should().Be(5);
            step1Listen.CompletedVocabularies.Should().Be(0);
            step1Listen.CompletedStageSteps.Should().Be(5);
            step1Listen.ProgressPercent.Should().Be(27.8);

            // Wrong PreTest on w2 moves w2 from Stage 0 -> Stage 1 (Study): steps = 6/18 = 33.3%
            var step2 = await service.SubmitAnswerAsync(user.Id, created.Id, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = w2.Id,
                QuestionType = QuestionType.MultipleChoice,
                Variant = QuestionVariant.WordFromMeaning,
                Answer = "ephemeral",
                ResponseTimeSeconds = 4.0,
                HintCount = 0
            });
            step2.CompletedVocabularies.Should().Be(0);
            step2.CompletedStageSteps.Should().Be(6);
            step2.ProgressPercent.Should().Be(33.3);

            // Simulating browser refresh (GET /api/learning-sessions/{id}) returns identical authoritative state
            _context.ChangeTracker.Clear();
            var hydrated = await service.GetLearningSessionByIdAsync(user.Id, created.Id);
            hydrated.PetId.Should().Be(pet.Id);
            hydrated.CatchRate.Should().Be(step2.CatchRate);
            hydrated.CompletedVocabularies.Should().Be(0);
            hydrated.TotalVocabularies.Should().Be(3);
            hydrated.CompletedStageSteps.Should().Be(6);
            hydrated.TotalStageSteps.Should().Be(18);
            hydrated.ProgressPercent.Should().Be(33.3);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SpeakingStageAndMuteCooldown_RealRepository_AssessesAndTogglesCleanly()
        {
            var user = await _dataBuilder.CreateUserAsync("speaking_learner");
            var w1 = await _dataBuilder.CreateVocabularyAsync("ephemeral", "ngắn ngủi");
            var w2 = await _dataBuilder.CreateVocabularyAsync("lucid", "minh bạch");
            var set = new VocabularySet { Title = "speaking set" };
            var pet = new Pet { Name = "SpeakingPet", Rarity = PetRarity.Common };
            _context.AddRange(set, pet);
            await _context.SaveChangesAsync();

            var session = new LearningSession
            {
                UserId = user.Id,
                VocabularySetId = set.Id,
                Type = SessionType.Learning,
                FlowVersion = QuestionFlowVersions.AdaptiveWithSpeaking,
                PetId = pet.Id,
                CatchRate = 0.75,
                IsCompleted = false
            };
            _context.Add(session);
            await _context.SaveChangesAsync();

            _context.AddRange(
                new SessionVocabulary
                {
                    LearningSessionId = session.Id,
                    VocabularyId = w1.Id,
                    Order = 1,
                    CurrentStageIndex = 5,
                    IsCompleted = false
                },
                new SessionVocabulary
                {
                    LearningSessionId = session.Id,
                    VocabularyId = w2.Id,
                    Order = 2,
                    CurrentStageIndex = 5,
                    IsCompleted = false
                });
            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();

            var service = CreateService(
                pronunciationProvider: new FakePronunciationAssessmentProvider(),
                pronunciationOptions: Options.Create(new PronunciationOptions { Enabled = true }));

            var initialQuestions = (await service.GetSessionQuestionsAsync(user.Id, session.Id)).ToList();
            initialQuestions.Should().HaveCount(2);
            initialQuestions.Should().OnlyContain(q => q.QuestionType == QuestionType.Speaking);

            // Submit speaking answer on w1 using FakePronunciationAssessmentProvider
            var wavBuffer = new byte[44 + 320];
            "RIFF"u8.CopyTo(wavBuffer.AsSpan(0, 4));
            BinaryPrimitives.WriteUInt32LittleEndian(wavBuffer.AsSpan(4, 4), (uint)(wavBuffer.Length - 8));
            "WAVE"u8.CopyTo(wavBuffer.AsSpan(8, 4));
            "fmt "u8.CopyTo(wavBuffer.AsSpan(12, 4));
            BinaryPrimitives.WriteUInt32LittleEndian(wavBuffer.AsSpan(16, 4), 16);
            BinaryPrimitives.WriteUInt16LittleEndian(wavBuffer.AsSpan(20, 2), 1);
            BinaryPrimitives.WriteUInt16LittleEndian(wavBuffer.AsSpan(22, 2), 1);
            BinaryPrimitives.WriteUInt32LittleEndian(wavBuffer.AsSpan(24, 4), 16000);
            BinaryPrimitives.WriteUInt32LittleEndian(wavBuffer.AsSpan(28, 4), 32000);
            BinaryPrimitives.WriteUInt16LittleEndian(wavBuffer.AsSpan(32, 2), 2);
            BinaryPrimitives.WriteUInt16LittleEndian(wavBuffer.AsSpan(34, 2), 16);
            "data"u8.CopyTo(wavBuffer.AsSpan(36, 4));
            BinaryPrimitives.WriteUInt32LittleEndian(wavBuffer.AsSpan(40, 4), 320);

            var speakResult = await service.SubmitSpeakingAnswerAsync(user.Id, session.Id, new SubmitSpeakingAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = w1.Id,
                ResponseTimeSeconds = 2.1,
                AudioBytes = wavBuffer,
                AudioContentType = "audio/wav"
            });
            speakResult.IsCorrect.Should().BeTrue();
            speakResult.IsVocabularyCompleted.Should().BeTrue();
            speakResult.PronunciationScore.Should().BeGreaterThanOrEqualTo(70);

            // Toggle speaking mute on w2 -> converts Stage 5 Speaking -> TypeInsteadOfSpeaking
            var muteResp = await service.SetSpeakingModeAsync(user.Id, session.Id, isMuted: true);
            muteResp.IsSpeakingMuted.Should().BeTrue();
            muteResp.SpeakingMutedUntilUtc.Should().Be(_timeProvider.UtcNow.AddMinutes(30));
            muteResp.Questions.Should().ContainSingle(q =>
                q.VocabularyId == w2.Id &&
                q.QuestionType == QuestionType.FillInBlank &&
                q.Variant == QuestionVariant.TypeInsteadOfSpeaking);

            var fallbackAnswer = await service.SubmitAnswerAsync(user.Id, session.Id, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = w2.Id,
                QuestionType = QuestionType.FillInBlank,
                Variant = QuestionVariant.TypeInsteadOfSpeaking,
                Answer = "lucid",
                ResponseTimeSeconds = 3.0,
                HintCount = 0
            });
            fallbackAnswer.IsCorrect.Should().BeTrue();
            fallbackAnswer.IsVocabularyCompleted.Should().BeTrue();
            fallbackAnswer.CatchRate.Should().Be(0.75);
        }

        [Fact]
        [Trait("Suite", "M03CrossFunctional")]
        public async Task GetLearningSessionDatesAsync_FiltersIncompleteSessionsAndReturnsCompletionTimes()
        {
            var user = await _dataBuilder.CreateUserAsync("streak_repo_user");
            var completedTime = new DateTime(2026, 11, 25, 17, 30, 0, DateTimeKind.Utc);

            _context.LearningSessions.AddRange(
                new LearningSession
                {
                    UserId = user.Id,
                    Type = SessionType.Learning,
                    IsCompleted = true,
                    StartTime = completedTime.AddMinutes(-10),
                    EndTime = completedTime
                },
                new LearningSession
                {
                    UserId = user.Id,
                    Type = SessionType.Learning,
                    IsCompleted = false,
                    StartTime = completedTime.AddDays(1),
                    EndTime = completedTime.AddDays(1).AddHours(1)
                });
            await _context.SaveChangesAsync();

            var dates = await _unitOfWork.User.GetLearningSessionDatesAsync(user.Id);

            dates.Should().ContainSingle().Which.Should().Be(completedTime);
        }

        [Fact]
        [Trait("Suite", "M03CrossFunctional")]
        public async Task CompletionDelivery_DispatchesAchievementsIdempotentlyOutsideQuestTransaction()
        {
            var user = await _dataBuilder.CreateUserAsync("ach_outbox_user");
            var questTemplate = new DailyQuest { Title = "learn", QuestType = QuestType.Learn, TargetValue = 5 };
            var achCatch = new Achievement { Name = "Catch 1", ConditionType = ConditionType.CatchedPets, ConditionValue = 1 };
            var achSet = new Achievement { Name = "Finish Set 1", ConditionType = ConditionType.CompletedSet, ConditionValue = 1 };
            _context.AddRange(questTemplate, achCatch, achSet);
            await _context.SaveChangesAsync();

            var userQuest = new UserDailyQuest
            {
                UserId = user.Id,
                DailyQuestId = questTemplate.Id,
                QuestDate = DateTime.UtcNow.Date
            };
            var userAchCatch = new UserAchievement { UserId = user.Id, AchievementId = achCatch.Id, ProgressValue = 0 };
            var userAchSet = new UserAchievement { UserId = user.Id, AchievementId = achSet.Id, ProgressValue = 0 };
            var message = new LearningSessionCompletedOutboxMessage
            {
                SessionId = 404,
                UserId = user.Id,
                SessionType = SessionType.Learning,
                OccurredAtUtc = DateTime.UtcNow,
                IsNewPetCaught = true,
                IsVocabularySetNewlyCompleted = true
            };
            _context.AddRange(userQuest, userAchCatch, userAchSet, message);
            await _context.SaveChangesAsync();

            var achievementsService = new UserAchievementService(
                _unitOfWork,
                new NoInventory(),
                _timeProvider);
            var delivery = new LearningSessionCompletionDeliveryService(
                _context,
                new DailyQuestService(_unitOfWork, new NoInventory(), NullLogger<DailyQuestService>.Instance),
                new FakeGymLeaderService(),
                achievementsService);

            await delivery.DeliverAsync(message.EventId);
            await delivery.DeliverAsync(message.EventId);

            var refreshedCatch = await _context.UserAchievements.AsNoTracking().SingleAsync(x => x.Id == userAchCatch.Id);
            var refreshedSet = await _context.UserAchievements.AsNoTracking().SingleAsync(x => x.Id == userAchSet.Id);
            var delivered = await _context.LearningSessionCompletedOutboxMessages.AsNoTracking().SingleAsync(x => x.EventId == message.EventId);

            refreshedCatch.ProgressValue.Should().Be(1);
            refreshedCatch.IsCompleted.Should().BeTrue();
            refreshedSet.ProgressValue.Should().Be(1);
            refreshedSet.IsCompleted.Should().BeTrue();
            delivered.QuestDispatchedAtUtc.Should().NotBeNull();
            delivered.GymDispatchedAtUtc.Should().NotBeNull();
            delivered.AchievementDispatchedAtUtc.Should().NotBeNull();
            delivered.RetryAtUtc.Should().BeNull();
        }

        [Fact]
        [Trait("Suite", "M03CrossFunctional")]
        public async Task ExpiredPetSnapshot_RevertsWrongAnswerPenaltyShieldToApplyPenalty()
        {
            var user = await _dataBuilder.CreateUserAsync("expired_shield_user");
            var vocab = await _dataBuilder.CreateVocabularyAsync("ephemeral", "ngắn ngủi");
            var rewardPet = new Pet { Name = "Ember", Type = PetType.Ember, Rarity = PetRarity.Common };
            var buffPet = new Pet { Name = "Guardian", Type = PetType.Flora, Rarity = PetRarity.Rare };
            _context.Pets.AddRange(rewardPet, buffPet);
            await _context.SaveChangesAsync();

            var session = new LearningSession
            {
                UserId = user.Id,
                Type = SessionType.Learning,
                FlowVersion = QuestionFlowVersions.AdaptiveV5,
                StartTime = _timeProvider.UtcNow.AddHours(-25),
                EndTime = _timeProvider.UtcNow.AddHours(-24),
                PetId = rewardPet.Id,
                BuffPetId = buffPet.Id,
                CatchRate = 0.50,
                PetXpMultiplier = 1.4,
                PetCatchBonus = 0.15,
                PetHintShield = true,
                PetReducePenalty = true,
                PetEffectPolicyVersion = "PET-EFFECTS-1.0.0",
                PetEffectSnapshottedAtUtc = _timeProvider.UtcNow.AddHours(-25),
                PetEffectValidUntilUtc = _timeProvider.UtcNow.AddHours(-1),
                SessionVocabularies =
                [
                    new SessionVocabulary
                    {
                        VocabularyId = vocab.Id,
                        Order = 1,
                        CurrentStageIndex = 3, // GuidedRecall: FillInContext
                        IsCompleted = false
                    }
                ]
            };
            _context.LearningSessions.Add(session);
            await _context.SaveChangesAsync();

            var response = await _service.SubmitAnswerAsync(user.Id, session.Id, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = vocab.Id,
                QuestionType = QuestionType.FillInBlank,
                Variant = QuestionVariant.FillInContext,
                Answer = "completelywrongword",
                ResponseTimeSeconds = 4.0,
                HintCount = 0
            });

            response.IsCorrect.Should().BeFalse();
            response.CatchRate.Should().BeLessThan(0.50);
            response.AppliedPetEffects.Should().BeEmpty();
        }

        [Fact]
        [Trait("Suite", "M03CrossFunctional")]
        [Trait("Suite", "M04CrossFunctional")]
        public async Task CreateReviewingSession_ReviewV6_PinsModalitiesByMaturityAndPersistsFsrsShadowMetrics()
        {
            var user = await _dataBuilder.CreateUserAsync("review_v6_learner");

            var wEarly = await _dataBuilder.CreateVocabularyAsync("brisk", "nhanh nhen");
            wEarly.Description = "Move at a brisk pace before noon.";
            wEarly.PronunciationUrl = "https://cdn.example/brisk.mp3";

            var wInter = await _dataBuilder.CreateVocabularyAsync("lucid", "ro rang");
            wInter.Description = "She gave a lucid explanation.";
            wInter.PronunciationUrl = "https://cdn.example/lucid.mp3";

            var wMature = await _dataBuilder.CreateVocabularyAsync("serene", "thanh binh");
            wMature.Description = "The morning was serene.";
            wMature.PronunciationUrl = "https://cdn.example/serene.mp3";

            var pEarly = new UserVocabularyProgress
            {
                UserId = user.Id,
                VocabularyId = wEarly.Id,
                EasinessFactor = 2.5,
                Interval = 2,
                Repetition = 1,
                MemoryState = "Learning",
                FirstLearnedAt = _timeProvider.UtcNow.AddDays(-5),
                LastReviewedAt = _timeProvider.UtcNow.AddDays(-3),
                NextReviewTime = _timeProvider.UtcNow.AddDays(-1)
            };
            var pInter = new UserVocabularyProgress
            {
                UserId = user.Id,
                VocabularyId = wInter.Id,
                EasinessFactor = 2.5,
                Interval = 8,
                Repetition = 2,
                MemoryState = "Review",
                FirstLearnedAt = _timeProvider.UtcNow.AddDays(-18),
                LastReviewedAt = _timeProvider.UtcNow.AddDays(-10),
                NextReviewTime = _timeProvider.UtcNow.AddDays(-2),
                Difficulty = 4.9,
                Stability = 8.0
            };
            var pMature = new UserVocabularyProgress
            {
                UserId = user.Id,
                VocabularyId = wMature.Id,
                EasinessFactor = 2.6,
                Interval = 30,
                Repetition = 5,
                MemoryState = "Mastered",
                FirstLearnedAt = _timeProvider.UtcNow.AddDays(-65),
                LastReviewedAt = _timeProvider.UtcNow.AddDays(-35),
                NextReviewTime = _timeProvider.UtcNow.AddDays(-5),
                Difficulty = 3.8,
                Stability = 28.0
            };
            _context.UserVocabularyProgresses.AddRange(pEarly, pInter, pMature);
            await _context.SaveChangesAsync();

            var service = CreateService(
                pronunciationProvider: new FakePronunciationAssessmentProvider(),
                pronunciationOptions: Options.Create(new PronunciationOptions { Enabled = true }));

            var sessionDto = await service.CreateReviewingSessionAsync(user.Id);
            var persistedSession = await _context.LearningSessions
                .AsNoTracking()
                .SingleAsync(s => s.Id == sessionDto.Id);
            persistedSession.FlowVersion.Should().Be(QuestionFlowVersions.ReviewV6);

            var pinned = await _context.SessionVocabularies
                .AsNoTracking()
                .Where(sv => sv.LearningSessionId == sessionDto.Id)
                .ToDictionaryAsync(sv => sv.VocabularyId);

            pinned[wEarly.Id].InitialQuestionType.Should().Be(QuestionType.FillInBlank);
            pinned[wEarly.Id].InitialVariant.Should().Be(QuestionVariant.FillInContext);
            pinned[wInter.Id].InitialQuestionType.Should().Be(QuestionType.Listening);
            pinned[wInter.Id].InitialVariant.Should().Be(QuestionVariant.ListenAndType);
            pinned[wMature.Id].InitialQuestionType.Should().Be(QuestionType.Speaking);
            pinned[wMature.Id].InitialVariant.Should().Be(QuestionVariant.SpeakWord);

            // F5 reload yields identical questions and hides sample audio on Stage 0 Speaking
            var batch1 = (await service.GetSessionQuestionsAsync(user.Id, sessionDto.Id)).ToList();
            var batch2 = (await service.GetSessionQuestionsAsync(user.Id, sessionDto.Id)).ToList();
            batch2.Select(q => (q.VocabularyId, q.QuestionType, q.Variant, q.Phase))
                .Should().Equal(batch1.Select(q => (q.VocabularyId, q.QuestionType, q.Variant, q.Phase)));

            var qSpeak = batch1.Single(q => q.VocabularyId == wMature.Id);
            qSpeak.QuestionType.Should().Be(QuestionType.Speaking);
            qSpeak.Phase.Should().Be(QuestionPhase.InitialRecall);
            qSpeak.PronunciationUrl.Should().BeNull();

            var qListen = batch1.Single(q => q.VocabularyId == wInter.Id);
            qListen.QuestionType.Should().Be(QuestionType.Listening);
            qListen.PronunciationUrl.Should().Be("https://cdn.example/lucid.mp3");

            // Failing Listening at Stage 0 records FSRS shadow history & transitions Stage 0 -> 1 -> 2 FillInContext
            var failListen = await service.SubmitAnswerAsync(user.Id, sessionDto.Id, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = wInter.Id,
                QuestionType = QuestionType.Listening,
                Variant = QuestionVariant.ListenAndType,
                Answer = "completelywrong",
                ResponseTimeSeconds = 3.5,
                HintCount = 0
            });
            failListen.IsCorrect.Should().BeFalse();
            failListen.NewStageIndex.Should().Be(1);

            var history = await _context.VocabularyReviewHistories
                .AsNoTracking()
                .SingleAsync(h => h.VocabularyId == wInter.Id);
            history.FsrsRating.Should().Be(1);
            history.FsrsParameterVersion.Should().Be(FsrsAlgorithm.DefaultParameterVersion);
            history.FsrsDifficultyAfter.Should().NotBeNull();
            history.FsrsStabilityAfter.Should().BeGreaterThan(0);
            history.FsrsPredictedRetrievability.Should().NotBeNull();
            history.FsrsScheduledIntervalDays.Should().BeGreaterThanOrEqualTo(0);

            var updatedInter = await _context.UserVocabularyProgresses
                .AsNoTracking()
                .SingleAsync(p => p.UserId == user.Id && p.VocabularyId == wInter.Id);
            updatedInter.LastReviewedAt.Should().Be(_timeProvider.UtcNow);
            updatedInter.Difficulty.Should().Be(history.FsrsDifficultyAfter);
            updatedInter.Stability.Should().Be(history.FsrsStabilityAfter);

            // Advance Stage 1 Flashcard -> Stage 2 CorrectiveRecall must NOT repeat Listening
            await service.SubmitAnswerAsync(user.Id, sessionDto.Id, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = wInter.Id,
                QuestionType = QuestionType.Flashcard,
                Variant = QuestionVariant.StandardFlashcard,
                Answer = "lucid",
                ResponseTimeSeconds = 1.0,
                HintCount = 0
            });

            var correctiveBatch = (await service.GetSessionQuestionsAsync(user.Id, sessionDto.Id)).ToList();
            var qInterStage2 = correctiveBatch.Single(q => q.VocabularyId == wInter.Id);
            qInterStage2.Phase.Should().Be(QuestionPhase.CorrectiveRecall);
            qInterStage2.QuestionType.Should().Be(QuestionType.FillInBlank);
            qInterStage2.Variant.Should().Be(QuestionVariant.FillInContext);
        }

        [Fact]
        [Trait("Suite", "M03CrossFunctional")]
        [Trait("Suite", "M04CrossFunctional")]
        public async Task SubmitSpeakingAnswerAsync_ReviewV6Stage0NeedsPractice_PersistsSoftLapseGrade2AndFsrsAgain()
        {
            var user = await _dataBuilder.CreateUserAsync("review_v6_speak_user");
            var vocab = await _dataBuilder.CreateVocabularyAsync("serene", "thanh binh");
            vocab.Description = "The lake is serene.";
            vocab.PronunciationUrl = "https://cdn.example/serene.mp3";

            _context.UserVocabularyProgresses.Add(new UserVocabularyProgress
            {
                UserId = user.Id,
                VocabularyId = vocab.Id,
                EasinessFactor = 2.6,
                Interval = 30,
                Repetition = 5,
                MemoryState = "Mastered",
                FirstLearnedAt = _timeProvider.UtcNow.AddDays(-60),
                LastReviewedAt = _timeProvider.UtcNow.AddDays(-35),
                NextReviewTime = _timeProvider.UtcNow.AddDays(-5),
                Difficulty = 4.0,
                Stability = 25.0
            });
            await _context.SaveChangesAsync();

            var service = CreateService(
                pronunciationProvider: new FixedScorePronunciationProvider(60),
                pronunciationOptions: Options.Create(new PronunciationOptions { Enabled = true }));

            var sessionDto = await service.CreateReviewingSessionAsync(user.Id);
            var submissionId = Guid.NewGuid();
            var wavBuffer = CreateWavBytes();

            var firstSubmit = await service.SubmitSpeakingAnswerAsync(user.Id, sessionDto.Id, new SubmitSpeakingAnswerRequestDto
            {
                SubmissionId = submissionId,
                VocabularyId = vocab.Id,
                ResponseTimeSeconds = 2.4,
                AudioBytes = wavBuffer,
                AudioContentType = "audio/wav"
            });

            firstSubmit.AnswerOutcome.Should().Be(AnswerOutcome.NearMiss);
            firstSubmit.AllowImmediateRetry.Should().BeFalse();
            firstSubmit.NewStageIndex.Should().Be(1);

            var replay = await service.SubmitSpeakingAnswerAsync(user.Id, sessionDto.Id, new SubmitSpeakingAnswerRequestDto
            {
                SubmissionId = submissionId,
                VocabularyId = vocab.Id,
                ResponseTimeSeconds = 2.4,
                AudioBytes = wavBuffer,
                AudioContentType = "audio/wav"
            });

            replay.AttemptNumber.Should().Be(firstSubmit.AttemptNumber);
            replay.AnswerOutcome.Should().Be(AnswerOutcome.NearMiss);
            replay.AllowImmediateRetry.Should().BeFalse();

            var sv = await _context.SessionVocabularies
                .AsNoTracking()
                .SingleAsync(s => s.LearningSessionId == sessionDto.Id && s.VocabularyId == vocab.Id);
            sv.InitialRecallGrade.Should().Be(2);
            sv.InitialRecallGradeReason.Should().Be(ReviewGradeReason.NearMissInitialRecall);

            var history = await _context.VocabularyReviewHistories
                .AsNoTracking()
                .SingleAsync(h => h.VocabularyId == vocab.Id);
            history.Grade.Should().Be(2);
            history.FsrsRating.Should().Be(1);
            history.FsrsStabilityAfter.Should().BeGreaterThanOrEqualTo(0.01);
            history.FsrsStabilityAfter.Should().BeLessThan(25.0);

            var updatedProgress = await _context.UserVocabularyProgresses
                .AsNoTracking()
                .SingleAsync(p => p.UserId == user.Id && p.VocabularyId == vocab.Id);
            updatedProgress.MemoryState.Should().Be("Mastered");
            updatedProgress.Repetition.Should().Be(5);
            updatedProgress.Interval.Should().Be(30);
            updatedProgress.EasinessFactor.Should().Be(2.55);
            updatedProgress.NextReviewTime.Should().Be(_timeProvider.UtcNow.AddDays(7));
        }

        [Fact]
        [Trait("Suite", "M03CrossFunctional")]
        [Trait("Suite", "M04CrossFunctional")]
        public async Task LearningCompletion_MissedCatch_GrantsEffortCompensationAndPity_AndStreakFreezePersists()
        {
            var user = await _dataBuilder.CreateUserAsync("gamification_stage2_user");
            var vocab = await _dataBuilder.CreateVocabularyAsync("lantern", "den long");
            vocab.ExampleSentence = "We lit a red lantern.";
            var set = new VocabularySet { Title = "Stage 2 Set" };
            var epicPet = new Pet
            {
                Name = "LanternSpirit",
                Rarity = PetRarity.Epic,
                ImageUrl = "/pets/lantern.png"
            };
            _context.AddRange(set, epicPet);
            await _context.SaveChangesAsync();

            _context.UserVocabularySets.Add(new UserVocabularySet { UserId = user.Id, VocabularySetId = set.Id });
            _context.SetVocabularies.Add(new SetVocabulary { VocabularySetId = set.Id, VocabularyId = vocab.Id, Order = 1 });
            await _context.SaveChangesAsync();

            var realPetService = new UserOwnedPetService(
                _unitOfWork,
                new FakeActivityLogService(),
                NullLogger<UserOwnedPetService>.Instance);
            var service = CreateService(
                rewardService: new FakeSetRewardPetService(epicPet),
                durableActivity: true,
                userOwnedPetService: realPetService);

            var sessionDto = await service.CreateLearningSessionAsync(user.Id, set.Id);

            // Force zero catch probability so catch always misses and triggers Effort Compensation + Pity
            var sessionEntity = await _context.LearningSessions.SingleAsync(s => s.Id == sessionDto.Id);
            sessionEntity.CatchRate = 0.0;
            var sessionItem = await _context.SessionVocabularies.SingleAsync(sv => sv.LearningSessionId == sessionDto.Id);
            sessionItem.IsCompleted = true;
            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();

            var completion = (CompleteLearningSessionResponseDto)await service.CompleteSessionAsync(user.Id, sessionDto.Id, SessionType.Learning);
            completion.IsPetRewardGranted.Should().BeFalse();
            completion.GrowthMaterialEarned.Should().Be(15);
            completion.CurrentGrowthMaterialBalance.Should().Be(15);
            completion.NextPityCatchBonus.Should().Be(0.10);

            // Grant additional 15 compensation -> balance 30, then buy 1 Streak Freeze via UserService
            var secondGrant = await realPetService.GrantEffortCompensationAsync(
                user.Id, epicPet.Id, PetRarity.Epic, "M03", "manual-test-comp");
            secondGrant.CurrentMaterialBalance.Should().Be(30);

            var userService = new UserService(
                _unitOfWork,
                new FakeActivityLogService(),
                NullLogger<UserService>.Instance,
                _timeProvider);
            var purchase = await userService.PurchaseStreakFreezeAsync(user.Id);
            purchase.StreakFreezeCount.Should().Be(1);
            purchase.GrowthMaterialBalance.Should().Be(0);

            // Advance 2 days in UTC+7 -> single missed yesterday consumes the freeze automatically
            _timeProvider.UtcNow = _timeProvider.UtcNow.AddDays(2);
            var profile = await userService.GetUserByIdAsync(user.Id);
            profile.WasStreakProtectedYesterday.Should().BeTrue();
            profile.StreakFreezeCount.Should().Be(0);
            profile.StreakDays.Should().Be(2);
            (await _context.UserStreakFreezeHistories.CountAsync(h => h.UserId == user.Id)).Should().Be(1);

            // Next learning session for same set starts with persisted PityCatchBonus >= 0.10
            var vocab2 = await _dataBuilder.CreateVocabularyAsync("aurora", "cuc quang");
            _context.SetVocabularies.Add(new SetVocabulary { VocabularySetId = set.Id, VocabularyId = vocab2.Id, Order = 2 });
            await _context.SaveChangesAsync();

            var nextSession = await service.CreateLearningSessionAsync(user.Id, set.Id);
            var persistedNext = await _context.LearningSessions.AsNoTracking().SingleAsync(s => s.Id == nextSession.Id);
            persistedNext.PityCatchBonus.Should().Be(0.10);

            // Verify SRSService.GetDueVocabulariesAsync includes Meaning & MemoryState
            var dueProgress = await _context.UserVocabularyProgresses.SingleOrDefaultAsync(p => p.UserId == user.Id && p.VocabularyId == vocab.Id);
            if (dueProgress is null)
            {
                dueProgress = new UserVocabularyProgress
                {
                    UserId = user.Id,
                    VocabularyId = vocab.Id,
                    EasinessFactor = 2.5,
                    Interval = 6,
                    Repetition = 2,
                    MemoryState = "Review",
                    FirstLearnedAt = _timeProvider.UtcNow.AddDays(-10),
                    LastReviewedAt = _timeProvider.UtcNow.AddDays(-6),
                    NextReviewTime = _timeProvider.UtcNow.AddHours(-2)
                };
                _context.UserVocabularyProgresses.Add(dueProgress);
                await _context.SaveChangesAsync();
            }

            var srsService = new SRSService(
                _unitOfWork,
                _srsAlgorithm,
                NullLogger<SRSService>.Instance,
                _timeProvider,
                new FakeSrsAlgorithmSettingsProvider(),
                fsrsAlgorithm: new FsrsAlgorithm());
            var dueList = (await srsService.GetDueVocabulariesAsync(user.Id, limit: 5)).ToList();
            dueList.Should().Contain(d => d.VocabularyId == vocab.Id && d.Meaning == "den long" && !string.IsNullOrEmpty(d.MemoryState));
        }

        private sealed class FixedScorePronunciationProvider(double score) : IPronunciationAssessmentProvider
        {
            public string Name => "Stub";
            public string Version => "1.0";
            public bool RequiresEgressGuard => false;

            public Task<PronunciationAssessmentOutput> AssessAsync(
                ReadOnlyMemory<byte> audio,
                string contentType,
                string referenceText,
                string targetAccent,
                CancellationToken ct = default) =>
                Task.FromResult(new PronunciationAssessmentOutput
                {
                    PronunciationScore = score,
                    AccuracyScore = score,
                    FluencyScore = score,
                    CompletenessScore = 80,
                    Confidence = 0.9
                });
        }

        private static byte[] CreateWavBytes()
        {
            var wavBuffer = new byte[44 + 320];
            "RIFF"u8.CopyTo(wavBuffer.AsSpan(0, 4));
            BinaryPrimitives.WriteUInt32LittleEndian(wavBuffer.AsSpan(4, 4), (uint)(wavBuffer.Length - 8));
            "WAVE"u8.CopyTo(wavBuffer.AsSpan(8, 4));
            "fmt "u8.CopyTo(wavBuffer.AsSpan(12, 4));
            BinaryPrimitives.WriteUInt32LittleEndian(wavBuffer.AsSpan(16, 4), 16);
            BinaryPrimitives.WriteUInt16LittleEndian(wavBuffer.AsSpan(20, 2), 1);
            BinaryPrimitives.WriteUInt16LittleEndian(wavBuffer.AsSpan(22, 2), 1);
            BinaryPrimitives.WriteUInt32LittleEndian(wavBuffer.AsSpan(24, 4), 16000);
            BinaryPrimitives.WriteUInt32LittleEndian(wavBuffer.AsSpan(28, 4), 32000);
            BinaryPrimitives.WriteUInt16LittleEndian(wavBuffer.AsSpan(32, 2), 2);
            BinaryPrimitives.WriteUInt16LittleEndian(wavBuffer.AsSpan(34, 2), 16);
            "data"u8.CopyTo(wavBuffer.AsSpan(36, 4));
            BinaryPrimitives.WriteUInt32LittleEndian(wavBuffer.AsSpan(40, 4), 320);
            return wavBuffer;
        }
    }
}
