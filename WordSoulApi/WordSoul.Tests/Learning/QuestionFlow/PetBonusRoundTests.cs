using FluentAssertions;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Moq;
using WordSoul.Application.Common;
using WordSoul.Application.DTOs.AnswerRecord;
using WordSoul.Application.DTOs.LearningSession;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.DTOs.SRS;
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

namespace WordSoul.Tests.Learning.QuestionFlow;

[Trait("Category", "QuestionFlow")]
[Trait("Suite", "PetBonusRound")]
public class PetBonusRoundTests
{
    private class FixedTime : ITimeProvider
    {
        public DateTime UtcNow => new(2026, 11, 23, 12, 0, 0, DateTimeKind.Utc);
    }

    [Fact]
    public void QuestionPhase_BonusChallenge_HasExpectedValue()
    {
        ((int)QuestionPhase.BonusChallenge).Should().Be(8);
    }

    [Fact]
    public async Task SubmitAnswer_BonusChallenge_Correct_BoostsCatchRateAndKeepsStage()
    {
        // ARRANGE
        var (service, answerRecordRepo, session, sessionVocab, vocab) = CreateTestSetup();
        session.CatchRate = 0.50;
        sessionVocab.CurrentStageIndex = 2; // GuidedRecall

        var request = new SubmitAnswerRequestDto
        {
            SubmissionId = Guid.NewGuid(),
            VocabularyId = vocab.Id,
            QuestionType = QuestionType.FillInBlank,
            Answer = "apple",
            ResponseTimeSeconds = 3.0,
            HintCount = 0,
            IsBonusChallenge = true
        };

        // ACT
        var response = await service.SubmitAnswerAsync(userId: 1, sessionId: session.Id, request);

        // ASSERT
        response.IsCorrect.Should().BeTrue();
        response.IsBonusChallenge.Should().BeTrue();
        response.BonusCatchRateAwarded.Should().Be(0.05);
        response.CatchRate.Should().Be(0.55); // 0.50 + 0.05
        response.NewStageIndex.Should().Be(2); // Stage is preserved!
        response.IsVocabularyCompleted.Should().BeFalse();

        answerRecordRepo.Verify(r => r.CreateAnswerRecordAsync(
            It.Is<AnswerRecord>(a => a.QuestionPhase == QuestionPhase.BonusChallenge),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SubmitAnswer_BonusChallenge_Wrong_PreservesCatchRateAndStage()
    {
        // ARRANGE
        var (service, answerRecordRepo, session, sessionVocab, vocab) = CreateTestSetup();
        session.CatchRate = 0.50;
        sessionVocab.CurrentStageIndex = 2; // GuidedRecall

        var request = new SubmitAnswerRequestDto
        {
            SubmissionId = Guid.NewGuid(),
            VocabularyId = vocab.Id,
            QuestionType = QuestionType.FillInBlank,
            Answer = "totally_wrong_answer",
            ResponseTimeSeconds = 3.0,
            HintCount = 0,
            IsBonusChallenge = true
        };

        // ACT
        var response = await service.SubmitAnswerAsync(userId: 1, sessionId: session.Id, request);

        // ASSERT
        response.IsCorrect.Should().BeFalse();
        response.IsBonusChallenge.Should().BeTrue();
        response.BonusCatchRateAwarded.Should().BeNull();
        response.CatchRate.Should().Be(0.50); // CatchRate is NOT penalized!
        response.NewStageIndex.Should().Be(2); // Stage is NOT demoted!
        response.IsVocabularyCompleted.Should().BeFalse();
        response.FeedbackHint.Should().Contain("tiến độ học tập vẫn được giữ nguyên");

        answerRecordRepo.Verify(r => r.CreateAnswerRecordAsync(
            It.Is<AnswerRecord>(a => a.QuestionPhase == QuestionPhase.BonusChallenge),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static (LearningSessionService service, Mock<IAnswerRecordRepository> answerRecordRepo, LearningSession session, SessionVocabulary sessionVocab, Vocabulary vocab)
        CreateTestSetup()
    {
        var vocab = new Vocabulary { Id = 10, Word = "apple", Meaning = "Quả táo" };
        var snapshot = VocabularyContentSnapshot.From(vocab);

        var session = new LearningSession
        {
            Id = 1,
            UserId = 1,
            Type = SessionType.Learning,
            FlowVersion = QuestionFlowVersions.Adaptive,
            IsCompleted = false
        };

        var sessionVocab = new SessionVocabulary
        {
            LearningSessionId = 1,
            VocabularyId = 10,
            CurrentStageIndex = 0,
            IsCompleted = false,
            ContentSnapshotJson = snapshot.Serialize(),
            ContentRevisionDigest = snapshot.Digest(),
            Vocabulary = vocab
        };

        session.SessionVocabularies = [sessionVocab];

        var uowMock = new Mock<IUnitOfWork>();
        var sessionRepo = new Mock<ILearningSessionRepository>();
        var sessionVocabRepo = new Mock<ISessionVocabularyRepository>();
        var answerRecordRepo = new Mock<IAnswerRecordRepository>();
        var progressRepo = new Mock<IUserVocabularyProgressRepository>();
        var txMock = new Mock<IDbContextTransaction>();

        sessionRepo.Setup(r => r.GetExistingLearningSessionForUserAsync(1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);
        sessionVocabRepo.Setup(r => r.GetSessionVocabularyAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessionVocab);
        sessionVocabRepo.Setup(r => r.GetSessionVocabulariesBySessionIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync([sessionVocab]);

        answerRecordRepo.Setup(r => r.GetBySubmissionIdAsync(It.IsAny<int>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnswerRecord?)null);
        answerRecordRepo.Setup(r => r.GetAttemptCountAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<QuestionType>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        answerRecordRepo.Setup(r => r.CreateAnswerRecordAsync(It.IsAny<AnswerRecord>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnswerRecord a, CancellationToken _) => a);
        answerRecordRepo.Setup(r => r.GetAnswerRecordsForSessionAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AnswerRecord>());

        uowMock.SetupGet(u => u.LearningSession).Returns(sessionRepo.Object);
        uowMock.SetupGet(u => u.SessionVocabulary).Returns(sessionVocabRepo.Object);
        uowMock.SetupGet(u => u.AnswerRecord).Returns(answerRecordRepo.Object);
        uowMock.SetupGet(u => u.UserVocabularyProgress).Returns(progressRepo.Object);
        uowMock.Setup(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(txMock.Object);
        uowMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var resolver = new QuestionFlowResolver(
            new LegacyQuestionFlowPolicy(),
            new LearningQuestionFlowPolicy(),
            new ReviewQuestionFlowPolicy(),
            new AdaptiveLearningFlowPolicy());

        var sysConfig = new Mock<ISystemConfigurationService>();
        sysConfig.Setup(s => s.GetValueAsync(It.IsAny<string>(), It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, double defaultValue, CancellationToken ct) => defaultValue);

        var service = new LearningSessionService(
            uowMock.Object,
            new Mock<ILogger<LearningSessionService>>().Object,
            Mock.Of<IUserOwnedPetService>(),
            Mock.Of<IUserVocabularyProgressService>(),
            Mock.Of<IActivityLogService>(),
            Mock.Of<ISetRewardPetService>(),
            Mock.Of<ISRSService>(),
            Mock.Of<IDailyQuestService>(),
            Mock.Of<IPetBuffService>(),
            Mock.Of<IPetEffectCatalogService>(),
            new FixedTime(),
            Mock.Of<IGymLeaderService>(),
            sysConfig.Object,
            resolver,
            new InitialRecallRecorder(new InitialRecallGradingPolicy()),
            Mock.Of<IReviewOutcomeProcessor>());

        return (service, answerRecordRepo, session, sessionVocab, vocab);
    }
}
