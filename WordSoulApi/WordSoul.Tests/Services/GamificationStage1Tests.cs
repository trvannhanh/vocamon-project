using FluentAssertions;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Moq;
using System.Data;
using WordSoul.Application.Common;
using WordSoul.Application.DTOs.LearningSession;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Learning.InitialRecall;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Application.Learning.ReviewOutcome;
using WordSoul.Application.Policies;
using WordSoul.Application.Services;
using WordSoul.Application.Services.SRS;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services
{
    public class GamificationStage1Tests
    {
        private sealed class MutableTimeProvider(DateTime initialUtc) : ITimeProvider
        {
            public DateTime UtcNow { get; set; } = initialUtc;
        }

        [Fact]
        public async Task UserService_GetUserByIdAsync_PreservesStreakFromYesterdayInVietnamTimezoneAndFlagsAtRisk()
        {
            // 2026-11-25 17:30 UTC == 2026-11-26 00:30 UTC+7 ("today" in UTC+7)
            // Yesterday in UTC+7 is 2026-11-25 (e.g. 2026-11-25 16:30 UTC == 23:30 UTC+7)
            // Day before in UTC+7 is 2026-11-24 (e.g. 2026-11-24 10:00 UTC)
            var nowUtc = new DateTime(2026, 11, 25, 17, 30, 0, DateTimeKind.Utc);
            var timeProvider = new MutableTimeProvider(nowUtc);

            var uowMock = new Mock<IUnitOfWork>();
            var userRepoMock = new Mock<IUserRepository>();
            uowMock.SetupGet(x => x.User).Returns(userRepoMock.Object);

            userRepoMock
                .Setup(x => x.GetUserWithRelationsAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new User
                {
                    Id = 1,
                    Username = "learner",
                    Email = "learner@test.com",
                    PasswordHash = "h",
                    XP = 120,
                    HintBalance = 2
                });

            userRepoMock
                .Setup(x => x.GetLearningSessionDatesAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    new DateTime(2026, 11, 25, 16, 30, 0, DateTimeKind.Utc), // 2026-11-25 23:30 UTC+7
                    new DateTime(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc),  // 2026-11-24 17:00 UTC+7
                ]);

            var service = new UserService(
                uowMock.Object,
                new Mock<IActivityLogService>().Object,
                new Mock<ILogger<UserService>>().Object,
                timeProvider);

            var atRiskProfile = await service.GetUserByIdAsync(1);

            atRiskProfile.StreakDays.Should().Be(2);
            atRiskProfile.IsStreakAtRiskToday.Should().BeTrue();

            // Once a session completes on 2026-11-26 UTC+7 (2026-11-25 17:20 UTC), streak rises and risk clears.
            userRepoMock
                .Setup(x => x.GetLearningSessionDatesAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    new DateTime(2026, 11, 25, 17, 20, 0, DateTimeKind.Utc), // 2026-11-26 00:20 UTC+7
                    new DateTime(2026, 11, 25, 16, 30, 0, DateTimeKind.Utc),
                    new DateTime(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc),
                ]);

            var safeProfile = await service.GetUserByIdAsync(1);

            safeProfile.StreakDays.Should().Be(3);
            safeProfile.IsStreakAtRiskToday.Should().BeFalse();

            // Gap of >1 day breaks the streak cleanly.
            timeProvider.UtcNow = new DateTime(2026, 11, 27, 17, 30, 0, DateTimeKind.Utc); // 2026-11-28 UTC+7
            var brokenProfile = await service.GetUserByIdAsync(1);
            brokenProfile.StreakDays.Should().Be(0);
            brokenProfile.IsStreakAtRiskToday.Should().BeFalse();
        }

        [Fact]
        public async Task ConsumeSessionHintAsync_UsesFreeShieldOnceEvenAtZeroBalance_ThenFallsBackAndRespectsExpiry()
        {
            var now = new DateTime(2026, 11, 26, 8, 0, 0, DateTimeKind.Utc);
            var timeProvider = new MutableTimeProvider(now);
            var (service, uowMock, sessionRepo, userRepo, _) = CreateLearningSessionService(timeProvider);

            var user = new User { Id = 1, Username = "u1", Email = "u1@test.com", PasswordHash = "h", HintBalance = 0 };
            var session = new LearningSession
            {
                Id = 10,
                UserId = 1,
                BuffPetId = 5,
                PetHintShield = true,
                PetHintShieldConsumed = false,
                PetEffectPolicyVersion = "PET-EFFECTS-1.0.0",
                PetEffectValidUntilUtc = now.AddHours(24)
            };

            userRepo.Setup(x => x.GetUserByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(user);
            sessionRepo.Setup(x => x.GetLearningSessionByIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(session);

            // First consume uses Psychic shield without deducting HintBalance
            var first = await service.ConsumeSessionHintAsync(1, 10);
            first.UsedPetShield.Should().BeTrue();
            first.PetHintShieldConsumed.Should().BeTrue();
            first.RemainingHintBalance.Should().Be(0);
            session.PetHintShieldConsumed.Should().BeTrue();

            // Second consume with HintBalance == 0 fails
            var actEmpty = () => service.ConsumeSessionHintAsync(1, 10);
            await actEmpty.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Insufficient hint balance*");

            // With HintBalance == 2, second consume deducts user balance
            user.HintBalance = 2;
            var second = await service.ConsumeSessionHintAsync(1, 10);
            second.UsedPetShield.Should().BeFalse();
            second.PetHintShieldConsumed.Should().BeTrue();
            second.RemainingHintBalance.Should().Be(1);
            user.HintBalance.Should().Be(1);

            // Expired snapshot cannot grant shield even if unconsumed
            var expiredSession = new LearningSession
            {
                Id = 11,
                UserId = 1,
                BuffPetId = 5,
                PetHintShield = true,
                PetHintShieldConsumed = false,
                PetEffectPolicyVersion = "PET-EFFECTS-1.0.0",
                PetEffectValidUntilUtc = now.AddMinutes(-1)
            };
            sessionRepo.Setup(x => x.GetLearningSessionByIdAsync(11, It.IsAny<CancellationToken>())).ReturnsAsync(expiredSession);

            var expiredCall = await service.ConsumeSessionHintAsync(1, 11);
            expiredCall.UsedPetShield.Should().BeFalse();
            expiredCall.RemainingHintBalance.Should().Be(0);
            expiredSession.PetHintShieldConsumed.Should().BeFalse();
        }

        [Fact]
        public async Task CompleteSessionAsync_WhenPetSnapshotExpired_UsesBaselineXpAndRecordsDynamicPetExpAndOutboxFlags()
        {
            var now = new DateTime(2026, 11, 26, 10, 0, 0, DateTimeKind.Utc);
            var timeProvider = new MutableTimeProvider(now);
            var (service, uowMock, sessionRepo, userRepo, mocks) = CreateLearningSessionService(timeProvider);

            var session = new LearningSession
            {
                Id = 20,
                UserId = 1,
                Type = SessionType.Learning,
                VocabularySetId = 9,
                PetId = 7,
                BuffPetId = 3,
                CatchRate = 0.65,
                PetXpMultiplier = 1.4,
                PetCatchBonus = 0.15,
                PetEffectPolicyVersion = "PET-EFFECTS-1.0.0",
                PetEffectValidUntilUtc = now.AddMinutes(-5), // Expired!
                IsCompleted = false
            };

            sessionRepo.Setup(x => x.GetLearningSessionByIdAsync(20, It.IsAny<CancellationToken>())).ReturnsAsync(session);
            mocks.SessionVocabRepo.Setup(x => x.GetSessionVocabulariesBySessionIdAsync(20, It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    new SessionVocabulary { VocabularyId = 1, IsCompleted = true },
                    new SessionVocabulary { VocabularyId = 2, IsCompleted = true },
                    new SessionVocabulary { VocabularyId = 3, IsCompleted = true },
                    new SessionVocabulary { VocabularyId = 4, IsCompleted = true },
                    new SessionVocabulary { VocabularyId = 5, IsCompleted = true }
                ]);
            mocks.AnswerRecordRepo.Setup(x => x.GetAnswerRecordsForSessionAsync(20, It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    new AnswerRecord { Answer = "a", IsCorrect = true, QuestionPhase = QuestionPhase.InitialRecall },
                    new AnswerRecord { Answer = "b", IsCorrect = true, QuestionPhase = QuestionPhase.InitialRecall },
                    new AnswerRecord { Answer = "c", IsCorrect = false, QuestionPhase = QuestionPhase.InitialRecall },
                    new AnswerRecord { Answer = "c", IsCorrect = true, QuestionPhase = QuestionPhase.CorrectiveRecall },
                    new AnswerRecord { Answer = "d", IsCorrect = false, QuestionPhase = QuestionPhase.BonusChallenge }
                ]);
            mocks.VocabSetRepo.Setup(x => x.GetVocabularySetByIdAsync(9, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new VocabularySet { Id = 9, Title = "Set", IsActive = true, IsPublic = true });
            mocks.UserVocabSetRepo.Setup(x => x.GetUserVocabularySetAsync(1, 9, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserVocabularySet { UserId = 1, VocabularySetId = 9, IsCompleted = false });
            mocks.SetVocabRepo.Setup(x => x.GetUnlearnedVocabulariesFromSetAsync(1, 9, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
            userRepo.Setup(x => x.GetUserByIdAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new User { Id = 1, Username = "u", Email = "u@test.com", PasswordHash = "h" });
            mocks.UserOwnedPetRepo.Setup(x => x.GetActiveOwnedPetByUserIdAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserOwnedPet { Id = 88, UserId = 1, PetId = 7, Level = 2, Experience = 10 });
            mocks.PetRepo.Setup(x => x.GetPetByIdAsync(7, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Pet { Id = 7, Name = "Flare", Rarity = PetRarity.Rare, Type = PetType.Ember });
            mocks.UserOwnedPetService.Setup(x => x.GrantPetAsync(1, 7, It.IsAny<double>(), "M03", "learning-session:20", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PetGrantResult(false, true, "GRANTED", null, null, []));
            mocks.UserOwnedPetService.Setup(x => x.AwardPetExperienceAsync(1, 88, It.IsAny<int>(), "M03", "learning-session:20:active-pet-xp", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UpgradePetDto { PetId = 7, Level = 2, Experience = 98 });

            LearningSessionCompletedOutboxMessage? capturedOutbox = null;
            sessionRepo.Setup(x => x.AddCompletionOutboxAsync(It.IsAny<LearningSessionCompletedOutboxMessage>(), It.IsAny<CancellationToken>()))
                .Callback<LearningSessionCompletedOutboxMessage, CancellationToken>((m, _) => capturedOutbox = m)
                .Returns(Task.CompletedTask);

            var result = (CompleteLearningSessionResponseDto)await service.CompleteSessionAsync(1, 20, SessionType.Learning);

            // Expired snapshot reverts multiplier from 1.4 -> 1.0 against new default 70 XP
            result.XpEarned.Should().Be(70);
            result.AppliedPetEffects.Should().BeEmpty();

            // CatchRate subtracts snapshot bonus (0.65 - 0.15 = 0.50) because expired
            mocks.UserOwnedPetService.Verify(x => x.GrantPetAsync(
                1, 7, 0.50, "M03", "learning-session:20", It.IsAny<CancellationToken>()), Times.Once);

            // Dynamic Pet EXP: 3/4 non-bonus accuracy (0.75) * 5 words -> Round(50 + 50*0.75) = 88
            mocks.UserOwnedPetService.Verify(x => x.AwardPetExperienceAsync(
                1, 88, 88, "M03", "learning-session:20:active-pet-xp", It.IsAny<CancellationToken>()), Times.Once);

            capturedOutbox.Should().NotBeNull();
            capturedOutbox!.IsNewPetCaught.Should().BeTrue();
            capturedOutbox.IsVocabularySetNewlyCompleted.Should().BeTrue();
        }

        [Fact]
        public async Task SRSService_TriggersMasterWordsAchievementOnlyOnFirstTransitionToMastered()
        {
            var uowMock = new Mock<IUnitOfWork>();
            var progressRepoMock = new Mock<IUserVocabularyProgressRepository>();
            var achievementServiceMock = new Mock<IUserAchievementService>();
            var settingsProvider = new Mock<ISrsAlgorithmSettingsProvider>();
            settingsProvider.Setup(x => x.GetSettingsAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(SrsAlgorithmSettings.Default);

            uowMock.SetupGet(x => x.UserVocabularyProgress).Returns(progressRepoMock.Object);
            progressRepoMock.Setup(x => x.UpdateSrsParametersAsync(It.IsAny<UserVocabularyProgress>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((UserVocabularyProgress p, CancellationToken _) => p);

            var now = new DateTime(2026, 11, 26, 9, 0, 0, DateTimeKind.Utc);
            // Rep >= 2 and Interval >= 21 after good review crosses into Mastered
            var progress = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 42,
                EasinessFactor = 2.6,
                Interval = 15,
                Repetition = 3,
                MemoryState = "Review",
                FirstLearnedAt = now.AddDays(-20),
                MasteredAt = null,
                NextReviewTime = now
            };
            progressRepoMock.Setup(x => x.GetUserVocabularyProgressAsync(1, 42, It.IsAny<CancellationToken>()))
                .ReturnsAsync(progress);

            var srsService = new SRSService(
                uowMock.Object,
                new SRSAlgorithm(),
                new Mock<ILogger<SRSService>>().Object,
                new MutableTimeProvider(now),
                settingsProvider.Object,
                achievementService: achievementServiceMock.Object);

            var firstMastery = await srsService.UpdateAfterReviewAsync(1, 42, grade: 5);
            firstMastery.MemoryState.Should().Be("Mastered");
            progress.MasteredAt.Should().Be(now);
            achievementServiceMock.Verify(x => x.UpdateAchievementProgressAsync(
                1, ConditionType.MasterWords, 1, It.IsAny<CancellationToken>()), Times.Once);

            // Second review when already mastered must not re-increment
            await srsService.UpdateAfterReviewAsync(1, 42, grade: 5);
            achievementServiceMock.Verify(x => x.UpdateAchievementProgressAsync(
                1, ConditionType.MasterWords, 1, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UserAchievementService_WhenTransactionAlreadyActive_SkipsNestedTransaction()
        {
            var uowMock = new Mock<IUnitOfWork>();
            var userAchievementRepo = new Mock<IUserAchievementRepository>();
            var achievementRepo = new Mock<IAchievementRepository>();

            uowMock.SetupGet(x => x.HasActiveTransaction).Returns(true);
            uowMock.SetupGet(x => x.UserAchievement).Returns(userAchievementRepo.Object);
            uowMock.SetupGet(x => x.Achievement).Returns(achievementRepo.Object);
            uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var achievement = new Achievement { Id = 1, Name = "Collector", ConditionType = ConditionType.CatchedPets, ConditionValue = 1 };
            var state = new UserAchievement { Id = 10, AchievementId = 1, Achievement = achievement, UserId = 1, ProgressValue = 0 };

            achievementRepo.Setup(x => x.GetAchievementsAsync(ConditionType.CatchedPets, 1, int.MaxValue, It.IsAny<CancellationToken>()))
                .ReturnsAsync([achievement]);
            userAchievementRepo.Setup(x => x.GetUserAchievementAsync(1, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(state);

            var service = new UserAchievementService(
                uowMock.Object,
                new Mock<IUserInventoryService>().Object,
                new MutableTimeProvider(new DateTime(2026, 11, 26, 0, 0, 0, DateTimeKind.Utc)));

            await service.UpdateAchievementProgressAsync(1, ConditionType.CatchedPets, 1);

            state.IsCompleted.Should().BeTrue();
            uowMock.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        private sealed record LearningSessionTestMocks(
            Mock<ISessionVocabularyRepository> SessionVocabRepo,
            Mock<IAnswerRecordRepository> AnswerRecordRepo,
            Mock<IUserVocabularySetRepository> UserVocabSetRepo,
            Mock<IVocabularySetRepository> VocabSetRepo,
            Mock<ISetVocabularyRepository> SetVocabRepo,
            Mock<IUserOwnedPetRepository> UserOwnedPetRepo,
            Mock<IPetRepository> PetRepo,
            Mock<IUserOwnedPetService> UserOwnedPetService);

        private static (
            LearningSessionService Service,
            Mock<IUnitOfWork> Uow,
            Mock<ILearningSessionRepository> SessionRepo,
            Mock<IUserRepository> UserRepo,
            LearningSessionTestMocks Mocks)
            CreateLearningSessionService(ITimeProvider timeProvider)
        {
            var uowMock = new Mock<IUnitOfWork>();
            var sessionRepo = new Mock<ILearningSessionRepository>();
            var sessionVocabRepo = new Mock<ISessionVocabularyRepository>();
            var answerRecordRepo = new Mock<IAnswerRecordRepository>();
            var userVocabSetRepo = new Mock<IUserVocabularySetRepository>();
            var vocabSetRepo = new Mock<IVocabularySetRepository>();
            var setVocabRepo = new Mock<ISetVocabularyRepository>();
            var userRepo = new Mock<IUserRepository>();
            var userOwnedPetRepo = new Mock<IUserOwnedPetRepository>();
            var petRepo = new Mock<IPetRepository>();
            var tx = new Mock<IDbContextTransaction>();

            uowMock.SetupGet(x => x.LearningSession).Returns(sessionRepo.Object);
            uowMock.SetupGet(x => x.SessionVocabulary).Returns(sessionVocabRepo.Object);
            uowMock.SetupGet(x => x.AnswerRecord).Returns(answerRecordRepo.Object);
            uowMock.SetupGet(x => x.UserVocabularySet).Returns(userVocabSetRepo.Object);
            uowMock.SetupGet(x => x.VocabularySet).Returns(vocabSetRepo.Object);
            uowMock.SetupGet(x => x.SetVocabulary).Returns(setVocabRepo.Object);
            uowMock.SetupGet(x => x.User).Returns(userRepo.Object);
            uowMock.SetupGet(x => x.UserOwnedPet).Returns(userOwnedPetRepo.Object);
            uowMock.SetupGet(x => x.Pet).Returns(petRepo.Object);
            uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
            uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<IsolationLevel>(), It.IsAny<CancellationToken>())).ReturnsAsync(tx.Object);

            var sysConfig = new Mock<ISystemConfigurationService>();
            sysConfig.Setup(x => x.GetValueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((string _, int def, CancellationToken _) => def);
            sysConfig.Setup(x => x.GetValueAsync(It.IsAny<string>(), It.IsAny<double>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((string _, double def, CancellationToken _) => def);

            var activityLog = new Mock<IActivityLogService>();
            activityLog.Setup(x => x.TrackFinishLearningSessionAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var userOwnedPetService = new Mock<IUserOwnedPetService>();
            var petEffectCatalogService = new Mock<IPetEffectCatalogService>();
            petEffectCatalogService
                .Setup(s => s.ComposeAsync(It.IsAny<ComposePetEffectsRequestDto>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ComposePetEffectsRequestDto request, CancellationToken _) =>
                    new PetEffectCompositionDto
                    {
                        ContractVersion = PetEffectCombinationPolicy.ContractVersion,
                        PolicyVersion = request.PolicyVersion ?? "PET-EFFECTS-1.0.0",
                        ConsumerModule = request.ConsumerModule,
                        Effects = request.RequiredEffectCodes
                            .Concat(request.Contributions.Select(x => x.EffectCode))
                            .Distinct(StringComparer.Ordinal)
                            .Select(code => CreateComposedEffect(
                                code,
                                request.Contributions.SingleOrDefault(x => x.EffectCode == code)?.Value))
                            .ToList()
                    });

            var flowResolver = new QuestionFlowResolver(
                new LegacyQuestionFlowPolicy(),
                new LearningQuestionFlowPolicy(),
                new ReviewQuestionFlowPolicy(),
                new AdaptiveLearningFlowPolicy(),
                new AdaptiveSpeakingLearningFlowPolicy(),
                new AdaptiveLearningV5FlowPolicy());

            var service = new LearningSessionService(
                uowMock.Object,
                new Mock<ILogger<LearningSessionService>>().Object,
                userOwnedPetService.Object,
                new Mock<IUserVocabularyProgressService>().Object,
                activityLog.Object,
                new Mock<ISetRewardPetService>().Object,
                new Mock<ISRSService>().Object,
                new Mock<IDailyQuestService>().Object,
                new Mock<IPetBuffService>().Object,
                petEffectCatalogService.Object,
                timeProvider,
                new Mock<IGymLeaderService>().Object,
                sysConfig.Object,
                flowResolver,
                new InitialRecallRecorder(new InitialRecallGradingPolicy()),
                new Mock<IReviewOutcomeProcessor>().Object);

            return (
                service,
                uowMock,
                sessionRepo,
                userRepo,
                new LearningSessionTestMocks(
                    sessionVocabRepo,
                    answerRecordRepo,
                    userVocabSetRepo,
                    vocabSetRepo,
                    setVocabRepo,
                    userOwnedPetRepo,
                    petRepo,
                    userOwnedPetService));
        }

        private static ComposedPetEffectDto CreateComposedEffect(string code, decimal? value) => code switch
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
    }
}
