using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using System.Buffers.Binary;
using WordSoul.Application.Common;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.AnswerRecord;
using WordSoul.Application.DTOs.LearningSession;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.DTOs.SRS;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Learning.InitialRecall;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Application.Learning.ReviewOutcome;
using WordSoul.Application.Models;
using WordSoul.Application.Policies;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services
{
    /// <summary>
    /// Unit tests cho LearningSessionService.
    /// Tập trung vào: validation, early-exit branches, key business logic.
    /// Orchestration phức tạp (happy-path full flow) được bao phủ bởi IntegrationTests.
    /// </summary>
    [Trait("Suite", "M03CrossFunctional")]
    public class LearningSessionServiceTests
    {
        private static readonly DateTime FakeNow =
            new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc);

        public static TheoryData<SessionType, int, QuestionType> CurrentQuestionFlowCases => new()
        {
            { SessionType.Learning, 0, QuestionType.Flashcard },
            { SessionType.Learning, 1, QuestionType.FillInBlank },
            { SessionType.Learning, 2, QuestionType.MultipleChoice },
            { SessionType.Learning, 3, QuestionType.Listening },
            { SessionType.Review, 0, QuestionType.Flashcard },
            { SessionType.Review, 1, QuestionType.FillInBlank },
            { SessionType.Review, 2, QuestionType.MultipleChoice },
            { SessionType.Review, 3, QuestionType.Listening }
        };

        public static TheoryData<int, QuestionType, string, bool> CurrentAnswerEvaluationCases => new()
        {
            { 0, QuestionType.Flashcard, "anything", true },
            { 1, QuestionType.FillInBlank, "  EPHEMERAL  ", true },
            { 2, QuestionType.MultipleChoice, "Ephemeral", true },
            { 2, QuestionType.MultipleChoice, "ephemeral", true },
            { 2, QuestionType.MultipleChoice, "Ｅｐｈｅｍｅｒａｌ", true },
            { 3, QuestionType.Listening, "  EPHEMERAL  ", true }
        };

        public static TheoryData<int, QuestionType, bool> VersionedReviewQuestionFlowCases => new()
        {
            { 0, QuestionType.FillInBlank, false },
            { 1, QuestionType.Flashcard, true },
            { 2, QuestionType.Listening, true }
        };

        // ─── Inline ITimeProvider ─────────────────────────────────────────
        private sealed class FixedTime : ITimeProvider
        {
            public DateTime UtcNow => FakeNow;
        }

        // ─── All mock dependencies in one record ──────────────────────────
        private record Deps(
            Mock<IUnitOfWork> Uow,
            Mock<ILearningSessionRepository> SessionRepo,
            Mock<ISessionVocabularyRepository> SessionVocabRepo,
            Mock<IAnswerRecordRepository> AnswerRecordRepo,
            Mock<IUserVocabularySetRepository> UserVocabSetRepo,
            Mock<IVocabularySetRepository> VocabSetRepo,
            Mock<ISetVocabularyRepository> SetVocabRepo,
            Mock<IUserVocabularyProgressRepository> ProgressRepo,
            Mock<ISRSService> SrsService,
            Mock<ISetRewardPetService> RewardPetService,
            Mock<IPetBuffService> PetBuffService,
            Mock<IPetEffectCatalogService> PetEffectCatalogService,
            Mock<IUserOwnedPetService> UserOwnedPetService,
            Mock<IDailyQuestService> DailyQuestService,
            Mock<IGymLeaderService> GymLeaderService,
            Mock<IActivityLogService> ActivityLogService,
            Mock<IDbContextTransaction> Transaction);

        // ─── Factory helper ───────────────────────────────────────────────
        private static (LearningSessionService service, Deps deps) CreateService(
            IPronunciationAssessmentProvider? pronunciationProvider = null,
            ISpeechProviderGuard? speechProviderGuard = null,
            IOptions<PronunciationOptions>? pronunciationOptions = null)
        {
            var uowMock = new Mock<IUnitOfWork>();
            var sessionRepo = new Mock<ILearningSessionRepository>();
            var sessionVocabRepo = new Mock<ISessionVocabularyRepository>();
            var answerRecordRepo = new Mock<IAnswerRecordRepository>();
            var userVocabSetRepo = new Mock<IUserVocabularySetRepository>();
            var vocabSetRepo = new Mock<IVocabularySetRepository>();
            var setVocabRepo = new Mock<ISetVocabularyRepository>();
            var progressRepo = new Mock<IUserVocabularyProgressRepository>();
            var transaction = new Mock<IDbContextTransaction>();

            // Wire IUnitOfWork properties
            uowMock.SetupGet(x => x.LearningSession).Returns(sessionRepo.Object);
            uowMock.SetupGet(x => x.SessionVocabulary).Returns(sessionVocabRepo.Object);
            uowMock.SetupGet(x => x.AnswerRecord).Returns(answerRecordRepo.Object);
            answerRecordRepo
                .Setup(x => x.GetAnswerRecordsForSessionAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<AnswerRecord>());
            uowMock.SetupGet(x => x.UserVocabularySet).Returns(userVocabSetRepo.Object);
            uowMock.SetupGet(x => x.VocabularySet).Returns(vocabSetRepo.Object);
            uowMock.SetupGet(x => x.SetVocabulary).Returns(setVocabRepo.Object);
            uowMock.SetupGet(x => x.UserVocabularyProgress).Returns(progressRepo.Object);
            uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                   .ReturnsAsync(1);
            uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(transaction.Object);
            uowMock.Setup(x => x.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, It.IsAny<CancellationToken>()))
                .ReturnsAsync(transaction.Object);
            vocabSetRepo
                .Setup(x => x.GetVocabularySetByIdAsync(
                    It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((int id, CancellationToken _) => new VocabularySet
                {
                    Id = id,
                    Title = $"Set {id}",
                    IsActive = true,
                    IsPublic = true
                });

            var srsService = new Mock<ISRSService>();
            var rewardPetService = new Mock<ISetRewardPetService>();
            var petBuffService = new Mock<IPetBuffService>();
            var petEffectCatalogService = new Mock<IPetEffectCatalogService>();
            var userOwnedPetService = new Mock<IUserOwnedPetService>();
            var dailyQuestService = new Mock<IDailyQuestService>();
            var gymLeaderService = new Mock<IGymLeaderService>();
            var activityLogService = new Mock<IActivityLogService>();
            var sysConfig = new Mock<ISystemConfigurationService>();

            // Setup sysConfig to return default values
            sysConfig
                .Setup(s => s.GetValueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((string key, int defaultValue, CancellationToken ct) => defaultValue);
            sysConfig
                .Setup(s => s.GetValueAsync(It.IsAny<string>(), It.IsAny<double>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((string key, double defaultValue, CancellationToken ct) => defaultValue);

            // Default: pet buff returns null (no active buff)
            petBuffService
                .Setup(s => s.GetActivePetBuffAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((PetBuffDto?)null);
            petEffectCatalogService
                .Setup(s => s.ComposeAsync(It.IsAny<ComposePetEffectsRequestDto>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ComposePetEffectsRequestDto request, CancellationToken _) =>
                    new PetEffectCompositionDto
                    {
                        ContractVersion = PetEffectCombinationPolicy.ContractVersion,
                        PolicyVersion = "PET-EFFECTS-1.0.0",
                        ConsumerModule = request.ConsumerModule,
                        Effects = request.RequiredEffectCodes
                            .Concat(request.Contributions.Select(x => x.EffectCode))
                            .Distinct(StringComparer.Ordinal)
                            .Select(code => TestComposedEffect(
                                code,
                                request.Contributions.SingleOrDefault(x => x.EffectCode == code)?.Value))
                            .ToList()
                    });

            // Default: activity log fire-and-forget, no throw
            activityLogService
                .Setup(s => s.TrackStartLearningSessionAsync(
                    It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            activityLogService
                .Setup(s => s.TrackFinishLearningSessionAsync(
                    It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            activityLogService
                .Setup(s => s.TrackVocabularyReviewedAsync(
                    It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var service = new LearningSessionService(
                uowMock.Object,
                new Mock<ILogger<LearningSessionService>>().Object,
                userOwnedPetService.Object,
                new Mock<IUserVocabularyProgressService>().Object,
                activityLogService.Object,
                rewardPetService.Object,
                srsService.Object,
                dailyQuestService.Object,
                petBuffService.Object,
                petEffectCatalogService.Object,
                new FixedTime(),
                gymLeaderService.Object,
                sysConfig.Object,
                CreateQuestionFlowResolver(),
                CreateInitialRecallRecorder(),
                new Mock<IReviewOutcomeProcessor>().Object,
                pronunciationProvider,
                speechProviderGuard,
                pronunciationOptions);

            var deps = new Deps(
                uowMock, sessionRepo, sessionVocabRepo, answerRecordRepo,
                userVocabSetRepo, vocabSetRepo, setVocabRepo, progressRepo,
                srsService, rewardPetService, petBuffService, petEffectCatalogService,
                userOwnedPetService, dailyQuestService, gymLeaderService,
                activityLogService, transaction);

            return (service, deps);
        }

        private static ComposedPetEffectDto TestComposedEffect(string code, decimal? value) => code switch
        {
            PetContextSnapshotPolicy.LearningXpMultiplier => new ComposedPetEffectDto
            {
                EffectCode = code,
                Unit = "MULTIPLIER",
                Value = value ?? 1m,
                MinimumValue = 1m,
                MaximumValue = 1.4m,
                ApplicationOrder = 100,
                MissingBehavior = "USE_BASELINE"
            },
            PetContextSnapshotPolicy.CatchRateBonus => new ComposedPetEffectDto
            {
                EffectCode = code,
                Unit = "RATIO_DELTA",
                Value = value ?? 0m,
                MinimumValue = 0m,
                MaximumValue = 0.2m,
                ApplicationOrder = 200,
                MissingBehavior = "NO_EFFECT"
            },
            PetContextSnapshotPolicy.SessionHintShield => new ComposedPetEffectDto
            {
                EffectCode = code,
                Unit = "COUNT",
                Value = value ?? 0m,
                MinimumValue = 0m,
                MaximumValue = 1m,
                ApplicationOrder = 300,
                MissingBehavior = "NO_EFFECT"
            },
            PetContextSnapshotPolicy.WrongAnswerPenaltyShield => new ComposedPetEffectDto
            {
                EffectCode = code,
                Unit = "COUNT",
                Value = value ?? 0m,
                MinimumValue = 0m,
                MaximumValue = 1m,
                ApplicationOrder = 400,
                MissingBehavior = "NO_EFFECT"
            },
            _ => throw new InvalidOperationException($"Unknown test pet effect code: {code}")
        };

        private static IQuestionFlowResolver CreateQuestionFlowResolver() =>
            new QuestionFlowResolver(
                new LegacyQuestionFlowPolicy(),
                new LearningQuestionFlowPolicy(),
                new ReviewQuestionFlowPolicy(),
                new AdaptiveLearningFlowPolicy(),
                new AdaptiveSpeakingLearningFlowPolicy(),
                new AdaptiveLearningV5FlowPolicy());

        private static IInitialRecallRecorder CreateInitialRecallRecorder() =>
            new InitialRecallRecorder(new InitialRecallGradingPolicy());

        // ──────────────────────────────────────────────────────────────────
        #region CreateLearningSessionAsync — Validation
        // ──────────────────────────────────────────────────────────────────

        [Fact]
        public async Task CreateLearningSession_UserId_Zero_ThrowsArgumentException()
        {
            var (service, _) = CreateService();

            Func<Task> act = () => service.CreateLearningSessionAsync(userId: 0, setId: 1);

            await act.Should().ThrowAsync<ArgumentException>()
                .WithMessage("*UserId*");
        }

        [Fact]
        public async Task CreateLearningSession_SetId_Zero_ThrowsArgumentException()
        {
            var (service, _) = CreateService();

            Func<Task> act = () => service.CreateLearningSessionAsync(userId: 1, setId: 0);

            await act.Should().ThrowAsync<ArgumentException>()
                .WithMessage("*VocabularySetId*");
        }

        // ──────────────────────────────────────────────────────────────────
        #endregion

        // ──────────────────────────────────────────────────────────────────
        #region CreateLearningSessionAsync — Business Logic
        // ──────────────────────────────────────────────────────────────────

        [Fact]
        public async Task CreateLearningSession_ExistingUncompletedSession_ReturnsExisting()
        {
            // ARRANGE
            var (service, deps) = CreateService();

            var existingSession = new LearningSession
            {
                Id = 42,
                UserId = 1,
                IsCompleted = false,
                PetId = 7,
                CatchRate = 0.6,
                PetXpMultiplier = 1.0,
                BuffPetId = 7,
                BuffName = "Blaze",
                PetSnapshotContractVersion = PetContextSnapshotPolicy.Version,
                PetEffectPolicyVersion = "PET-EFFECTS-1.0.0",
                PetEffectCompositionVersion = PetEffectCombinationPolicy.ContractVersion,
                PetEffectSnapshottedAtUtc = FakeNow.AddMinutes(-10),
                PetEffectValidUntilUtc = FakeNow.AddMinutes(50),
                SessionVocabularies =
                [
                    new SessionVocabulary { VocabularyId = 10 },
                    new SessionVocabulary { VocabularyId = 11 }
                ]
            };

            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionUnCompletedForUserAsync(1, 1, default))
                .ReturnsAsync(existingSession);
            deps.AnswerRecordRepo
                .Setup(r => r.GetCorrectAnswerRecordNumberFromSession(42, default))
                .ReturnsAsync(3);

            // ACT
            var result = await service.CreateLearningSessionAsync(userId: 1, setId: 1);

            // ASSERT — return existing session, NOT create a new one
            result.Id.Should().Be(42);
            result.VocabularyIds.Should().BeEquivalentTo(new[] { 10, 11 });
            result.CurrentCorrectAnswered.Should().Be(3);
            result.BuffPetId.Should().Be(7);
            result.BuffName.Should().Be("Blaze");
            result.PetSnapshotContractVersion.Should().Be(PetContextSnapshotPolicy.Version);
            result.PetEffectPolicyVersion.Should().Be("PET-EFFECTS-1.0.0");
            result.PetEffectSnapshottedAtUtc.Should().Be(FakeNow.AddMinutes(-10));
            deps.PetBuffService.Verify(
                x => x.GetActivePetBuffAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateLearningSession_UserDoesNotOwnSet_ThrowsInvalidOperation()
        {
            // ARRANGE
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionUnCompletedForUserAsync(1, 1, default))
                .ReturnsAsync((LearningSession?)null);
            deps.UserVocabSetRepo
                .Setup(r => r.GetUserVocabularySetAsync(1, 1, default))
                .ReturnsAsync((UserVocabularySet?)null);

            // ACT
            Func<Task> act = () => service.CreateLearningSessionAsync(userId: 1, setId: 1);

            // ASSERT
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*doesn't exist*");
        }

        [Fact]
        [Trait("Suite", "M02CrossFunctional")]
        public async Task CreateLearningSession_RecalledSet_BlocksNewSessionButDoesNotDeleteHistory()
        {
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionUnCompletedForUserAsync(1, 1, default))
                .ReturnsAsync((LearningSession?)null);
            deps.UserVocabSetRepo
                .Setup(r => r.GetUserVocabularySetAsync(1, 1, default))
                .ReturnsAsync(new UserVocabularySet
                {
                    UserId = 1,
                    VocabularySetId = 1,
                    TotalCompletedSession = 4
                });
            deps.VocabSetRepo
                .Setup(r => r.GetVocabularySetByIdAsync(1, default))
                .ReturnsAsync(new VocabularySet
                {
                    Id = 1,
                    Title = "Recalled set",
                    IsActive = false,
                    IsPublic = true
                });

            var act = () => service.CreateLearningSessionAsync(1, 1);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*recalled*");
            deps.UserVocabSetRepo.Verify(
                r => r.UpdateUserVocabularySetAsync(
                    It.IsAny<UserVocabularySet>(), It.IsAny<CancellationToken>()),
                Times.Never);
            deps.SetVocabRepo.Verify(
                r => r.GetUnlearnedVocabulariesFromSetAsync(
                    It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateLearningSession_NoUnlearnedVocabularies_ThrowsInvalidOperation()
        {
            // ARRANGE
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionUnCompletedForUserAsync(1, 1, default))
                .ReturnsAsync((LearningSession?)null);
            deps.UserVocabSetRepo
                .Setup(r => r.GetUserVocabularySetAsync(1, 1, default))
                .ReturnsAsync(new UserVocabularySet { UserId = 1, VocabularySetId = 1 });
            deps.SetVocabRepo
                .Setup(r => r.GetUnlearnedVocabulariesFromSetAsync(1, 1, It.IsAny<int>(), default))
                .ReturnsAsync(Enumerable.Empty<Vocabulary>());

            // ACT
            Func<Task> act = () => service.CreateLearningSessionAsync(userId: 1, setId: 1);

            // ASSERT
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*No unlearned vocabularies*");
        }

        [Fact]
        public async Task CreateLearningSession_NoPetInSet_ThrowsInvalidOperation()
        {
            // ARRANGE
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionUnCompletedForUserAsync(1, 1, default))
                .ReturnsAsync((LearningSession?)null);
            deps.UserVocabSetRepo
                .Setup(r => r.GetUserVocabularySetAsync(1, 1, default))
                .ReturnsAsync(new UserVocabularySet { UserId = 1, VocabularySetId = 1 });
            deps.SetVocabRepo
                .Setup(r => r.GetUnlearnedVocabulariesFromSetAsync(1, 1, It.IsAny<int>(), default))
                .ReturnsAsync(new[] { new Vocabulary { Id = 5, Word = "test" } });
            deps.RewardPetService
                .Setup(s => s.SelectRewardPetAsync(1, It.IsAny<int>(), default))
                .ReturnsAsync((PetRewardSelection?)null);

            // ACT
            Func<Task> act = () => service.CreateLearningSessionAsync(userId: 1, setId: 1);

            // ASSERT
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*No pets available*");
        }

        [Fact]
        public async Task CreateLearningSession_NewSession_StartsAtInitialStage()
        {
            var (service, deps) = CreateService();
            LearningSession? createdSession = null;
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionUnCompletedForUserAsync(1, 1, default))
                .ReturnsAsync((LearningSession?)null);
            deps.UserVocabSetRepo
                .Setup(r => r.GetUserVocabularySetAsync(1, 1, default))
                .ReturnsAsync(new UserVocabularySet
                {
                    UserId = 1,
                    VocabularySetId = 1
                });
            deps.SetVocabRepo
                .Setup(r => r.GetUnlearnedVocabulariesFromSetAsync(
                    1,
                    1,
                    It.IsAny<int>(),
                    default))
                .ReturnsAsync(new[]
                {
                    new Vocabulary { Id = 10, Word = "Ephemeral", Meaning = "temporary" }
                });
            deps.RewardPetService
                .Setup(s => s.SelectRewardPetAsync(1, 0, default))
                .ReturnsAsync(new PetRewardSelection(
                    new Pet
                    {
                        Id = 7,
                        Name = "FlowPet",
                        Rarity = PetRarity.Common
                    },
                    4,
                    SetRewardPetService.PolicyVersion,
                    new string('a', 64),
                    "[{\"petId\":7}]",
                    0.2,
                    1.0,
                    new DateTime(2026, 8, 30, 10, 30, 0, DateTimeKind.Utc)));
            deps.PetBuffService
                .Setup(s => s.GetActivePetBuffAsync(1, default))
                .ReturnsAsync(new PetBuffDto
                {
                    PetId = 3,
                    BuffName = "Blaze",
                    BuffDescription = "+10% XP",
                    BuffIcon = "🔥",
                    XpMultiplier = 1.1
                });
            deps.SessionRepo
                .Setup(r => r.CreateLearningSessionAsync(
                    It.IsAny<LearningSession>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((LearningSession session, CancellationToken _) =>
                {
                    session.Id = 42;
                    createdSession = session;
                    return session;
                });

            var result = await service.CreateLearningSessionAsync(1, 1);

            result.Id.Should().Be(42);
            createdSession.Should().NotBeNull();
            createdSession!.FlowVersion.Should().Be(QuestionFlowVersions.AdaptiveV5);
            createdSession.SessionVocabularies.Should().ContainSingle();
            createdSession.SessionVocabularies.Single().ContentSnapshotJson.Should().Contain("Ephemeral");
            createdSession.SessionVocabularies.Single().ContentRevisionDigest.Should().HaveLength(64);
            createdSession.PetRewardConfigVersion.Should().Be(4);
            createdSession.PetRewardPolicyVersion.Should().Be(SetRewardPetService.PolicyVersion);
            createdSession.PetRewardConfigDigest.Should().Be(new string('a', 64));
            createdSession.PetRewardConfigSnapshotJson.Should().Be("[{\"petId\":7}]");
            createdSession.PetRewardRoll.Should().Be(0.2);
            createdSession.PetRewardTotalWeight.Should().Be(1.0);
            createdSession.PetRewardSelectedAtUtc.Should().Be(
                new DateTime(2026, 8, 30, 10, 30, 0, DateTimeKind.Utc));
            createdSession.BuffPetId.Should().Be(3);
            createdSession.PetSnapshotContractVersion.Should().Be(PetContextSnapshotPolicy.Version);
            createdSession.PetEffectPolicyVersion.Should().Be("PET-EFFECTS-1.0.0");
            createdSession.PetEffectCompositionVersion.Should().Be(PetEffectCombinationPolicy.ContractVersion);
            createdSession.PetEffectSnapshottedAtUtc.Should().Be(FakeNow);
            createdSession.PetEffectValidUntilUtc.Should().Be(FakeNow.AddHours(24));
            result.PetEffectPolicyVersion.Should().Be("PET-EFFECTS-1.0.0");
            result.PetXpMultiplier.Should().BeApproximately(1.1, 0.0001);
            deps.PetEffectCatalogService.Verify(service => service.ComposeAsync(
                It.Is<ComposePetEffectsRequestDto>(request =>
                    request.PolicyVersion == null &&
                    request.RequiredEffectCodes.Count == 4 &&
                    request.Contributions.All(item => item.SourceKey == "ACTIVE-PET:3")),
                It.IsAny<CancellationToken>()), Times.Once);
            createdSession.SessionVocabularies.Should().ContainSingle()
                .Which.CurrentStageIndex.Should().Be(0);
        }

        #endregion

        // ──────────────────────────────────────────────────────────────────
        #region CreateReviewingSessionAsync — Validation & Logic
        // ──────────────────────────────────────────────────────────────────

        [Fact]
        public async Task CreateReviewingSession_UserId_Zero_ThrowsArgumentException()
        {
            var (service, _) = CreateService();

            Func<Task> act = () => service.CreateReviewingSessionAsync(userId: 0);

            await act.Should().ThrowAsync<ArgumentException>()
                .WithMessage("*UserId*");
        }

        [Fact]
        public async Task CreateReviewingSession_NoDueVocabularies_ThrowsInvalidOperation()
        {
            // ARRANGE
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetExistingReviewSessionUnCompletedForUserAsync(1, default))
                .ReturnsAsync((LearningSession?)null);
            deps.SrsService
                .Setup(s => s.GetDueVocabulariesAsync(1, It.IsAny<int>(), default))
                .ReturnsAsync(new List<VocabularyDueDto>());

            // ACT
            Func<Task> act = () => service.CreateReviewingSessionAsync(userId: 1);

            // ASSERT
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*No vocabularies due*");
        }

        [Fact]
        public async Task CreateReviewingSession_ExistingUncompletedSession_ReturnsExisting()
        {
            // ARRANGE
            var (service, deps) = CreateService();

            var existingSession = new LearningSession
            {
                Id = 99,
                UserId = 1,
                IsCompleted = false,
                PetId = null,
                CatchRate = null,
                SessionVocabularies = [new SessionVocabulary { VocabularyId = 20 }]
            };
            deps.SessionRepo
                .Setup(r => r.GetExistingReviewSessionUnCompletedForUserAsync(1, default))
                .ReturnsAsync(existingSession);
            deps.AnswerRecordRepo
                .Setup(r => r.GetCorrectAnswerRecordNumberFromSession(99, default))
                .ReturnsAsync(0);

            // ACT
            var result = await service.CreateReviewingSessionAsync(userId: 1);

            // ASSERT
            result.Id.Should().Be(99);
            result.IsCompleted.Should().BeFalse();
        }

        #endregion

        // ──────────────────────────────────────────────────────────────────
        #region CompleteSessionAsync — Validation & Logic
        // ──────────────────────────────────────────────────────────────────

        [Fact]
        public async Task CompleteSession_UserId_Zero_ThrowsArgumentException()
        {
            var (service, _) = CreateService();

            Func<Task> act = () =>
                service.CompleteSessionAsync(userId: 0, sessionId: 1, SessionType.Learning);

            await act.Should().ThrowAsync<ArgumentException>()
                .WithMessage("*UserId*");
        }

        [Fact]
        public async Task CompleteSession_SessionId_Zero_ThrowsArgumentException()
        {
            var (service, _) = CreateService();

            Func<Task> act = () =>
                service.CompleteSessionAsync(userId: 1, sessionId: 0, SessionType.Learning);

            await act.Should().ThrowAsync<ArgumentException>()
                .WithMessage("*SessionId*");
        }

        [Fact]
        public async Task CompleteSession_SessionNotFoundOrWrongUser_ThrowsUnauthorizedAccess()
        {
            // ARRANGE — session belongs to a different user
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession { Id = 1, UserId = 999, IsCompleted = false });

            // ACT
            Func<Task> act = () =>
                service.CompleteSessionAsync(userId: 1, sessionId: 1, SessionType.Learning);

            // ASSERT
            await act.Should().ThrowAsync<UnauthorizedAccessException>();
        }

        [Fact]
        public async Task CompleteSession_SessionAlreadyCompleted_ThrowsInvalidOperation()
        {
            // ARRANGE
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession { Id = 1, UserId = 1, IsCompleted = true });

            // ACT
            Func<Task> act = () =>
                service.CompleteSessionAsync(userId: 1, sessionId: 1, SessionType.Learning);

            // ASSERT
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*already completed*");
        }

        [Fact]
        public async Task CompleteSession_EndpointTypeDoesNotMatchStoredType_ThrowsInvalidOperation()
        {
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession
                {
                    Id = 1,
                    UserId = 1,
                    Type = SessionType.Learning,
                    IsCompleted = false
                });

            Func<Task> act = () =>
                service.CompleteSessionAsync(userId: 1, sessionId: 1, SessionType.Review);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*Session type mismatch*");
            deps.SessionVocabRepo.Verify(
                r => r.GetSessionVocabulariesBySessionIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task CompleteSession_NotAllVocabsCompleted_ThrowsInvalidOperation()
        {
            // ARRANGE
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession { Id = 1, UserId = 1, IsCompleted = false });
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync(new List<SessionVocabulary>
                {
                    new() { VocabularyId = 1, IsCompleted = true },
                    new() { VocabularyId = 2, IsCompleted = false }  // NOT yet done
                });

            // ACT
            Func<Task> act = () =>
                service.CompleteSessionAsync(userId: 1, sessionId: 1, SessionType.Learning);

            // ASSERT
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*Not all vocabularies*");
        }

        [Fact]
        [Trait("Suite", "M02CrossFunctional")]
        public async Task CompleteSession_RecalledSet_PreservesCompletionButBlocksAllRewards()
        {
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession
                {
                    Id = 1,
                    UserId = 1,
                    Type = SessionType.Learning,
                    VocabularySetId = 9,
                    PetId = 7,
                    CatchRate = 0.25,
                    IsCompleted = false
                });
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync([new SessionVocabulary { VocabularyId = 5, IsCompleted = true }]);
            deps.VocabSetRepo
                .Setup(r => r.GetVocabularySetByIdAsync(9, default))
                .ReturnsAsync(new VocabularySet
                {
                    Id = 9,
                    Title = "Recalled set",
                    IsActive = false,
                    IsPublic = false
                });
            deps.UserVocabSetRepo
                .Setup(r => r.GetUserVocabularySetAsync(1, 9, default))
                .ReturnsAsync(new UserVocabularySet
                {
                    UserId = 1,
                    VocabularySetId = 9,
                    TotalCompletedSession = 2
                });
            deps.SetVocabRepo
                .Setup(r => r.GetUnlearnedVocabulariesFromSetAsync(1, 9, 1, default))
                .ReturnsAsync([]);
            var userRepository = new Mock<IUserRepository>();
            userRepository
                .Setup(x => x.GetUserByIdAsync(1, default))
                .ReturnsAsync(new User { Id = 1, Email = "learner@example.test" });
            deps.Uow.SetupGet(x => x.User).Returns(userRepository.Object);
            var userOwnedPetRepository = new Mock<IUserOwnedPetRepository>();
            userOwnedPetRepository
                .Setup(x => x.GetActiveOwnedPetByUserIdAsync(1, default))
                .ReturnsAsync((UserOwnedPet?)null);
            deps.Uow.SetupGet(x => x.UserOwnedPet).Returns(userOwnedPetRepository.Object);
            deps.DailyQuestService
                .Setup(x => x.UpdateQuestProgressAsync(1, QuestType.Learn, 1, null, default))
                .Returns(Task.CompletedTask);
            deps.GymLeaderService
                .Setup(x => x.CheckAndUnlockGymsAsync(1, default))
                .Returns(Task.CompletedTask);

            var result = (CompleteLearningSessionResponseDto)await service.CompleteSessionAsync(
                1, 1, SessionType.Learning);

            result.XpEarned.Should().Be(0);
            result.IsPetRewardGranted.Should().BeFalse();
            result.Message.Should().Contain("recalled");
            deps.UserOwnedPetService.Verify(
                x => x.GrantPetAsync(
                    It.IsAny<int>(), It.IsAny<int>(), It.IsAny<double>(),
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never);
            userRepository.Verify(
                x => x.UpdateUserXPAndAPAsync(
                    It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
            deps.UserOwnedPetService.Verify(
                x => x.AwardPetExperienceAsync(
                    It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(),
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never);
            deps.DailyQuestService.Verify(
                x => x.UpdateQuestProgressAsync(
                    1, QuestType.Learn, 1, null, It.IsAny<CancellationToken>()),
                Times.Never);
            deps.GymLeaderService.Verify(
                x => x.CheckAndUnlockGymsAsync(
                    1, It.IsAny<CancellationToken>()),
                Times.Never);
            deps.SessionRepo.Verify(
                x => x.UpdateLearningSessionAsync(
                    It.Is<LearningSession>(s => s.IsCompleted), default),
                Times.Exactly(2));
            deps.SessionRepo.Verify(x => x.AddCompletionOutboxAsync(
                It.Is<LearningSessionCompletedOutboxMessage>(m => m.SessionId == 1 && m.UserId == 1), default), Times.Once);
        }

        #endregion

        // ──────────────────────────────────────────────────────────────────
        #region GetSessionQuestionsAsync
        // ──────────────────────────────────────────────────────────────────

        [Fact]
        public async Task GetSessionQuestions_CompletedSession_ReturnsEmpty()
        {
            // ARRANGE — session.IsCompleted=true → short-circuit
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession { Id = 1, UserId = 1, IsCompleted = true });

            // ACT
            var result = await service.GetSessionQuestionsAsync(userId: 1, sessionId: 1);

            // ASSERT
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task GetSessionQuestions_AllVocabsAlreadyCompleted_ReturnsEmpty()
        {
            // ARRANGE — all sessionVocabs have IsCompleted=true
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession { Id = 1, UserId = 1, IsCompleted = false });
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync(new List<SessionVocabulary>
                {
                    new() { VocabularyId = 1, IsCompleted = true,
                            Vocabulary = new Vocabulary { Id = 1, Word = "done" } },
                    new() { VocabularyId = 2, IsCompleted = true,
                            Vocabulary = new Vocabulary { Id = 2, Word = "also done" } }
                });

            // ACT
            var result = await service.GetSessionQuestionsAsync(userId: 1, sessionId: 1);

            // ASSERT
            result.Should().BeEmpty();
        }

        [Fact]
        [Trait("Suite", "M02CrossFunctional")]
        public async Task GetSessionQuestions_UsesPinnedSnapshotInsteadOfMutatedVocabulary()
        {
            var (service, deps) = CreateService();
            var current = new Vocabulary
            {
                Id = 10,
                Word = "current",
                Meaning = "current meaning",
                PronunciationUrl = "https://assets.example/new.mp3"
            };
            var pinned = new Vocabulary
            {
                Id = 10,
                Word = "pinned",
                Meaning = "pinned meaning",
                PronunciationUrl = "https://assets.example/old.mp3"
            };
            deps.SessionRepo.Setup(repository => repository.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession
                {
                    Id = 1, UserId = 1, Type = SessionType.Learning, IsCompleted = false
                });
            deps.SessionVocabRepo
                .Setup(repository => repository.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync([
                    new SessionVocabulary
                    {
                        LearningSessionId = 1,
                        VocabularyId = current.Id,
                        Order = 1,
                        Vocabulary = current,
                        ContentSnapshotJson = VocabularyContentSnapshot.From(pinned).Serialize(),
                        ContentRevisionDigest = VocabularyContentSnapshot.From(pinned).Digest()
                    }
                ]);

            var question = (await service.GetSessionQuestionsAsync(1, 1)).Single();

            question.Word.Should().Be("pinned");
            question.Meaning.Should().Be("pinned meaning");
            question.PronunciationUrl.Should().Be("https://assets.example/old.mp3");
        }

        [Fact]
        public async Task GetSessionQuestions_SessionOwnedByAnotherUser_ThrowsUnauthorized()
        {
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession { Id = 1, UserId = 99 });

            Func<Task> act = async () =>
                await service.GetSessionQuestionsAsync(userId: 1, sessionId: 1);

            await act.Should().ThrowAsync<UnauthorizedAccessException>();
            deps.SessionVocabRepo.Verify(
                r => r.GetSessionVocabulariesBySessionIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Theory]
        [Trait("Suite", "MandatoryQuestionFlow")]
        [MemberData(nameof(CurrentQuestionFlowCases))]
        public async Task GetSessionQuestions_CurrentV1Flow_CreatesExpectedQuestionPayload(
            SessionType sessionType,
            int currentLevel,
            QuestionType expectedType)
        {
            var (service, deps) = CreateService();
            var target = new Vocabulary
            {
                Id = 10,
                Word = "Ephemeral",
                Meaning = "lasting for a short time",
                Description = "I saw EPHEMERAL today.",
                Pronunciation = "ih-FEM-er-uhl",
                PronunciationUrl = "https://audio.test/ephemeral.mp3",
                ImageUrl = "https://image.test/ephemeral.png",
                ExampleSentence = "Beauty can be ephemeral.",
                ExampleSentenceAudioUrl = "https://audio.test/example.mp3"
            };

            var sessionVocabularies = new List<SessionVocabulary>
            {
                new()
                {
                    LearningSessionId = 1,
                    VocabularyId = target.Id,
                    Order = 1,
                    CurrentStageIndex = currentLevel,
                    IsCompleted = false,
                    Vocabulary = target
                },
                CompletedSessionVocabulary(11, 2, "Durable"),
                CompletedSessionVocabulary(12, 3, "Permanent"),
                CompletedSessionVocabulary(13, 4, "Endless")
            };

            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession
                {
                    Id = 1,
                    UserId = 1,
                    Type = sessionType,
                    IsCompleted = false
                });
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync(sessionVocabularies);

            var question = (await service.GetSessionQuestionsAsync(1, 1))
                .Should().ContainSingle().Which;

            question.VocabularyId.Should().Be(target.Id);
            question.QuestionType.Should().Be(expectedType);
            question.RevealsAnswer.Should().Be(currentLevel == 0);
            question.CountsAsRecall.Should().Be(currentLevel > 0);
            question.Word.Should().Be(currentLevel == 0 ? target.Word : null);
            question.Meaning.Should().Be(target.Meaning);
            question.PronunciationUrl.Should().Be(
                expectedType is QuestionType.Flashcard or QuestionType.Listening
                    ? target.PronunciationUrl
                    : null);
            question.ImageUrl.Should().Be(target.ImageUrl);
            question.ExampleSentence.Should().Be(
                currentLevel == 0 ? target.ExampleSentence : null);
            question.IsRetry.Should().Be(currentLevel > 0);
            question.HintText.Should().Be(
                "Bắt đầu: E · Kết thúc: L · 9 ký tự");

            switch (expectedType)
            {
                case QuestionType.Flashcard:
                    question.QuestionPrompt.Should().BeNull();
                    question.Options.Should().BeNull();
                    break;

                case QuestionType.FillInBlank:
                    question.QuestionPrompt.Should().Be("I saw ___ today.");
                    question.Options.Should().BeNull();
                    break;

                case QuestionType.MultipleChoice:
                    question.QuestionPrompt.Should().Be(target.Meaning);
                    question.Options.Should().BeEquivalentTo(
                        "Ephemeral", "Durable", "Permanent", "Endless");
                    break;

                case QuestionType.Listening:
                    question.QuestionPrompt.Should().BeNull();
                    question.Options.Should().BeNull();
                    question.PronunciationUrl.Should().Be("https://audio.test/ephemeral.mp3");
                    break;
            }
        }

        [Theory]
        [Trait("Suite", "MandatoryQuestionFlow")]
        [MemberData(nameof(VersionedReviewQuestionFlowCases))]
        public async Task GetSessionQuestions_VersionedReview_UsesReviewPolicy(
            int currentStageIndex,
            QuestionType expectedType,
            bool expectedRetry)
        {
            var (service, deps) = CreateService();
            var vocabulary = new Vocabulary
            {
                Id = 10,
                Word = "Ephemeral",
                Meaning = "lasting for a short time",
                Description = "The moment was ephemeral."
            };
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession
                {
                    Id = 1,
                    UserId = 1,
                    Type = SessionType.Review,
                    FlowVersion = QuestionFlowVersions.Current,
                    IsCompleted = false
                });
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync(new[]
                {
                    new SessionVocabulary
                    {
                        LearningSessionId = 1,
                        VocabularyId = vocabulary.Id,
                        Order = 1,
                        CurrentStageIndex = currentStageIndex,
                        IsCompleted = false,
                        Vocabulary = vocabulary
                    }
                });

            var question = (await service.GetSessionQuestionsAsync(1, 1))
                .Should().ContainSingle().Which;

            question.QuestionType.Should().Be(expectedType);
            question.IsRetry.Should().Be(expectedRetry);
            question.Phase.Should().Be(currentStageIndex switch
            {
                0 => QuestionPhase.InitialRecall,
                1 => QuestionPhase.Feedback,
                _ => QuestionPhase.CorrectiveRecall
            });
            question.RevealsAnswer.Should().Be(currentStageIndex == 1);
            question.CountsAsRecall.Should().Be(currentStageIndex != 1);
            question.Word.Should().Be(
                currentStageIndex == 1 ? vocabulary.Word : null);
            question.Description.Should().Be(
                currentStageIndex == 1 ? vocabulary.Description : null);
        }

        [Fact]
        public async Task GetSessionQuestions_FillInBlankWithoutMatchingDescription_UsesNullPromptFallback()
        {
            var (service, deps) = CreateService();
            var vocabulary = new Vocabulary
            {
                Id = 10,
                Word = "Ephemeral",
                Meaning = "lasting for a short time",
                Description = "This description does not contain the target term."
            };
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession
                {
                    Id = 1,
                    UserId = 1,
                    Type = SessionType.Learning,
                    IsCompleted = false
                });
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync(new List<SessionVocabulary>
                {
                    new()
                    {
                        LearningSessionId = 1,
                        VocabularyId = vocabulary.Id,
                        Order = 1,
                        CurrentStageIndex = 1,
                        IsCompleted = false,
                        Vocabulary = vocabulary
                    }
                });

            var question = (await service.GetSessionQuestionsAsync(1, 1))
                .Should().ContainSingle().Which;

            question.QuestionType.Should().Be(QuestionType.FillInBlank);
            question.QuestionPrompt.Should().BeNull();
        }

        #endregion

        // ──────────────────────────────────────────────────────────────────
        #region SubmitAnswerAsync
        // ──────────────────────────────────────────────────────────────────

        [Fact]
        public async Task SubmitAnswer_NullRequest_ThrowsArgumentException()
        {
            var (service, _) = CreateService();

            Func<Task> act = () => service.SubmitAnswerAsync(1, 1, null!);

            await act.Should().ThrowAsync<ArgumentException>()
                .WithMessage("*Invalid request data*");
        }

        [Fact]
        public async Task SubmitAnswer_VocabularyId_Zero_ThrowsArgumentException()
        {
            var (service, _) = CreateService();
            var request = new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = 0,
                QuestionType = QuestionType.Flashcard,
                Answer = "anything"
            };

            Func<Task> act = () => service.SubmitAnswerAsync(1, 1, request);

            await act.Should().ThrowAsync<ArgumentException>()
                .WithMessage("*Invalid request data*");
        }

        [Fact]
        public async Task SubmitAnswer_Flashcard_AlwaysReturnsCorrect()
        {
            // ARRANGE — Flashcard always correct regardless of Answer
            var (service, deps) = CreateService();

            var vocab = new Vocabulary { Id = 10, Word = "ephemeral", Meaning = "tạm thời" };
            var sessionVocab = new SessionVocabulary
            {
                LearningSessionId = 1,
                VocabularyId = 10,
                CurrentStageIndex = 0,
                IsCompleted = false,
                Vocabulary = vocab
            };
            var session = new LearningSession
            {
                Id = 1,
                UserId = 1,
                Type = SessionType.Learning,
                IsCompleted = false,
                CatchRate = 0.8,
                PetReducePenalty = false
            };
            var progress = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 10,
                CorrectAttempt = 5,
                TotalAttempt = 8
            };

            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default))
                .ReturnsAsync(session);
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabularyAsync(1, 10, default))
                .ReturnsAsync(sessionVocab);
            deps.ProgressRepo
                .Setup(r => r.GetUserVocabularyProgressAsync(1, 10, default))
                .ReturnsAsync(progress);
            deps.AnswerRecordRepo
                .Setup(r => r.GetAttemptCountAsync(1, 10, QuestionType.Flashcard, default))
                .ReturnsAsync(0);
            deps.AnswerRecordRepo
                .Setup(r => r.CreateAnswerRecordAsync(
                    It.IsAny<AnswerRecord>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((AnswerRecord ar, CancellationToken _) => ar);
            deps.SessionVocabRepo
                .Setup(r => r.UpdateSessionVocabularyAsync(
                    It.IsAny<SessionVocabulary>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(sessionVocab);
            var request = new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = 10,
                QuestionType = QuestionType.Flashcard,
                Answer = "wrong answer doesn't matter"
            };

            // ACT
            var result = await service.SubmitAnswerAsync(1, 1, request);

            // ASSERT — Flashcard is always correct
            result.IsCorrect.Should().BeTrue();
            result.CorrectAnswer.Should().Be("ephemeral");
        }

        [Fact]
        public async Task SubmitAnswer_WrongAnswer_PetShieldProtectsRewardButNotAcademicResult()
        {
            // ARRANGE
            var (service, deps) = CreateService();

            var vocab = new Vocabulary { Id = 10, Word = "ephemeral", Meaning = "tạm thời" };
            var sessionVocab = new SessionVocabulary
            {
                LearningSessionId = 1,
                VocabularyId = 10,
                CurrentStageIndex = 1,
                IsCompleted = false,
                Vocabulary = vocab
            };
            var session = new LearningSession
            {
                Id = 1,
                UserId = 1,
                Type = SessionType.Learning,
                IsCompleted = false,
                CatchRate = 0.8,
                BuffPetId = 23,
                PetEffectPolicyVersion = "PET-EFFECTS-1.0.0",
                PetReducePenalty = true
            };
            var progress = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 10,
                CorrectAttempt = 5,
                TotalAttempt = 8
            };

            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default))
                .ReturnsAsync(session);
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabularyAsync(1, 10, default))
                .ReturnsAsync(sessionVocab);
            deps.ProgressRepo
                .Setup(r => r.GetUserVocabularyProgressAsync(1, 10, default))
                .ReturnsAsync(progress);
            deps.AnswerRecordRepo
                .Setup(r => r.GetAttemptCountAsync(1, 10, QuestionType.FillInBlank, default))
                .ReturnsAsync(0);
            AnswerRecord? savedAnswer = null;
            deps.AnswerRecordRepo
                .Setup(r => r.CreateAnswerRecordAsync(
                    It.IsAny<AnswerRecord>(), It.IsAny<CancellationToken>()))
                .Callback<AnswerRecord, CancellationToken>((answerRecord, _) => savedAnswer = answerRecord)
                .ReturnsAsync((AnswerRecord ar, CancellationToken _) => ar);
            deps.SessionVocabRepo
                .Setup(r => r.UpdateSessionVocabularyAsync(
                    It.IsAny<SessionVocabulary>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(sessionVocab);
            deps.PetEffectCatalogService
                .Setup(service => service.ComposeAsync(
                    It.Is<ComposePetEffectsRequestDto>(request =>
                        request.PolicyVersion == "PET-EFFECTS-1.0.0" &&
                        request.Contributions.Any(item =>
                            item.EffectCode == PetContextSnapshotPolicy.WrongAnswerPenaltyShield &&
                            item.SourceKey == "ACTIVE-PET:23")),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PetEffectCompositionDto
                {
                    ContractVersion = PetEffectCombinationPolicy.ContractVersion,
                    PolicyVersion = "PET-EFFECTS-1.0.0",
                    ConsumerModule = "M03",
                    Effects = [TestComposedEffect(
                        PetContextSnapshotPolicy.WrongAnswerPenaltyShield,
                        1m)]
                });

            var request = new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = 10,
                QuestionType = QuestionType.FillInBlank,
                Answer = "definitely-wrong"   // Wrong answer
            };

            // ACT
            var result = await service.SubmitAnswerAsync(1, 1, request);

            // ASSERT
            result.IsCorrect.Should().BeFalse();
            result.CorrectAnswer.Should().Be("ephemeral");
            // Level decreases: 2 → max(0, 2-1) = 1
            result.NewStageIndex.Should().Be(0);
            result.IsVocabularyCompleted.Should().BeFalse();
            result.CatchRate.Should().BeApproximately(0.8, 0.0001);
            result.PetEffectBoundaryPolicyVersion.Should().Be(
                LearningPetEffectBoundaryPolicy.ContractVersion);
            result.AppliedPetEffects.Should().ContainSingle().Which.Should().BeEquivalentTo(
                new AppliedLearningPetEffectDto
                {
                    EffectCode = PetContextSnapshotPolicy.WrongAnswerPenaltyShield,
                    Category = LearningPetEffectBoundaryPolicy.RewardProtectionCategory,
                    Value = 1m,
                    ApplicationOrder = 400
                });
            session.CatchRate.Should().BeApproximately(0.8, 0.0001);
            savedAnswer.Should().NotBeNull();
            savedAnswer!.PetEffectBoundaryPolicyVersion.Should().Be(
                LearningPetEffectBoundaryPolicy.ContractVersion);
            savedAnswer.AppliedPetEffectsJson.Should().Contain(
                PetContextSnapshotPolicy.WrongAnswerPenaltyShield);
        }

        [Fact]
        public async Task SubmitAnswer_CorrectFillInBlank_LevelIncreases()
        {
            // ARRANGE
            var (service, deps) = CreateService();

            var vocab = new Vocabulary { Id = 10, Word = "ephemeral", Meaning = "tạm thời" };
            var sessionVocab = new SessionVocabulary
            {
                LearningSessionId = 1,
                VocabularyId = 10,
                CurrentStageIndex = 1,
                IsCompleted = false,
                Vocabulary = vocab
            };
            var session = new LearningSession
            {
                Id = 1,
                UserId = 1,
                Type = SessionType.Learning,
                IsCompleted = false
            };
            var progress = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 10,
                CorrectAttempt = 5,
                TotalAttempt = 8
            };

            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default))
                .ReturnsAsync(session);
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabularyAsync(1, 10, default))
                .ReturnsAsync(sessionVocab);
            deps.ProgressRepo
                .Setup(r => r.GetUserVocabularyProgressAsync(1, 10, default))
                .ReturnsAsync(progress);
            deps.AnswerRecordRepo
                .Setup(r => r.GetAttemptCountAsync(1, 10, QuestionType.FillInBlank, default))
                .ReturnsAsync(0);
            deps.AnswerRecordRepo
                .Setup(r => r.CreateAnswerRecordAsync(
                    It.IsAny<AnswerRecord>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((AnswerRecord ar, CancellationToken _) => ar);
            deps.SessionVocabRepo
                .Setup(r => r.UpdateSessionVocabularyAsync(
                    It.IsAny<SessionVocabulary>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(sessionVocab);

            var request = new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = 10,
                QuestionType = QuestionType.FillInBlank,
                Answer = "ephemeral"    // Correct answer (case-insensitive)
            };

            // ACT
            var result = await service.SubmitAnswerAsync(1, 1, request);

            // ASSERT
            result.IsCorrect.Should().BeTrue();
            // Level increases: 2 → 3 (not yet complete, needs 4)
            result.NewStageIndex.Should().Be(2);
            result.IsVocabularyCompleted.Should().BeFalse();
        }

        [Fact]
        public async Task SubmitAnswer_CorrectAnswer_LevelReaches4_VocabCompleted()
        {
            // ARRANGE — CurrentStageIndex=3, correct answer → stage=4 → IsCompleted=true
            var (service, deps) = CreateService();

            var vocab = new Vocabulary { Id = 10, Word = "perseverance", Meaning = "sự kiên trì" };
            var sessionVocab = new SessionVocabulary
            {
                LearningSessionId = 1,
                VocabularyId = 10,
                CurrentStageIndex = 3,
                IsCompleted = false,
                Vocabulary = vocab
            };
            var session = new LearningSession
            {
                Id = 1,
                UserId = 1,
                Type = SessionType.Learning,
                IsCompleted = false
            };
            var progress = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 10,
                CorrectAttempt = 8,
                TotalAttempt = 10
            };

            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default))
                .ReturnsAsync(session);
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabularyAsync(1, 10, default))
                .ReturnsAsync(sessionVocab);
            deps.ProgressRepo
                .Setup(r => r.GetUserVocabularyProgressAsync(1, 10, default))
                .ReturnsAsync(progress);
            deps.AnswerRecordRepo
                .Setup(r => r.GetAttemptCountAsync(1, 10, QuestionType.Listening, default))
                .ReturnsAsync(0);
            deps.AnswerRecordRepo
                .Setup(r => r.CreateAnswerRecordAsync(
                    It.IsAny<AnswerRecord>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((AnswerRecord ar, CancellationToken _) => ar);
            deps.SessionVocabRepo
                .Setup(r => r.UpdateSessionVocabularyAsync(
                    It.IsAny<SessionVocabulary>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(sessionVocab);

            var request = new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = 10,
                QuestionType = QuestionType.Listening,
                Answer = "perseverance"
            };

            // ACT
            var result = await service.SubmitAnswerAsync(1, 1, request);

            // ASSERT — level=4 → IsCompleted=true
            result.IsCorrect.Should().BeTrue();
            result.NewStageIndex.Should().Be(4);
            result.IsVocabularyCompleted.Should().BeTrue();
        }

        [Fact]
        public async Task SubmitAnswer_QuestionTypeDoesNotMatchCurrentStage_ThrowsInvalidOperation()
        {
            var (service, deps) = CreateService();
            var submissionId = Guid.NewGuid();
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default))
                .ReturnsAsync(new LearningSession { Id = 1, UserId = 1, IsCompleted = false });
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabularyAsync(1, 10, default))
                .ReturnsAsync(new SessionVocabulary
                {
                    LearningSessionId = 1,
                    VocabularyId = 10,
                    CurrentStageIndex = 2,
                    Vocabulary = new Vocabulary { Id = 10, Word = "secure" }
                });

            var request = new SubmitAnswerRequestDto
            {
                SubmissionId = submissionId,
                VocabularyId = 10,
                QuestionType = QuestionType.Flashcard,
                Answer = "viewed"
            };

            Func<Task> act = () => service.SubmitAnswerAsync(1, 1, request);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*Question type mismatch*");
            deps.AnswerRecordRepo.Verify(
                r => r.CreateAnswerRecordAsync(It.IsAny<AnswerRecord>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task SubmitAnswer_CompletedSession_ThrowsInvalidOperation()
        {
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default))
                .ReturnsAsync(new LearningSession { Id = 1, UserId = 1, IsCompleted = true });

            var request = new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = 10,
                QuestionType = QuestionType.Flashcard,
                Answer = "viewed"
            };

            Func<Task> act = () => service.SubmitAnswerAsync(1, 1, request);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*completed session*");
            deps.SessionVocabRepo.Verify(
                r => r.GetSessionVocabularyAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitAnswer_DuplicateSubmission_ReturnsStoredResultWithoutAdvancingProgress()
        {
            var (service, deps) = CreateService();
            var submissionId = Guid.NewGuid();
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default))
                .ReturnsAsync(new LearningSession { Id = 1, UserId = 1, IsCompleted = true });
            deps.AnswerRecordRepo
                .Setup(r => r.GetBySubmissionIdAsync(1, submissionId, default))
                .ReturnsAsync(new AnswerRecord
                {
                    SubmissionId = submissionId,
                    LearningSessionId = 1,
                    VocabularyId = 10,
                    Vocabulary = new Vocabulary { Id = 10, Word = "secure" },
                    CorrectAnswerSnapshot = "secure",
                    QuestionType = QuestionType.Listening,
                    Answer = "secure",
                    IsCorrect = true,
                    AttemptCount = 2,
                    ResultingLevel = 4,
                    IsVocabularyCompleted = true,
                    CatchRateAfter = 0.72,
                    PetEffectBoundaryPolicyVersion = LearningPetEffectBoundaryPolicy.ContractVersion,
                    PetEffectPolicyVersion = "PET-EFFECTS-1.0.0",
                    PetEffectCompositionVersion = PetEffectCombinationPolicy.ContractVersion,
                    AppliedPetEffectsJson = "[{\"EffectCode\":\"WRONG_ANSWER_PENALTY_SHIELD\",\"Category\":\"REWARD_PROTECTION\",\"Value\":1,\"ApplicationOrder\":400}]"
                });

            var result = await service.SubmitAnswerAsync(1, 1, new SubmitAnswerRequestDto
            {
                SubmissionId = submissionId,
                VocabularyId = 10,
                QuestionType = QuestionType.Listening,
                Answer = "secure"
            });

            result.IsCorrect.Should().BeTrue();
            result.AttemptNumber.Should().Be(2);
            result.NewStageIndex.Should().Be(4);
            result.IsVocabularyCompleted.Should().BeTrue();
            result.CatchRate.Should().BeApproximately(0.72, 0.0001);
            result.PetEffectPolicyVersion.Should().Be("PET-EFFECTS-1.0.0");
            result.AppliedPetEffects.Should().ContainSingle().Which.EffectCode.Should().Be(
                PetContextSnapshotPolicy.WrongAnswerPenaltyShield);
            deps.SessionVocabRepo.Verify(
                r => r.GetSessionVocabularyAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
            deps.Uow.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task SubmitAnswer_Success_CommitsTransaction()
        {
            var (service, deps, request) = CreateAnswerEvaluationScenario(
                0,
                QuestionType.Flashcard,
                "viewed");

            await service.SubmitAnswerAsync(1, 1, request);

            deps.Transaction.Verify(
                transaction => transaction.CommitAsync(It.IsAny<CancellationToken>()),
                Times.Once);
            deps.Transaction.Verify(
                transaction => transaction.RollbackAsync(It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task SubmitAnswer_SaveFailure_RollsBackAndClearsTracking()
        {
            var (service, deps, request) = CreateAnswerEvaluationScenario(
                0,
                QuestionType.Flashcard,
                "viewed");
            deps.Uow
                .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new DbUpdateException("write failed"));

            var act = () => service.SubmitAnswerAsync(1, 1, request);

            await act.Should().ThrowAsync<DbUpdateException>();
            deps.Transaction.Verify(
                transaction => transaction.RollbackAsync(It.IsAny<CancellationToken>()),
                Times.Once);
            deps.Uow.Verify(uow => uow.ClearTrackedChanges(), Times.Once);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitAnswer_ConcurrentStateChange_ReturnsActionableConflict()
        {
            var (service, deps, request) = CreateAnswerEvaluationScenario(
                0,
                QuestionType.Flashcard,
                "viewed");
            deps.Uow
                .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new DbUpdateConcurrencyException("stale stage"));

            var act = () => service.SubmitAnswerAsync(1, 1, request);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*question state changed*");
            deps.Transaction.Verify(
                transaction => transaction.RollbackAsync(It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task SubmitAnswer_ConcurrentDuplicate_ReturnsWinningStoredResult()
        {
            var (service, deps, request) = CreateAnswerEvaluationScenario(
                0,
                QuestionType.Flashcard,
                "viewed");
            var storedAnswer = new AnswerRecord
            {
                SubmissionId = request.SubmissionId,
                LearningSessionId = 1,
                VocabularyId = request.VocabularyId,
                Vocabulary = new Vocabulary { Id = request.VocabularyId, Word = "Ephemeral" },
                QuestionType = request.QuestionType,
                Answer = request.Answer,
                IsCorrect = true,
                AttemptCount = 1,
                ResultingLevel = 1,
                IsVocabularyCompleted = false
            };
            deps.AnswerRecordRepo
                .SetupSequence(repository => repository.GetBySubmissionIdAsync(
                    1,
                    request.SubmissionId,
                    default))
                .ReturnsAsync((AnswerRecord?)null)
                .ReturnsAsync((AnswerRecord?)null)
                .ReturnsAsync(storedAnswer);
            deps.Uow
                .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new DbUpdateConcurrencyException("lost race"));

            var result = await service.SubmitAnswerAsync(1, 1, request);

            result.IsCorrect.Should().BeTrue();
            result.NewStageIndex.Should().Be(1);
            deps.Transaction.Verify(
                transaction => transaction.RollbackAsync(It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Theory]
        [MemberData(nameof(CurrentAnswerEvaluationCases))]
        public async Task SubmitAnswer_CurrentEvaluationRules_ReturnExpectedResult(
            int currentLevel,
            QuestionType questionType,
            string answer,
            bool expectedCorrect)
        {
            var (service, deps, request) = CreateAnswerEvaluationScenario(
                currentLevel,
                questionType,
                answer);

            var result = await service.SubmitAnswerAsync(1, 1, request);

            result.IsCorrect.Should().Be(expectedCorrect);
            result.CorrectAnswer.Should().Be("Ephemeral");
            result.NewStageIndex.Should().Be(expectedCorrect
                ? currentLevel + 1
                : Math.Max(0, currentLevel - 1));
        }

        [Fact]
        public async Task SubmitAnswer_TextAnswer_NormalizesRepeatedWhitespace()
        {
            var (service, _, request) = CreateAnswerEvaluationScenario(
                1,
                QuestionType.FillInBlank,
                "  short   term  ",
                "Short Term");

            var result = await service.SubmitAnswerAsync(1, 1, request);

            result.IsCorrect.Should().BeTrue();
        }

        private static SessionVocabulary CompletedSessionVocabulary(
            int vocabularyId,
            int order,
            string word)
        {
            return new SessionVocabulary
            {
                LearningSessionId = 1,
                VocabularyId = vocabularyId,
                Order = order,
                CurrentStageIndex = 4,
                IsCompleted = true,
                Vocabulary = new Vocabulary { Id = vocabularyId, Word = word }
            };
        }

        private static (
            LearningSessionService Service,
            Deps Deps,
            SubmitAnswerRequestDto Request) CreateAnswerEvaluationScenario(
                int currentLevel,
                QuestionType questionType,
                string answer,
                string vocabularyWord = "Ephemeral")
        {
            var (service, deps) = CreateService();
            var vocabulary = new Vocabulary
            {
                Id = 10,
                Word = vocabularyWord,
                Meaning = "lasting for a short time"
            };
            var sessionVocabulary = new SessionVocabulary
            {
                LearningSessionId = 1,
                VocabularyId = vocabulary.Id,
                CurrentStageIndex = currentLevel,
                IsCompleted = false,
                Vocabulary = vocabulary
            };
            var progress = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = vocabulary.Id,
                CorrectAttempt = 0,
                TotalAttempt = 0
            };

            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default))
                .ReturnsAsync(new LearningSession
                {
                    Id = 1,
                    UserId = 1,
                    Type = SessionType.Learning,
                    IsCompleted = false
                });
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabularyAsync(1, vocabulary.Id, default))
                .ReturnsAsync(sessionVocabulary);
            deps.ProgressRepo
                .Setup(r => r.GetUserVocabularyProgressAsync(1, vocabulary.Id, default))
                .ReturnsAsync(progress);
            deps.ProgressRepo
                .Setup(r => r.UpdateSrsParametersAsync(
                    It.IsAny<UserVocabularyProgress>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(progress);
            deps.AnswerRecordRepo
                .Setup(r => r.GetAttemptCountAsync(1, vocabulary.Id, questionType, default))
                .ReturnsAsync(0);
            deps.AnswerRecordRepo
                .Setup(r => r.CreateAnswerRecordAsync(
                    It.IsAny<AnswerRecord>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((AnswerRecord record, CancellationToken _) => record);
            deps.SessionVocabRepo
                .Setup(r => r.UpdateSessionVocabularyAsync(
                    It.IsAny<SessionVocabulary>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(sessionVocabulary);

            return (
                service,
                deps,
                new SubmitAnswerRequestDto
                {
                    SubmissionId = Guid.NewGuid(),
                    VocabularyId = vocabulary.Id,
                    QuestionType = questionType,
                    Answer = answer,
                    ResponseTimeSeconds = 2,
                    HintCount = 0
                });
        }

        #endregion

        // ──────────────────────────────────────────────────────────────────
        #region Preview, Swap, and Custom Session Creation
        // ──────────────────────────────────────────────────────────────────

        [Fact]
        public async Task GetLearningSessionPreview_ReturnsInitialWordsAndCanSwapWhenExtraCandidatesExist()
        {
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionUnCompletedForUserAsync(1, 1, default))
                .ReturnsAsync((LearningSession?)null);
            deps.UserVocabSetRepo
                .Setup(r => r.GetUserVocabularySetAsync(1, 1, default))
                .ReturnsAsync(new UserVocabularySet { UserId = 1, VocabularySetId = 1 });
            deps.SetVocabRepo
                .Setup(r => r.GetUnlearnedVocabulariesExcludingAsync(
                    1, 1, It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 0), 6, default))
                .ReturnsAsync(Enumerable.Range(1, 6)
                    .Select(i => new Vocabulary { Id = i, Word = $"w{i}", Meaning = $"m{i}" }));

            var preview = await service.GetLearningSessionPreviewAsync(1, 1);

            preview.HasActiveSession.Should().BeFalse();
            preview.Vocabularies.Select(v => v.Id).Should().Equal(1, 2, 3, 4, 5);
            preview.CanSwap.Should().BeTrue();
            deps.RewardPetService.Verify(
                x => x.SelectRewardPetAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetLearningSessionPreview_WithActiveSession_ReturnsPinnedWordsAndDisablesSwap()
        {
            var (service, deps) = CreateService();
            var snap1 = VocabularyContentSnapshot.From(new Vocabulary { Id = 10, Word = "one", Meaning = "một" });
            var snap2 = VocabularyContentSnapshot.From(new Vocabulary { Id = 11, Word = "two", Meaning = "hai" });
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionUnCompletedForUserAsync(1, 1, default))
                .ReturnsAsync(new LearningSession
                {
                    Id = 77,
                    UserId = 1,
                    SessionVocabularies =
                    [
                        new SessionVocabulary { VocabularyId = 11, Order = 2, ContentSnapshotJson = snap2.Serialize(), ContentRevisionDigest = snap2.Digest() },
                        new SessionVocabulary { VocabularyId = 10, Order = 1, ContentSnapshotJson = snap1.Serialize(), ContentRevisionDigest = snap1.Digest() }
                    ]
                });

            var preview = await service.GetLearningSessionPreviewAsync(1, 1);

            preview.HasActiveSession.Should().BeTrue();
            preview.CanSwap.Should().BeFalse();
            preview.Vocabularies.Select(v => v.Id).Should().Equal(10, 11);
        }

        [Fact]
        public async Task SwapPreviewVocabulary_ExcludesSpecifiedIdsAndDetectsLastCandidate()
        {
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionUnCompletedForUserAsync(1, 1, default))
                .ReturnsAsync((LearningSession?)null);
            deps.UserVocabSetRepo
                .Setup(r => r.GetUserVocabularySetAsync(1, 1, default))
                .ReturnsAsync(new UserVocabularySet { UserId = 1, VocabularySetId = 1 });
            deps.SetVocabRepo
                .Setup(r => r.GetUnlearnedVocabulariesExcludingAsync(
                    1, 1, It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 1, 2, 3 })), 2, default))
                .ReturnsAsync(new[] { new Vocabulary { Id = 6, Word = "zeta", Meaning = "m6" } });

            var result = await service.SwapPreviewVocabularyAsync(1, 1, new SwapPreviewVocabularyRequestDto
            {
                ExcludeVocabularyIds = [1, 2, 3, 2]
            });

            result.ReplacementVocabulary.Id.Should().Be(6);
            result.ReplacementVocabulary.Word.Should().Be("zeta");
            result.CanSwap.Should().BeFalse();
        }

        [Fact]
        public async Task SwapPreviewVocabulary_WhenNoCandidatesLeft_ThrowsInvalidOperation()
        {
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionUnCompletedForUserAsync(1, 1, default))
                .ReturnsAsync((LearningSession?)null);
            deps.UserVocabSetRepo
                .Setup(r => r.GetUserVocabularySetAsync(1, 1, default))
                .ReturnsAsync(new UserVocabularySet { UserId = 1, VocabularySetId = 1 });
            deps.SetVocabRepo
                .Setup(r => r.GetUnlearnedVocabulariesExcludingAsync(
                    1, 1, It.IsAny<IReadOnlyCollection<int>>(), 2, default))
                .ReturnsAsync(Enumerable.Empty<Vocabulary>());

            Func<Task> act = () => service.SwapPreviewVocabularyAsync(1, 1, new SwapPreviewVocabularyRequestDto
            {
                ExcludeVocabularyIds = [1, 2, 3, 4, 5]
            });

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*No more unlearned vocabularies*");
        }

        [Fact]
        public async Task SwapPreviewVocabulary_WhenActiveSessionExists_ThrowsInvalidOperation()
        {
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionUnCompletedForUserAsync(1, 1, default))
                .ReturnsAsync(new LearningSession { Id = 99, UserId = 1 });

            Func<Task> act = () => service.SwapPreviewVocabularyAsync(1, 1, new SwapPreviewVocabularyRequestDto
            {
                ExcludeVocabularyIds = [1]
            });

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*uncompleted learning session*");
        }

        [Fact]
        public async Task CreateLearningSession_WithCustomVocabularyIds_PreservesRequestedOrder()
        {
            var (service, deps) = CreateService();
            LearningSession? createdSession = null;
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionUnCompletedForUserAsync(1, 1, default))
                .ReturnsAsync((LearningSession?)null);
            deps.UserVocabSetRepo
                .Setup(r => r.GetUserVocabularySetAsync(1, 1, default))
                .ReturnsAsync(new UserVocabularySet { UserId = 1, VocabularySetId = 1 });
            deps.SetVocabRepo
                .Setup(r => r.GetUnlearnedVocabulariesByIdsFromSetAsync(
                    1, 1, It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 5, 2, 8 })), default))
                .ReturnsAsync(new List<Vocabulary>
                {
                    new() { Id = 2, Word = "two", Meaning = "hai" },
                    new() { Id = 5, Word = "five", Meaning = "năm" },
                    new() { Id = 8, Word = "eight", Meaning = "tám" }
                });
            deps.RewardPetService
                .Setup(s => s.SelectRewardPetAsync(1, 0, default))
                .ReturnsAsync(new PetRewardSelection(
                    new Pet { Id = 7, Name = "FlowPet", Rarity = PetRarity.Common },
                    1,
                    SetRewardPetService.PolicyVersion,
                    new string('a', 64),
                    "[]",
                    0.1,
                    1.0,
                    FakeNow));
            deps.SessionRepo
                .Setup(r => r.CreateLearningSessionAsync(It.IsAny<LearningSession>(), default))
                .ReturnsAsync((LearningSession session, CancellationToken _) =>
                {
                    session.Id = 55;
                    createdSession = session;
                    return session;
                });

            var result = await service.CreateLearningSessionAsync(1, 1, new CreateLearningSessionRequestDto
            {
                VocabularyIds = [5, 2, 8]
            });

            result.Id.Should().Be(55);
            result.VocabularyIds.Should().Equal(5, 2, 8);
            createdSession!.SessionVocabularies.OrderBy(sv => sv.Order)
                .Select(sv => sv.VocabularyId)
                .Should().Equal(5, 2, 8);
        }

        [Fact]
        public async Task CreateLearningSession_WithDuplicateOrUnknownCustomIds_ThrowsArgumentException()
        {
            var (service, deps) = CreateService();
            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionUnCompletedForUserAsync(1, 1, default))
                .ReturnsAsync((LearningSession?)null);
            deps.UserVocabSetRepo
                .Setup(r => r.GetUserVocabularySetAsync(1, 1, default))
                .ReturnsAsync(new UserVocabularySet { UserId = 1, VocabularySetId = 1 });
            deps.SetVocabRepo
                .Setup(r => r.GetUnlearnedVocabulariesByIdsFromSetAsync(
                    1, 1, It.IsAny<IReadOnlyCollection<int>>(), default))
                .ReturnsAsync(new List<Vocabulary> { new() { Id = 1, Word = "one", Meaning = "một" } });

            Func<Task> duplicateAct = () => service.CreateLearningSessionAsync(1, 1, new CreateLearningSessionRequestDto
            {
                VocabularyIds = [1, 1]
            });
            await duplicateAct.Should().ThrowAsync<ArgumentException>().WithMessage("*duplicate*");

            Func<Task> tooManyAct = () => service.CreateLearningSessionAsync(1, 1, new CreateLearningSessionRequestDto
            {
                VocabularyIds = [1, 2, 3, 4, 5, 6]
            });
            await tooManyAct.Should().ThrowAsync<ArgumentException>().WithMessage("*more than 5*");

            Func<Task> invalidMembershipAct = () => service.CreateLearningSessionAsync(1, 1, new CreateLearningSessionRequestDto
            {
                VocabularyIds = [1, 999]
            });
            await invalidMembershipAct.Should().ThrowAsync<ArgumentException>().WithMessage("*invalid, already learned*");
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task GetSessionQuestions_WhenListeningCooldownActive_ConvertsListeningToRecallFromMeaning()
        {
            var (service, deps) = CreateService();
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.GetUserByIdAsync(1, default))
                .ReturnsAsync(new User
                {
                    Id = 1,
                    Email = "muted@example.test",
                    ListeningMutedUntilUtc = FakeNow.AddMinutes(20)
                });
            deps.Uow.SetupGet(x => x.User).Returns(userRepo.Object);

            var target = new Vocabulary
            {
                Id = 10,
                Word = "Ephemeral",
                Meaning = "short-lived",
                Description = "Fame is ephemeral.",
                PronunciationUrl = "https://audio.test/ephemeral.mp3"
            };
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession
                {
                    Id = 1,
                    UserId = 1,
                    Type = SessionType.Learning,
                    FlowVersion = QuestionFlowVersions.Adaptive,
                    IsCompleted = false
                });
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync([
                    new SessionVocabulary
                    {
                        LearningSessionId = 1,
                        VocabularyId = target.Id,
                        Order = 1,
                        CurrentStageIndex = 4, // Adaptive Stage 4 = ProductiveRecall (Listening)
                        IsCompleted = false,
                        Vocabulary = target
                    }
                ]);

            var question = (await service.GetSessionQuestionsAsync(1, 1))
                .Should().ContainSingle().Which;

            question.QuestionType.Should().Be(QuestionType.FillInBlank);
            question.Variant.Should().Be(QuestionVariant.RecallFromMeaning);
            question.Phase.Should().Be(QuestionPhase.ProductiveRecall);
            question.CountsAsRecall.Should().BeTrue();
            question.RevealsAnswer.Should().BeFalse();
            question.Word.Should().BeNull();
            question.PronunciationUrl.Should().BeNull();
            question.Meaning.Should().Be("short-lived");
            question.QuestionPrompt.Should().Be("Fame is ___.");
            question.HintText.Should().Be("Bắt đầu: E · Kết thúc: L · 9 ký tự");
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task GetSessionQuestions_WhenListeningCooldownExpired_ReturnsListening()
        {
            var (service, deps) = CreateService();
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.GetUserByIdAsync(1, default))
                .ReturnsAsync(new User
                {
                    Id = 1,
                    Email = "expired@example.test",
                    ListeningMutedUntilUtc = FakeNow.AddMinutes(-1)
                });
            deps.Uow.SetupGet(x => x.User).Returns(userRepo.Object);

            var target = new Vocabulary
            {
                Id = 10,
                Word = "Ephemeral",
                Meaning = "short-lived",
                PronunciationUrl = "https://audio.test/ephemeral.mp3"
            };
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession
                {
                    Id = 1,
                    UserId = 1,
                    Type = SessionType.Review,
                    FlowVersion = QuestionFlowVersions.Current,
                    IsCompleted = false
                });
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync([
                    new SessionVocabulary
                    {
                        LearningSessionId = 1,
                        VocabularyId = target.Id,
                        Order = 1,
                        CurrentStageIndex = 2, // Review Stage 2 = CorrectiveRecall (Listening)
                        IsCompleted = false,
                        Vocabulary = target
                    }
                ]);

            var question = (await service.GetSessionQuestionsAsync(1, 1))
                .Should().ContainSingle().Which;

            question.QuestionType.Should().Be(QuestionType.Listening);
            question.Variant.Should().NotBe(QuestionVariant.RecallFromMeaning);
            question.Phase.Should().Be(QuestionPhase.CorrectiveRecall);
            question.PronunciationUrl.Should().Be("https://audio.test/ephemeral.mp3");
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SetListeningModeAsync_MuteAndUnmute_UpdatesUserCooldownAndRefreshesQuestions()
        {
            var (service, deps) = CreateService();
            var userRepo = new Mock<IUserRepository>();
            deps.Uow.SetupGet(x => x.User).Returns(userRepo.Object);

            var target = new Vocabulary
            {
                Id = 10,
                Word = "Lucid",
                Meaning = "minh bạch",
                PronunciationUrl = "https://audio.test/lucid.mp3"
            };
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession
                {
                    Id = 1,
                    UserId = 1,
                    Type = SessionType.Learning,
                    FlowVersion = QuestionFlowVersions.Current,
                    IsCompleted = false
                });
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync([
                    new SessionVocabulary
                    {
                        LearningSessionId = 1,
                        VocabularyId = target.Id,
                        Order = 1,
                        CurrentStageIndex = 3, // Current Stage 3 = Listening
                        IsCompleted = false,
                        Vocabulary = target
                    }
                ]);

            var muteResult = await service.SetListeningModeAsync(1, 1, isMuted: true);

            muteResult.IsListeningMuted.Should().BeTrue();
            muteResult.ListeningMutedUntilUtc.Should().Be(FakeNow.AddMinutes(30));
            muteResult.Questions.Should().ContainSingle()
                .Which.Variant.Should().Be(QuestionVariant.RecallFromMeaning);
            userRepo.Verify(
                r => r.UpdateListeningMutedUntilAsync(1, FakeNow.AddMinutes(30), default),
                Times.Once);

            var unmuteResult = await service.SetListeningModeAsync(1, 1, isMuted: false);

            unmuteResult.IsListeningMuted.Should().BeFalse();
            unmuteResult.ListeningMutedUntilUtc.Should().BeNull();
            unmuteResult.Questions.Should().ContainSingle()
                .Which.QuestionType.Should().Be(QuestionType.Listening);
            userRepo.Verify(
                r => r.UpdateListeningMutedUntilAsync(1, null, default),
                Times.Once);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitAnswer_RecallFromMeaning_EnforcesCooldownAndGradesIdentically()
        {
            var (service, deps) = CreateService();
            var currentMutedUntil = (DateTime?)null;
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.GetUserByIdAsync(1, default))
                .ReturnsAsync(() => new User
                {
                    Id = 1,
                    Email = "learner@example.test",
                    ListeningMutedUntilUtc = currentMutedUntil
                });
            deps.Uow.SetupGet(x => x.User).Returns(userRepo.Object);

            var vocab = new Vocabulary
            {
                Id = 10,
                Word = "Ephemeral",
                Meaning = "ngắn ngủi",
                PronunciationUrl = "https://audio.test/ephemeral.mp3"
            };
            var session = new LearningSession
            {
                Id = 1,
                UserId = 1,
                Type = SessionType.Learning,
                FlowVersion = QuestionFlowVersions.Adaptive,
                CatchRate = 0.65,
                IsCompleted = false
            };
            var sessionVocab = new SessionVocabulary
            {
                LearningSessionId = 1,
                VocabularyId = vocab.Id,
                Order = 1,
                CurrentStageIndex = 4, // Adaptive Stage 4 (Listening)
                IsCompleted = false,
                Vocabulary = vocab
            };
            var progress = new UserVocabularyProgress { UserId = 1, VocabularyId = vocab.Id };

            deps.SessionRepo
                .Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default))
                .ReturnsAsync(session);
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabularyAsync(1, vocab.Id, default))
                .ReturnsAsync(sessionVocab);
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync([sessionVocab]);
            deps.ProgressRepo
                .Setup(r => r.GetUserVocabularyProgressAsync(1, vocab.Id, default))
                .ReturnsAsync(progress);
            AnswerRecord? storedRecord = null;
            deps.AnswerRecordRepo
                .Setup(r => r.GetBySubmissionIdAsync(1, It.IsAny<Guid>(), default))
                .ReturnsAsync((int _, Guid subId, CancellationToken _) =>
                    storedRecord != null && storedRecord.SubmissionId == subId ? storedRecord : null);
            deps.AnswerRecordRepo
                .Setup(r => r.CreateAnswerRecordAsync(It.IsAny<AnswerRecord>(), default))
                .ReturnsAsync((AnswerRecord r, CancellationToken _) =>
                {
                    r.Id = 99;
                    storedRecord = r;
                    return r;
                });

            // 1. Without active cooldown, submitting RecallFromMeaning must be rejected
            var request = new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = vocab.Id,
                QuestionType = QuestionType.FillInBlank,
                Variant = QuestionVariant.RecallFromMeaning,
                Answer = "ephemeral",
                ResponseTimeSeconds = 3.5,
                HintCount = 0
            };
            Func<Task> unmutedAct = () => service.SubmitAnswerAsync(1, 1, request);
            await unmutedAct.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*Question type mismatch*");

            // 2. Within 5-minute grace window after expiry (question rendered just before cooldown ended),
            //    RecallFromMeaning is still accepted and completes the stage cleanly with CatchRate intact
            currentMutedUntil = FakeNow.AddMinutes(-2);
            var result = await service.SubmitAnswerAsync(1, 1, request);

            result.IsCorrect.Should().BeTrue();
            result.IsVocabularyCompleted.Should().BeTrue();
            result.Variant.Should().Be(QuestionVariant.RecallFromMeaning);
            result.CatchRate.Should().Be(0.65);
            storedRecord!.QuestionType.Should().Be(QuestionType.FillInBlank);
            storedRecord.Variant.Should().Be(QuestionVariant.RecallFromMeaning);
            storedRecord.QuestionPhase.Should().Be(QuestionPhase.ProductiveRecall);

            // 3. Idempotent replay returns identical response
            var replay = await service.SubmitAnswerAsync(1, 1, request);
            replay.IsCorrect.Should().BeTrue();
            replay.Variant.Should().Be(QuestionVariant.RecallFromMeaning);
            replay.IsVocabularyCompleted.Should().BeTrue();
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task GetLearningSessionByIdAsync_ExistingSession_ReturnsServerAuthoritativeProgress()
        {
            var (service, deps) = CreateService();
            var session = new LearningSession
            {
                Id = 77,
                UserId = 1,
                Type = SessionType.Learning,
                FlowVersion = QuestionFlowVersions.Adaptive,
                PetId = 5,
                CatchRate = 0.65,
                IsCompleted = false
            };
            var sessionVocabs = new List<SessionVocabulary>
            {
                new() { LearningSessionId = 77, VocabularyId = 1, Order = 1, CurrentStageIndex = 5, IsCompleted = true },
                new() { LearningSessionId = 77, VocabularyId = 2, Order = 2, CurrentStageIndex = 4, IsCompleted = false },
                new() { LearningSessionId = 77, VocabularyId = 3, Order = 3, CurrentStageIndex = 2, IsCompleted = false },
                new() { LearningSessionId = 77, VocabularyId = 4, Order = 4, CurrentStageIndex = 0, IsCompleted = false },
                new() { LearningSessionId = 77, VocabularyId = 5, Order = 5, CurrentStageIndex = 0, IsCompleted = false },
            };

            deps.SessionRepo.Setup(r => r.GetLearningSessionByIdAsync(77, default)).ReturnsAsync(session);
            deps.SessionVocabRepo.Setup(r => r.GetSessionVocabulariesBySessionIdAsync(77, default)).ReturnsAsync(sessionVocabs);
            deps.AnswerRecordRepo.Setup(r => r.GetCorrectAnswerRecordNumberFromSession(77, default)).ReturnsAsync(6);

            var result = await service.GetLearningSessionByIdAsync(1, 77);

            result.Id.Should().Be(77);
            result.PetId.Should().Be(5);
            result.CatchRate.Should().Be(0.65);
            result.VocabularyIds.Should().Equal(1, 2, 3, 4, 5);
            result.CompletedVocabularies.Should().Be(1);
            result.TotalVocabularies.Should().Be(5);
            result.CompletedStageSteps.Should().Be(11);
            result.TotalStageSteps.Should().Be(25);
            result.ProgressPercent.Should().Be(44.0);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitAnswer_FastPreTestAndBonusChallenge_ReportAccurateStageProgress()
        {
            var (service, deps) = CreateService();
            var vocab1 = new Vocabulary { Id = 10, Word = "ephemeral", Meaning = "ngắn ngủi" };
            var vocab2 = new Vocabulary { Id = 11, Word = "lucid", Meaning = "minh bạch" };
            var session = new LearningSession
            {
                Id = 1,
                UserId = 1,
                Type = SessionType.Learning,
                FlowVersion = QuestionFlowVersions.Adaptive,
                CatchRate = 0.60,
                IsCompleted = false
            };
            var sv1 = new SessionVocabulary
            {
                LearningSessionId = 1,
                VocabularyId = vocab1.Id,
                Order = 1,
                CurrentStageIndex = 0,
                IsCompleted = false,
                Vocabulary = vocab1
            };
            var sv2 = new SessionVocabulary
            {
                LearningSessionId = 1,
                VocabularyId = vocab2.Id,
                Order = 2,
                CurrentStageIndex = 0,
                IsCompleted = false,
                Vocabulary = vocab2
            };

            deps.SessionRepo.Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default)).ReturnsAsync(session);
            deps.SessionRepo.Setup(r => r.GetLearningSessionByIdAsync(1, default)).ReturnsAsync(session);
            deps.SessionVocabRepo.Setup(r => r.GetSessionVocabularyAsync(1, vocab1.Id, default)).ReturnsAsync(sv1);
            deps.SessionVocabRepo.Setup(r => r.GetSessionVocabularyAsync(1, vocab2.Id, default)).ReturnsAsync(sv2);
            deps.SessionVocabRepo.Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default)).ReturnsAsync([sv1, sv2]);
            deps.ProgressRepo.Setup(r => r.GetUserVocabularyProgressAsync(1, It.IsAny<int>(), default))
                .ReturnsAsync((int _, int vId, CancellationToken _) => new UserVocabularyProgress { UserId = 1, VocabularyId = vId });

            var stored = new Dictionary<Guid, AnswerRecord>();
            deps.AnswerRecordRepo
                .Setup(r => r.GetBySubmissionIdAsync(1, It.IsAny<Guid>(), default))
                .ReturnsAsync((int _, Guid id, CancellationToken _) => stored.GetValueOrDefault(id));
            deps.AnswerRecordRepo
                .Setup(r => r.CreateAnswerRecordAsync(It.IsAny<AnswerRecord>(), default))
                .ReturnsAsync((AnswerRecord r, CancellationToken _) =>
                {
                    stored[r.SubmissionId] = r;
                    return r;
                });

            // 1. Fast PreTest on vocab1 completes vocab1 immediately (5/10 steps = 50%, 1/2 words)
            var sub1 = Guid.NewGuid();
            var preTestResult = await service.SubmitAnswerAsync(1, 1, new SubmitAnswerRequestDto
            {
                SubmissionId = sub1,
                VocabularyId = vocab1.Id,
                QuestionType = QuestionType.MultipleChoice,
                Variant = QuestionVariant.WordFromMeaning,
                Answer = "ephemeral",
                ResponseTimeSeconds = 2.0,
                HintCount = 0
            });

            preTestResult.IsVocabularyCompleted.Should().BeTrue();
            preTestResult.CompletedVocabularies.Should().Be(1);
            preTestResult.TotalVocabularies.Should().Be(2);
            preTestResult.CompletedStageSteps.Should().Be(5);
            preTestResult.TotalStageSteps.Should().Be(10);
            preTestResult.ProgressPercent.Should().Be(50.0);

            // 2. BonusChallenge on vocab2 boosts CatchRate without changing stage progress
            var bonusResult = await service.SubmitAnswerAsync(1, 1, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = vocab2.Id,
                QuestionType = QuestionType.MultipleChoice,
                Variant = QuestionVariant.WordFromMeaning,
                IsBonusChallenge = true,
                Answer = "lucid",
                ResponseTimeSeconds = 2.0,
                HintCount = 0
            });

            bonusResult.CompletedVocabularies.Should().Be(1);
            bonusResult.TotalVocabularies.Should().Be(2);
            bonusResult.CompletedStageSteps.Should().Be(5);
            bonusResult.TotalStageSteps.Should().Be(10);
            bonusResult.ProgressPercent.Should().Be(50.0);

            // 3. Replaying sub1 returns accurate progress snapshot too
            var replay = await service.SubmitAnswerAsync(1, 1, new SubmitAnswerRequestDto
            {
                SubmissionId = sub1,
                VocabularyId = vocab1.Id,
                QuestionType = QuestionType.MultipleChoice,
                Variant = QuestionVariant.WordFromMeaning,
                Answer = "ephemeral",
                ResponseTimeSeconds = 2.0,
                HintCount = 0
            });
            replay.CompletedVocabularies.Should().Be(1);
            replay.TotalVocabularies.Should().Be(2);
            replay.ProgressPercent.Should().Be(50.0);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task GetSessionQuestions_AdaptiveWithSpeakingStage5_ReturnsSpeakingWithWordAndIpa()
        {
            var (service, deps) = CreateService();
            var target = new Vocabulary
            {
                Id = 10,
                Word = "Ephemeral",
                Meaning = "short-lived",
                Pronunciation = "/ɪˈfɛmərəl/",
                PronunciationUrl = "https://audio.test/ephemeral.mp3"
            };
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession
                {
                    Id = 1,
                    UserId = 1,
                    Type = SessionType.Learning,
                    FlowVersion = QuestionFlowVersions.AdaptiveWithSpeaking,
                    IsCompleted = false
                });
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync([
                    new SessionVocabulary
                    {
                        LearningSessionId = 1,
                        VocabularyId = target.Id,
                        Order = 1,
                        CurrentStageIndex = 5,
                        IsCompleted = false,
                        Vocabulary = target
                    }
                ]);

            var question = (await service.GetSessionQuestionsAsync(1, 1))
                .Should().ContainSingle().Which;

            question.QuestionType.Should().Be(QuestionType.Speaking);
            question.Variant.Should().Be(QuestionVariant.SpeakWord);
            question.Phase.Should().Be(QuestionPhase.ProductiveRecall);
            question.RevealsAnswer.Should().BeFalse();
            question.CountsAsRecall.Should().BeTrue();
            question.Word.Should().Be("Ephemeral");
            question.Pronunciation.Should().Be("/ɪˈfɛmərəl/");
            question.PronunciationUrl.Should().Be("https://audio.test/ephemeral.mp3");
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task GetSessionQuestions_WhenSpeakingCooldownOrDisabled_ConvertsToTypeInsteadOfSpeaking()
        {
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.GetUserByIdAsync(1, default))
                .ReturnsAsync(new User
                {
                    Id = 1,
                    Email = "muted@example.test",
                    SpeakingMutedUntilUtc = FakeNow.AddMinutes(15)
                });

            var (serviceMuted, depsMuted) = CreateService();
            depsMuted.Uow.SetupGet(x => x.User).Returns(userRepo.Object);
            var target = new Vocabulary
            {
                Id = 10,
                Word = "Ephemeral",
                Meaning = "short-lived",
                Description = "Fame is ephemeral.",
                PronunciationUrl = "https://audio.test/ephemeral.mp3"
            };
            var session = new LearningSession
            {
                Id = 1,
                UserId = 1,
                Type = SessionType.Learning,
                FlowVersion = QuestionFlowVersions.AdaptiveWithSpeaking,
                IsCompleted = false
            };
            var sv = new SessionVocabulary
            {
                LearningSessionId = 1,
                VocabularyId = target.Id,
                Order = 1,
                CurrentStageIndex = 5,
                IsCompleted = false,
                Vocabulary = target
            };
            depsMuted.SessionRepo.Setup(r => r.GetLearningSessionByIdAsync(1, default)).ReturnsAsync(session);
            depsMuted.SessionVocabRepo.Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default)).ReturnsAsync([sv]);

            var qMuted = (await serviceMuted.GetSessionQuestionsAsync(1, 1)).Should().ContainSingle().Which;
            qMuted.QuestionType.Should().Be(QuestionType.FillInBlank);
            qMuted.Variant.Should().Be(QuestionVariant.TypeInsteadOfSpeaking);
            qMuted.Word.Should().BeNull();
            qMuted.QuestionPrompt.Should().Be("Fame is ___.");

            var (serviceDisabled, depsDisabled) = CreateService(
                pronunciationOptions: Options.Create(new PronunciationOptions { Enabled = false }));
            depsDisabled.SessionRepo.Setup(r => r.GetLearningSessionByIdAsync(1, default)).ReturnsAsync(session);
            depsDisabled.SessionVocabRepo.Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default)).ReturnsAsync([sv]);

            var qDisabled = (await serviceDisabled.GetSessionQuestionsAsync(1, 1)).Should().ContainSingle().Which;
            qDisabled.QuestionType.Should().Be(QuestionType.FillInBlank);
            qDisabled.Variant.Should().Be(QuestionVariant.TypeInsteadOfSpeaking);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SetSpeakingModeAsync_MuteAndUnmute_UpdatesCooldownAndPreservesListeningCooldown()
        {
            var (service, deps) = CreateService();
            DateTime? currentSpeakingMute = null;
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.UpdateSpeakingMutedUntilAsync(1, It.IsAny<DateTime?>(), default))
                .Callback((int _, DateTime? until, CancellationToken _) => currentSpeakingMute = until)
                .Returns(Task.CompletedTask);
            userRepo.Setup(r => r.GetUserByIdAsync(1, default))
                .ReturnsAsync(() => new User
                {
                    Id = 1,
                    Email = "user@example.test",
                    ListeningMutedUntilUtc = FakeNow.AddMinutes(10),
                    SpeakingMutedUntilUtc = currentSpeakingMute
                });
            deps.Uow.SetupGet(x => x.User).Returns(userRepo.Object);

            var targetListening = new Vocabulary { Id = 10, Word = "Lucid", Meaning = "minh bạch" };
            var targetSpeaking = new Vocabulary { Id = 11, Word = "Ephemeral", Meaning = "ngắn ngủi" };
            deps.SessionRepo
                .Setup(r => r.GetLearningSessionByIdAsync(1, default))
                .ReturnsAsync(new LearningSession
                {
                    Id = 1,
                    UserId = 1,
                    Type = SessionType.Learning,
                    FlowVersion = QuestionFlowVersions.AdaptiveWithSpeaking,
                    IsCompleted = false
                });
            deps.SessionVocabRepo
                .Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync([
                    new SessionVocabulary { LearningSessionId = 1, VocabularyId = targetListening.Id, Order = 1, CurrentStageIndex = 4, Vocabulary = targetListening },
                    new SessionVocabulary { LearningSessionId = 1, VocabularyId = targetSpeaking.Id, Order = 2, CurrentStageIndex = 5, Vocabulary = targetSpeaking },
                ]);

            var muteResult = await service.SetSpeakingModeAsync(1, 1, isMuted: true);

            muteResult.IsSpeakingMuted.Should().BeTrue();
            muteResult.SpeakingMutedUntilUtc.Should().Be(FakeNow.AddMinutes(30));
            muteResult.Questions.Should().Contain(q => q.VocabularyId == targetListening.Id && q.Variant == QuestionVariant.RecallFromMeaning);
            muteResult.Questions.Should().Contain(q => q.VocabularyId == targetSpeaking.Id && q.Variant == QuestionVariant.TypeInsteadOfSpeaking);

            var unmuteResult = await service.SetSpeakingModeAsync(1, 1, isMuted: false);

            unmuteResult.IsSpeakingMuted.Should().BeFalse();
            unmuteResult.SpeakingMutedUntilUtc.Should().BeNull();
            unmuteResult.Questions.Should().Contain(q => q.VocabularyId == targetSpeaking.Id && q.QuestionType == QuestionType.Speaking);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitSpeakingAnswerAsync_NeedsPracticeAllowsOneInPlaceRetryThenFailsAndReplayWorks()
        {
            var providerMock = new Mock<IPronunciationAssessmentProvider>();
            var scoreQueue = new Queue<PronunciationAssessmentOutput>(new[]
            {
                new PronunciationAssessmentOutput { AccuracyScore = 58, FluencyScore = 58, CompletenessScore = 80, PronunciationScore = 58, Confidence = 0.9 },
                new PronunciationAssessmentOutput { AccuracyScore = 60, FluencyScore = 60, CompletenessScore = 80, PronunciationScore = 60, Confidence = 0.9 },
                new PronunciationAssessmentOutput { AccuracyScore = 85, FluencyScore = 82, CompletenessScore = 100, PronunciationScore = 85, Confidence = 0.95 },
            });
            providerMock
                .Setup(p => p.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => scoreQueue.Dequeue());

            var (service, deps) = CreateService(pronunciationProvider: providerMock.Object);
            var vocab = new Vocabulary { Id = 10, Word = "ephemeral", Meaning = "ngắn ngủi" };
            var session = new LearningSession
            {
                Id = 1,
                UserId = 1,
                Type = SessionType.Learning,
                FlowVersion = QuestionFlowVersions.AdaptiveWithSpeaking,
                CatchRate = 0.70,
                IsCompleted = false
            };
            var sv = new SessionVocabulary
            {
                LearningSessionId = 1,
                VocabularyId = vocab.Id,
                Order = 1,
                CurrentStageIndex = 5,
                IsCompleted = false,
                Vocabulary = vocab
            };
            var progress = new UserVocabularyProgress { UserId = 1, VocabularyId = vocab.Id };

            deps.SessionRepo.Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default)).ReturnsAsync(session);
            deps.SessionRepo.Setup(r => r.GetLearningSessionByIdAsync(1, default)).ReturnsAsync(session);
            deps.SessionVocabRepo.Setup(r => r.GetSessionVocabularyAsync(1, vocab.Id, default)).ReturnsAsync(sv);
            deps.SessionVocabRepo.Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default)).ReturnsAsync([sv]);
            deps.ProgressRepo.Setup(r => r.GetUserVocabularyProgressAsync(1, vocab.Id, default)).ReturnsAsync(progress);

            var records = new List<AnswerRecord>();
            deps.AnswerRecordRepo
                .Setup(r => r.GetAllAnswerRecordAttemptsForVocabInSession(1, vocab.Id, default))
                .ReturnsAsync(() => records.ToList());
            deps.AnswerRecordRepo
                .Setup(r => r.GetBySubmissionIdAsync(1, It.IsAny<Guid>(), default))
                .ReturnsAsync((int _, Guid id, CancellationToken _) => records.FirstOrDefault(r => r.SubmissionId == id));
            deps.AnswerRecordRepo
                .Setup(r => r.CreateAnswerRecordAsync(It.IsAny<AnswerRecord>(), default))
                .ReturnsAsync((AnswerRecord r, CancellationToken _) =>
                {
                    r.Id = records.Count + 1;
                    records.Add(r);
                    return r;
                });

            var wav = CreateValidTestWavBytes();

            // 1. First NeedsPractice (58) -> immediate in-place retry allowed (Stage stays 5, CatchRate intact)
            var sub1 = Guid.NewGuid();
            var retryResp = await service.SubmitSpeakingAnswerAsync(1, 1, new SubmitSpeakingAnswerRequestDto
            {
                SubmissionId = sub1,
                VocabularyId = vocab.Id,
                ResponseTimeSeconds = 2.0,
                HintCount = 0,
                AudioBytes = wav,
                AudioContentType = "audio/wav"
            });

            retryResp.IsCorrect.Should().BeFalse();
            retryResp.AllowImmediateRetry.Should().BeTrue();
            retryResp.AnswerOutcome.Should().Be(AnswerOutcome.NearMiss);
            retryResp.NewStageIndex.Should().Be(5);
            retryResp.CatchRate.Should().Be(0.70);
            retryResp.PronunciationScore.Should().Be(58);

            // 2. Second NeedsPractice (60) -> retry already consumed; transitions back to Stage 4 Listening & penalizes CatchRate
            var failResp = await service.SubmitSpeakingAnswerAsync(1, 1, new SubmitSpeakingAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = vocab.Id,
                ResponseTimeSeconds = 2.0,
                HintCount = 0,
                AudioBytes = wav,
                AudioContentType = "audio/wav"
            });

            failResp.IsCorrect.Should().BeFalse();
            failResp.AllowImmediateRetry.Should().BeFalse();
            failResp.AnswerOutcome.Should().Be(AnswerOutcome.Forgotten);
            failResp.NewStageIndex.Should().Be(4);
            failResp.CatchRate.Should().BeApproximately(0.65, 0.0001);

            // 3. Re-enter Stage 5 and score 85 -> completes vocabulary; replay returns cached score without invoking provider
            sv.CurrentStageIndex = 5;
            var passSubId = Guid.NewGuid();
            var passResp = await service.SubmitSpeakingAnswerAsync(1, 1, new SubmitSpeakingAnswerRequestDto
            {
                SubmissionId = passSubId,
                VocabularyId = vocab.Id,
                ResponseTimeSeconds = 1.8,
                HintCount = 0,
                AudioBytes = wav,
                AudioContentType = "audio/wav"
            });

            passResp.IsCorrect.Should().BeTrue();
            passResp.IsVocabularyCompleted.Should().BeTrue();
            passResp.PronunciationScore.Should().Be(85);
            providerMock.Verify(
                p => p.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Exactly(3));

            var replayResp = await service.SubmitSpeakingAnswerAsync(1, 1, new SubmitSpeakingAnswerRequestDto
            {
                SubmissionId = passSubId,
                VocabularyId = vocab.Id,
                ResponseTimeSeconds = 1.8,
                HintCount = 0,
                AudioBytes = wav,
                AudioContentType = "audio/wav"
            });
            replayResp.IsCorrect.Should().BeTrue();
            replayResp.PronunciationScore.Should().Be(85);
            providerMock.Verify(
                p => p.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Exactly(3));
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task SubmitSpeakingAnswerAsync_WhenRecognizedMismatchOrUnavailable_BehavesCorrectly()
        {
            var providerMock = new Mock<IPronunciationAssessmentProvider>();
            providerMock
                .Setup(p => p.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PronunciationAssessmentOutput
                {
                    AccuracyScore = 72,
                    FluencyScore = 70,
                    CompletenessScore = 100,
                    PronunciationScore = 72,
                    Confidence = 0.9,
                    QualityFlags = ["RECOGNIZED_TEXT_MISMATCH"]
                });

            var (serviceMismatch, depsMismatch) = CreateService(pronunciationProvider: providerMock.Object);
            var vocab = new Vocabulary { Id = 10, Word = "ephemeral", Meaning = "ngắn ngủi" };
            var session = new LearningSession
            {
                Id = 1,
                UserId = 1,
                Type = SessionType.Learning,
                FlowVersion = QuestionFlowVersions.AdaptiveWithSpeaking,
                CatchRate = 0.70,
                IsCompleted = false
            };
            var sv = new SessionVocabulary
            {
                LearningSessionId = 1,
                VocabularyId = vocab.Id,
                Order = 1,
                CurrentStageIndex = 5,
                IsCompleted = false,
                Vocabulary = vocab
            };
            depsMismatch.SessionRepo.Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default)).ReturnsAsync(session);
            depsMismatch.SessionVocabRepo.Setup(r => r.GetSessionVocabularyAsync(1, vocab.Id, default)).ReturnsAsync(sv);
            depsMismatch.SessionVocabRepo.Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default)).ReturnsAsync([sv]);
            depsMismatch.ProgressRepo.Setup(r => r.GetUserVocabularyProgressAsync(1, vocab.Id, default))
                .ReturnsAsync(new UserVocabularyProgress { UserId = 1, VocabularyId = vocab.Id });

            var wav = CreateValidTestWavBytes();
            var mismatchResp = await serviceMismatch.SubmitSpeakingAnswerAsync(1, 1, new SubmitSpeakingAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = vocab.Id,
                ResponseTimeSeconds = 2.0,
                AudioBytes = wav,
                AudioContentType = "audio/wav"
            });

            mismatchResp.IsCorrect.Should().BeFalse();
            mismatchResp.AllowImmediateRetry.Should().BeFalse();
            mismatchResp.AnswerOutcome.Should().Be(AnswerOutcome.Forgotten);
            mismatchResp.PronunciationScore.Should().Be(35);
            mismatchResp.NewStageIndex.Should().Be(4);

            var (serviceUnavailable, depsUnavailable) = CreateService(
                pronunciationProvider: null,
                pronunciationOptions: Options.Create(new PronunciationOptions { Enabled = false }));
            sv.CurrentStageIndex = 5;
            depsUnavailable.SessionRepo.Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default)).ReturnsAsync(session);
            depsUnavailable.SessionVocabRepo.Setup(r => r.GetSessionVocabularyAsync(1, vocab.Id, default)).ReturnsAsync(sv);

            Func<Task> act = () => serviceUnavailable.SubmitSpeakingAnswerAsync(1, 1, new SubmitSpeakingAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = vocab.Id,
                ResponseTimeSeconds = 1.0,
                AudioBytes = wav,
                AudioContentType = "audio/wav"
            });
            await act.Should().ThrowAsync<PronunciationUnavailableException>();
            sv.CurrentStageIndex.Should().Be(5);
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task AdaptiveV5_PreTestAndMeaningFromWord_HideMeaningInDtoAndPreventEarlyCompletion()
        {
            var (service, deps) = CreateService();
            var target = new Vocabulary { Id = 10, Word = "apple", Meaning = "Quả táo", Description = "An apple a day." };
            var distractor1 = new Vocabulary { Id = 11, Word = "banana", Meaning = "Quả chuối" };
            var distractor2 = new Vocabulary { Id = 12, Word = "cherry", Meaning = "Quả anh đào" };
            var session = new LearningSession
            {
                Id = 1,
                UserId = 1,
                Type = SessionType.Learning,
                FlowVersion = QuestionFlowVersions.AdaptiveV5,
                CatchRate = 0.70,
                IsCompleted = false
            };
            var svTarget = new SessionVocabulary { LearningSessionId = 1, VocabularyId = target.Id, Order = 1, CurrentStageIndex = 0, Vocabulary = target };
            var svOther1 = new SessionVocabulary { LearningSessionId = 1, VocabularyId = distractor1.Id, Order = 2, CurrentStageIndex = 0, Vocabulary = distractor1 };
            var svOther2 = new SessionVocabulary { LearningSessionId = 1, VocabularyId = distractor2.Id, Order = 3, CurrentStageIndex = 0, Vocabulary = distractor2 };

            deps.SessionRepo.Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default)).ReturnsAsync(session);
            deps.SessionRepo.Setup(r => r.GetLearningSessionByIdAsync(1, default)).ReturnsAsync(session);
            deps.SessionVocabRepo.Setup(r => r.GetSessionVocabularyAsync(1, target.Id, default)).ReturnsAsync(svTarget);
            deps.SessionVocabRepo.Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync([svTarget, svOther1, svOther2]);
            deps.ProgressRepo.Setup(r => r.GetUserVocabularyProgressAsync(1, target.Id, default))
                .ReturnsAsync(new UserVocabularyProgress { UserId = 1, VocabularyId = target.Id });

            // Fast PreTest (2.0s, 0 hints) jumps to Stage 4 Listening instead of completing early
            var fastPreTestResp = await service.SubmitAnswerAsync(1, 1, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = target.Id,
                QuestionType = QuestionType.MultipleChoice,
                Variant = QuestionVariant.WordFromMeaning,
                Answer = "apple",
                ResponseTimeSeconds = 2.0,
                HintCount = 0
            });

            fastPreTestResp.IsCorrect.Should().BeTrue();
            fastPreTestResp.IsVocabularyCompleted.Should().BeFalse();
            fastPreTestResp.NewStageIndex.Should().Be(4);

            // Stage 2 Recognition (MeaningFromWord) hides Meaning in DTO payload and grades Vietnamese meaning
            svTarget.CurrentStageIndex = 2;
            var questions = await service.GetSessionQuestionsAsync(1, 1);
            var recognitionQ = questions.Single(q => q.VocabularyId == target.Id);
            recognitionQ.QuestionType.Should().Be(QuestionType.MultipleChoice);
            recognitionQ.Variant.Should().Be(QuestionVariant.MeaningFromWord);
            recognitionQ.QuestionPrompt.Should().Be("apple");
            recognitionQ.Word.Should().BeNull();
            recognitionQ.Meaning.Should().BeNull();
            recognitionQ.Options.Should().Contain("Quả táo");

            var recognitionResp = await service.SubmitAnswerAsync(1, 1, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = target.Id,
                QuestionType = QuestionType.MultipleChoice,
                Variant = QuestionVariant.MeaningFromWord,
                Answer = "Quả táo",
                ResponseTimeSeconds = 3.0,
                HintCount = 0
            });

            recognitionResp.IsCorrect.Should().BeTrue();
            recognitionResp.CorrectAnswer.Should().Be("Quả táo");
            recognitionResp.NewStageIndex.Should().Be(3); // FillInContext next
        }

        [Fact]
        [Trait("Suite", "MandatoryQuestionFlow")]
        public async Task AdaptiveV5_WrongWord_GeneratesContrastiveBonusOnceAndBlocksFarming()
        {
            var (service, deps) = CreateService();
            var target = new Vocabulary { Id = 10, Word = "apple", Meaning = "Quả táo" };
            var confused = new Vocabulary { Id = 11, Word = "banana", Meaning = "Quả chuối" };
            var extra1 = new Vocabulary { Id = 12, Word = "cherry", Meaning = "Quả anh đào" };
            var extra2 = new Vocabulary { Id = 13, Word = "mango", Meaning = "Quả xoài" };
            var session = new LearningSession
            {
                Id = 1,
                UserId = 1,
                Type = SessionType.Learning,
                FlowVersion = QuestionFlowVersions.AdaptiveV5,
                CatchRate = 0.50,
                IsCompleted = false
            };
            var svTarget = new SessionVocabulary { LearningSessionId = 1, VocabularyId = target.Id, Order = 1, CurrentStageIndex = 0, Vocabulary = target };
            var svConfused = new SessionVocabulary { LearningSessionId = 1, VocabularyId = confused.Id, Order = 2, CurrentStageIndex = 0, Vocabulary = confused };
            var svExtra1 = new SessionVocabulary { LearningSessionId = 1, VocabularyId = extra1.Id, Order = 3, CurrentStageIndex = 0, Vocabulary = extra1 };
            var svExtra2 = new SessionVocabulary { LearningSessionId = 1, VocabularyId = extra2.Id, Order = 4, CurrentStageIndex = 0, Vocabulary = extra2 };

            var records = new List<AnswerRecord>();
            deps.SessionRepo.Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, default)).ReturnsAsync(session);
            deps.SessionRepo.Setup(r => r.GetLearningSessionByIdAsync(1, default)).ReturnsAsync(session);
            deps.SessionVocabRepo.Setup(r => r.GetSessionVocabularyAsync(1, target.Id, default)).ReturnsAsync(svTarget);
            deps.SessionVocabRepo.Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, default))
                .ReturnsAsync([svTarget, svConfused, svExtra1, svExtra2]);
            deps.ProgressRepo.Setup(r => r.GetUserVocabularyProgressAsync(1, target.Id, default))
                .ReturnsAsync(new UserVocabularyProgress { UserId = 1, VocabularyId = target.Id });
            deps.AnswerRecordRepo.Setup(r => r.GetAnswerRecordsForSessionAsync(1, default))
                .ReturnsAsync(() => records.ToList());
            deps.AnswerRecordRepo.Setup(r => r.CreateAnswerRecordAsync(It.IsAny<AnswerRecord>(), default))
                .ReturnsAsync((AnswerRecord r, CancellationToken _) =>
                {
                    r.Id = records.Count + 1;
                    records.Add(r);
                    return r;
                });

            // 1. WrongWord at PreTest (answers "banana" for "apple") -> WrongWord + stage becomes 1 (Flashcard)
            var wrongResp = await service.SubmitAnswerAsync(1, 1, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = target.Id,
                QuestionType = QuestionType.MultipleChoice,
                Variant = QuestionVariant.WordFromMeaning,
                Answer = "banana",
                ResponseTimeSeconds = 3.0,
                HintCount = 0
            });

            wrongResp.AnswerOutcome.Should().Be(AnswerOutcome.WrongWord);
            wrongResp.NewStageIndex.Should().Be(1);
            session.CatchRate.Should().BeApproximately(0.45, 0.0001);

            // 2. GetSessionQuestions emits contrastive BonusChallenge right before target's Flashcard retry
            var batch = (await service.GetSessionQuestionsAsync(1, 1)).ToList();
            var targetIndices = batch
                .Select((q, idx) => (q, idx))
                .Where(x => x.q.VocabularyId == target.Id)
                .ToList();

            targetIndices.Should().HaveCount(2);
            var bonusQ = targetIndices[0].q;
            var regularQ = targetIndices[1].q;
            targetIndices[1].idx.Should().Be(targetIndices[0].idx + 1);
            bonusQ.IsBonusChallenge.Should().BeTrue();
            bonusQ.Phase.Should().Be(QuestionPhase.BonusChallenge);
            bonusQ.QuestionType.Should().Be(QuestionType.MultipleChoice);
            bonusQ.Word.Should().BeNull();
            bonusQ.Options.Should().Contain(["apple", "banana"]);
            regularQ.IsBonusChallenge.Should().BeFalse();
            regularQ.QuestionType.Should().Be(QuestionType.Flashcard);

            // 3. Answering contrastive BonusChallenge boosts CatchRate by +0.05 without moving Stage 1
            var bonusResp = await service.SubmitAnswerAsync(1, 1, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = target.Id,
                QuestionType = QuestionType.MultipleChoice,
                Variant = QuestionVariant.WordFromMeaning,
                IsBonusChallenge = true,
                Answer = "apple",
                ResponseTimeSeconds = 2.0,
                HintCount = 0
            });

            bonusResp.IsCorrect.Should().BeTrue();
            bonusResp.IsBonusChallenge.Should().BeTrue();
            bonusResp.BonusCatchRateAwarded.Should().Be(0.05);
            bonusResp.NewStageIndex.Should().Be(1);
            session.CatchRate.Should().BeApproximately(0.50, 0.0001);

            // 4. Consumed BonusChallenge disappears from subsequent batches and cannot be re-farmed
            var refreshedBatch = (await service.GetSessionQuestionsAsync(1, 1)).ToList();
            refreshedBatch.Should().NotContain(q => q.IsBonusChallenge);

            Func<Task> farmAct = () => service.SubmitAnswerAsync(1, 1, new SubmitAnswerRequestDto
            {
                SubmissionId = Guid.NewGuid(),
                VocabularyId = target.Id,
                QuestionType = QuestionType.MultipleChoice,
                Variant = QuestionVariant.WordFromMeaning,
                IsBonusChallenge = true,
                Answer = "apple",
                ResponseTimeSeconds = 1.0,
                HintCount = 0
            });
            await farmAct.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*No pending bonus challenge*");
        }

        private static byte[] CreateValidTestWavBytes()
        {
            const int sampleCount = 160;
            var buffer = new byte[44 + sampleCount * 2];
            "RIFF"u8.CopyTo(buffer.AsSpan(0, 4));
            BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(4, 4), (uint)(buffer.Length - 8));
            "WAVE"u8.CopyTo(buffer.AsSpan(8, 4));
            "fmt "u8.CopyTo(buffer.AsSpan(12, 4));
            BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(16, 4), 16);
            BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(20, 2), 1);
            BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(22, 2), 1);
            BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(24, 4), 16000);
            BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(28, 4), 32000);
            BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(32, 2), 2);
            BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(34, 2), 16);
            "data"u8.CopyTo(buffer.AsSpan(36, 4));
            BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(40, 4), (uint)(sampleCount * 2));
            return buffer;
        }

        #endregion
    }
}
