using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services
{
    [Trait("Suite", "M04CrossFunctional")]
    public class UserVocabularyProgressServiceTests
    {
        private static (
            UserVocabularyProgressService service,
            Mock<IUserRepository> userRepoMock,
            Mock<IVocabularyReviewHistoryRepository> historyRepoMock)
            CreateService()
        {
            var uowMock = new Mock<IUnitOfWork>();
            var userRepoMock = new Mock<IUserRepository>();
            var historyRepoMock = new Mock<IVocabularyReviewHistoryRepository>();
            var sessionRepoMock = new Mock<ILearningSessionRepository>();
            var setRepoMock = new Mock<IVocabularySetRepository>();

            uowMock.SetupGet(x => x.User).Returns(userRepoMock.Object);
            uowMock.SetupGet(x => x.VocabularyReviewHistory).Returns(historyRepoMock.Object);
            uowMock.SetupGet(x => x.LearningSession).Returns(sessionRepoMock.Object);
            uowMock.SetupGet(x => x.VocabularySet).Returns(setRepoMock.Object);

            sessionRepoMock
                .Setup(x => x.GetUserFavoriteThemesAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);

            var logger = new Mock<ILogger<UserVocabularyProgressService>>();
            var service = new UserVocabularyProgressService(uowMock.Object, logger.Object);
            return (service, userRepoMock, historyRepoMock);
        }

        [Fact]
        public async Task GetUserProgressAsync_ExcludesUnfinishedNewWordsFromReviewCountsAndNextReviewTime()
        {
            var now = DateTime.UtcNow;
            var (service, userRepoMock, historyRepoMock) = CreateService();

            var abandonedNewWord = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 10,
                MemoryState = "New",
                FirstLearnedAt = null,
                Interval = 1,
                NextReviewTime = now.AddDays(-2),
                LastUpdated = now.AddDays(-3)
            };
            var futureNewWord = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 11,
                MemoryState = "New",
                FirstLearnedAt = null,
                Interval = 1,
                NextReviewTime = now.AddHours(6),
                LastUpdated = now.AddHours(-18)
            };
            var learnedDueWord = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 20,
                MemoryState = "Learning",
                FirstLearnedAt = now.AddDays(-2),
                Interval = 1,
                NextReviewTime = now.AddDays(-1),
                LastUpdated = now.AddDays(-2)
            };
            var learnedUpcomingTime = now.AddDays(3);
            var learnedUpcomingWord = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 30,
                MemoryState = "Review",
                FirstLearnedAt = now.AddDays(-10),
                Interval = 6,
                Repetition = 2,
                NextReviewTime = learnedUpcomingTime,
                LastUpdated = now.AddDays(-3)
            };

            userRepoMock
                .Setup(r => r.GetUserWithRelationsAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new User
                {
                    Id = 1,
                    Username = "learner",
                    Email = "learner@test.com",
                    PasswordHash = "hash",
                    UserVocabularyProgresses = [abandonedNewWord, futureNewWord, learnedDueWord, learnedUpcomingWord]
                });

            historyRepoMock
                .Setup(r => r.GetReviewHistoryByUserAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    new VocabularyReviewHistory
                    {
                        UserId = 1,
                        VocabularyId = 30,
                        ReviewTime = now.AddDays(-3),
                        IsCorrect = true,
                        Grade = 4,
                        ResponseTimeSeconds = 3.5
                    }
                ]);

            var result = await service.GetUserProgressAsync(1);

            result.ReviewWordCount.Should().Be(1);
            result.NextReviewTime.Should().Be(learnedUpcomingTime);
            result.MemoryStateStats.Should().Contain(s => s.State == "New" && s.Count == 2);
            result.AverageEstimatedRetrievability.Should().BeGreaterThan(0).And.BeLessThan(100);
        }

        [Fact]
        public async Task GetUserProgressAsync_WhenOnlyNewWordsExist_NextReviewTimeShouldBeNull()
        {
            var now = DateTime.UtcNow;
            var (service, userRepoMock, historyRepoMock) = CreateService();

            userRepoMock
                .Setup(r => r.GetUserWithRelationsAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new User
                {
                    Id = 1,
                    Username = "learner",
                    Email = "learner@test.com",
                    PasswordHash = "hash",
                    UserVocabularyProgresses = [
                        new UserVocabularyProgress
                        {
                            UserId = 1,
                            VocabularyId = 10,
                            MemoryState = "New",
                            FirstLearnedAt = null,
                            NextReviewTime = now.AddDays(1)
                        }
                    ]
                });

            historyRepoMock
                .Setup(r => r.GetReviewHistoryByUserAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);

            var result = await service.GetUserProgressAsync(1);

            result.ReviewWordCount.Should().Be(0);
            result.NextReviewTime.Should().BeNull();
            result.AverageEstimatedRetrievability.Should().Be(0);
        }
    }
}
