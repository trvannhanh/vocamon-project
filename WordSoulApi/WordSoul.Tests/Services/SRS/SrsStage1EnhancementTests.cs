using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using WordSoul.Application.Common;
using WordSoul.Application.DTOs.SRS;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Learning.InitialRecall;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Application.Learning.ReviewOutcome;
using WordSoul.Application.Services;
using WordSoul.Application.Services.SRS;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services.SRS
{
    [Trait("Suite", "M04CrossFunctional")]
    public class SrsStage1EnhancementTests
    {
        private static readonly DateTime Now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        private sealed class FixedTime(DateTime now) : ITimeProvider
        {
            public DateTime UtcNow => now;
        }

        [Fact]
        public void CalculateNext_InitialLearningLapse_ShouldResetIntervalToZero()
        {
            var algorithm = new SRSAlgorithm();

            var result = algorithm.CalculateNext(
                grade: 0,
                currentEF: 2.5,
                currentInterval: 1,
                currentRepetition: 1,
                referenceTime: Now);

            result.NewRepetition.Should().Be(0);
            result.NewInterval.Should().Be(0);
            result.MemoryState.Should().Be("Relearning");
        }

        [Theory]
        [InlineData(0, 60, 8, 7)]
        [InlineData(2, 30, 6, 7)]
        [InlineData(2, 15, 5, 5)]
        [InlineData(0, 15, 5, 3)]
        [InlineData(2, 6, 2, 2)]
        [InlineData(0, 6, 2, 1)]
        public void CalculateNext_MatureWordSoftLapse_RetainsBoundedInterval(
            int grade,
            int currentInterval,
            int currentRepetition,
            int expectedInterval)
        {
            var algorithm = new SRSAlgorithm();

            var result = algorithm.CalculateNext(
                grade: grade,
                currentEF: 2.5,
                currentInterval: currentInterval,
                currentRepetition: currentRepetition,
                referenceTime: Now);

            result.NewRepetition.Should().Be(0);
            result.NewInterval.Should().Be(expectedInterval);
            result.MemoryState.Should().Be("Relearning");
        }

        [Fact]
        public void CalculateEstimatedRetrievability_AtExactInterval_ReturnsNinetyPercentAndDecaysOverTime()
        {
            var algorithm = new SRSAlgorithm();

            var fresh = algorithm.CalculateEstimatedRetrievability(10, Now, Now);
            var atInterval = algorithm.CalculateEstimatedRetrievability(10, Now.AddDays(-10), Now);
            var overdue = algorithm.CalculateEstimatedRetrievability(10, Now.AddDays(-25), Now);

            fresh.Should().Be(1.0);
            atInterval.Should().BeApproximately(0.90, 0.0001);
            overdue.Should().BeLessThan(atInterval);
        }

        [Fact]
        public void InitialRecallGradingPolicy_NearMissAtStage0_AssignsGrade2WithoutThrowing()
        {
            var policy = new InitialRecallGradingPolicy();

            var result = policy.Evaluate(
                isCorrect: false,
                responseTimeSeconds: 4.0,
                hintCount: 0,
                outcome: AnswerOutcome.NearMiss);

            result.Grade.Should().Be(2);
            result.Reason.Should().Be(ReviewGradeReason.NearMissInitialRecall);
        }

        [Fact]
        public async Task GetDueVocabulariesAsync_PrioritizesLowestEstimatedRetrievabilityFirst()
        {
            var uowMock = new Mock<IUnitOfWork>();
            var progressRepoMock = new Mock<IUserVocabularyProgressRepository>();
            var historyRepoMock = new Mock<IVocabularyReviewHistoryRepository>();

            uowMock.SetupGet(x => x.UserVocabularyProgress).Returns(progressRepoMock.Object);
            uowMock.SetupGet(x => x.VocabularyReviewHistory).Returns(historyRepoMock.Object);

            var fragileWord = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 1,
                Interval = 1,
                Repetition = 1,
                MemoryState = "Learning",
                FirstLearnedAt = Now.AddDays(-5),
                NextReviewTime = Now.AddDays(-3),
                Vocabulary = new Vocabulary { Id = 1, Word = "fragile" }
            };
            var matureWord = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 2,
                Interval = 30,
                Repetition = 6,
                MemoryState = "Mastered",
                FirstLearnedAt = Now.AddDays(-60),
                NextReviewTime = Now.AddDays(-4),
                Vocabulary = new Vocabulary { Id = 2, Word = "mature" }
            };

            progressRepoMock
                .Setup(r => r.GetDueVocabulariesAsync(1, Now, default))
                .ReturnsAsync([matureWord, fragileWord]);

            historyRepoMock
                .Setup(r => r.GetLatestReviewTimesByUserAsync(1, It.IsAny<IEnumerable<int>>(), default))
                .ReturnsAsync(new Dictionary<int, DateTime>
                {
                    [1] = Now.AddDays(-4),
                    [2] = Now.AddDays(-34)
                });

            var settingsProvider = new Mock<ISrsAlgorithmSettingsProvider>();
            settingsProvider
                .Setup(x => x.GetSettingsAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(SrsAlgorithmSettings.Default);

            var service = new SRSService(
                uowMock.Object,
                new SRSAlgorithm(),
                new Mock<ILogger<SRSService>>().Object,
                new FixedTime(Now),
                settingsProvider.Object);

            var due = await service.GetDueVocabulariesAsync(1, limit: 10);

            due.Should().HaveCount(2);
            due[0].Word.Should().Be("fragile");
            due[1].Word.Should().Be("mature");
            due[0].EstimatedRetrievability.Should().NotBeNull();
            due[0].EstimatedRetrievability!.Value.Should().BeLessThan(due[1].EstimatedRetrievability!.Value);
        }

        [Fact]
        public async Task UpdateAfterReviewAsync_WhenCustomPolicyExceedsRelapseThreshold_RollsBackToSafeDefault()
        {
            var uowMock = new Mock<IUnitOfWork>();
            var progressRepoMock = new Mock<IUserVocabularyProgressRepository>();
            var historyRepoMock = new Mock<IVocabularyReviewHistoryRepository>();

            uowMock.SetupGet(x => x.UserVocabularyProgress).Returns(progressRepoMock.Object);
            uowMock.SetupGet(x => x.VocabularyReviewHistory).Returns(historyRepoMock.Object);

            progressRepoMock
                .Setup(r => r.UpdateSrsParametersAsync(It.IsAny<UserVocabularyProgress>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((UserVocabularyProgress p, CancellationToken _) => p);

            var progress = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 1,
                EasinessFactor = 2.5,
                Interval = 0,
                Repetition = 0,
                MemoryState = "Learning",
                FirstLearnedAt = Now.AddDays(-1),
                NextReviewTime = Now
            };
            progressRepoMock
                .Setup(r => r.GetUserVocabularyProgressAsync(1, 1, default))
                .ReturnsAsync(progress);

            historyRepoMock
                .Setup(r => r.GetRecentPolicyHealthMetricsAsync(5, It.IsAny<DateTime>(), default))
                .ReturnsAsync((25, 10)); // 40% relapse > 35%

            var customSettings = SrsAlgorithmSettings.Default with
            {
                PolicyVersion = 5,
                FirstIntervalDays = 4
            };
            var settingsProvider = new Mock<ISrsAlgorithmSettingsProvider>();
            settingsProvider
                .Setup(x => x.GetSettingsAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(customSettings);

            var service = new SRSService(
                uowMock.Object,
                new SRSAlgorithm(),
                new Mock<ILogger<SRSService>>().Object,
                new FixedTime(Now),
                settingsProvider.Object,
                new SrsPolicyRecoveryPolicy());

            var result = await service.UpdateAfterReviewAsync(1, 1, grade: 5);

            result.PolicyVersion.Should().Be(SrsAlgorithmSettings.Default.PolicyVersion);
            result.NewInterval.Should().Be(SrsAlgorithmSettings.Default.FirstIntervalDays);
        }

        [Fact]
        public async Task CreateReviewingSessionAsync_AppliesHandoffPolicyAndPreservesRetrievabilityOrder()
        {
            var uowMock = new Mock<IUnitOfWork>();
            var sessionRepoMock = new Mock<ILearningSessionRepository>();
            var vocabRepoMock = new Mock<IVocabularyRepository>();
            var sysConfigMock = new Mock<ISystemConfigurationService>();
            var srsServiceMock = new Mock<ISRSService>();

            uowMock.SetupGet(x => x.LearningSession).Returns(sessionRepoMock.Object);
            uowMock.SetupGet(x => x.Vocabulary).Returns(vocabRepoMock.Object);
            uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            sysConfigMock
                .Setup(x => x.GetValueAsync("WordsPerSession", 5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(2);

            sessionRepoMock
                .Setup(x => x.GetExistingReviewSessionUnCompletedForUserAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync((LearningSession?)null);

            sessionRepoMock
                .Setup(x => x.CreateLearningSessionAsync(It.IsAny<LearningSession>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LearningSession s, CancellationToken _) =>
                {
                    s.Id = 77;
                    return s;
                });

            srsServiceMock
                .Setup(x => x.GetDueVocabulariesAsync(1, 4, It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    new VocabularyDueDto { VocabularyId = 20, Word = "later-but-higher-R", NextReviewDate = Now.AddDays(-5), EstimatedRetrievability = 0.85 },
                    new VocabularyDueDto { VocabularyId = 10, Word = "fragile-lowest-R", NextReviewDate = Now.AddDays(-2), EstimatedRetrievability = 0.62 },
                    new VocabularyDueDto { VocabularyId = 10, Word = "duplicate-vocab", NextReviewDate = Now.AddDays(-1), EstimatedRetrievability = 0.70 }
                ]);

            vocabRepoMock
                .Setup(x => x.GetVocabulariesByIdsAsync(
                    It.Is<List<int>>(ids => ids.SequenceEqual(new[] { 10, 20 })),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    new Vocabulary { Id = 20, Word = "later-but-higher-R", Meaning = "b" },
                    new Vocabulary { Id = 10, Word = "fragile-lowest-R", Meaning = "a" }
                ]);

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
                new Mock<IUserOwnedPetService>().Object,
                new Mock<IUserVocabularyProgressService>().Object,
                new Mock<IActivityLogService>().Object,
                new Mock<ISetRewardPetService>().Object,
                srsServiceMock.Object,
                new Mock<IDailyQuestService>().Object,
                new Mock<IPetBuffService>().Object,
                new Mock<IPetEffectCatalogService>().Object,
                new FixedTime(Now),
                new Mock<IGymLeaderService>().Object,
                sysConfigMock.Object,
                flowResolver,
                new InitialRecallRecorder(new InitialRecallGradingPolicy()),
                new Mock<IReviewOutcomeProcessor>().Object,
                reviewQueueHandoffPolicy: new ReviewQueueHandoffPolicy());

            var dto = await service.CreateReviewingSessionAsync(1);

            dto.VocabularyIds.Should().Equal(10, 20);
        }
    }
}
