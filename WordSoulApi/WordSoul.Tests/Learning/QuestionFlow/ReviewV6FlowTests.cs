using System.Data;
using System.Buffers.Binary;
using System.Globalization;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using WordSoul.Application.Common;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.AnswerRecord;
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
using WordSoul.Application.Services.SRS;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Learning.QuestionFlow;

[Trait("Suite", "M03CrossFunctional")]
public class ReviewV6FlowTests
{
    private static readonly DateTime Now = new(2026, 6, 15, 10, 0, 0, DateTimeKind.Utc);

    private sealed class FixedTime(DateTime now) : ITimeProvider
    {
        public DateTime UtcNow => now;
    }

    [Fact]
    public void ReviewModalitySelector_SelectsByMaturityTierAndFallbacksCleanly()
    {
        var selector = new ReviewModalitySelector();

        var richVocab = new Vocabulary
        {
            Id = 1,
            Word = "serene",
            Meaning = "thanh binh",
            Description = "The lake looked serene at dawn.",
            PronunciationUrl = "https://cdn.example/serene.mp3"
        };
        var noContextVocab = new Vocabulary
        {
            Id = 2,
            Word = "brisk",
            Meaning = "nhanh nhen",
            Description = "Unrelated text"
        };

        var mature = new UserVocabularyProgress { Repetition = 4, Interval = 25 };
        var intermediate = new UserVocabularyProgress { Repetition = 2, Interval = 8 };
        var early = new UserVocabularyProgress { Repetition = 1, Interval = 1 };

        // Mature: SpeakWord -> ListenAndType -> FillInContext / WordFromMeaning
        selector.SelectInitialRecallModality(mature, richVocab, speakingAvailable: true, listeningAvailable: true)
            .Should().Be((QuestionType.Speaking, QuestionVariant.SpeakWord));
        selector.SelectInitialRecallModality(mature, richVocab, speakingAvailable: false, listeningAvailable: true)
            .Should().Be((QuestionType.Listening, QuestionVariant.ListenAndType));
        selector.SelectInitialRecallModality(mature, richVocab, speakingAvailable: false, listeningAvailable: false)
            .Should().Be((QuestionType.FillInBlank, QuestionVariant.FillInContext));
        selector.SelectInitialRecallModality(mature, noContextVocab, speakingAvailable: false, listeningAvailable: true)
            .Should().Be((QuestionType.FillInBlank, QuestionVariant.WordFromMeaning));

        // Intermediate: ListenAndType -> FillInContext / WordFromMeaning
        selector.SelectInitialRecallModality(intermediate, richVocab, speakingAvailable: true, listeningAvailable: true)
            .Should().Be((QuestionType.Listening, QuestionVariant.ListenAndType));
        selector.SelectInitialRecallModality(intermediate, richVocab, speakingAvailable: true, listeningAvailable: false)
            .Should().Be((QuestionType.FillInBlank, QuestionVariant.FillInContext));

        // Early: FillInContext / WordFromMeaning
        selector.SelectInitialRecallModality(early, richVocab, speakingAvailable: true, listeningAvailable: true)
            .Should().Be((QuestionType.FillInBlank, QuestionVariant.FillInContext));
        selector.SelectInitialRecallModality(null, noContextVocab, speakingAvailable: true, listeningAvailable: true)
            .Should().Be((QuestionType.FillInBlank, QuestionVariant.WordFromMeaning));
    }

    [Theory]
    [InlineData(QuestionType.FillInBlank, QuestionVariant.FillInContext, QuestionType.Listening, QuestionVariant.ListenAndType)]
    [InlineData(QuestionType.FillInBlank, QuestionVariant.WordFromMeaning, QuestionType.Listening, QuestionVariant.ListenAndType)]
    [InlineData(QuestionType.Listening, QuestionVariant.ListenAndType, QuestionType.FillInBlank, QuestionVariant.FillInContext)]
    [InlineData(QuestionType.Speaking, QuestionVariant.SpeakWord, QuestionType.Listening, QuestionVariant.ListenAndType)]
    public void ReviewV6FlowPolicy_PinsStage0AndPreventsDuplicateListeningStage2(
        QuestionType pinnedType,
        QuestionVariant pinnedVariant,
        QuestionType expectedCorrectiveType,
        QuestionVariant expectedCorrectiveVariant)
    {
        var policy = new ReviewV6FlowPolicy();
        policy.Version.Should().Be(QuestionFlowVersions.ReviewV6);
        policy.TotalStages.Should().Be(3);

        var sv = new SessionVocabulary
        {
            VocabularyId = 10,
            InitialQuestionType = pinnedType,
            InitialVariant = pinnedVariant
        };

        var stage0 = policy.GetStep(0, sv);
        var stage1 = policy.GetStep(1, sv);
        var stage2 = policy.GetStep(2, sv);

        stage0.Should().Be(new FlowStep(
            pinnedType,
            QuestionPhase.InitialRecall,
            RevealsAnswer: false,
            CountsAsRecall: true,
            IsRemediation: false,
            Variant: pinnedVariant));

        stage1.QuestionType.Should().Be(QuestionType.Flashcard);
        stage1.Phase.Should().Be(QuestionPhase.Feedback);
        stage1.RevealsAnswer.Should().BeTrue();
        stage1.CountsAsRecall.Should().BeFalse();
        stage1.IsRemediation.Should().BeTrue();

        stage2.Should().Be(new FlowStep(
            expectedCorrectiveType,
            QuestionPhase.CorrectiveRecall,
            RevealsAnswer: false,
            CountsAsRecall: true,
            IsRemediation: true,
            Variant: expectedCorrectiveVariant));

        policy.Evaluate(0, isCorrect: true).Should().Be(new FlowTransition(null, IsCompleted: true));
        policy.Evaluate(0, isCorrect: false).Should().Be(new FlowTransition(1, IsCompleted: false));
        policy.Evaluate(1, isCorrect: true).Should().Be(new FlowTransition(2, IsCompleted: false));
        policy.Evaluate(2, isCorrect: true).Should().Be(new FlowTransition(null, IsCompleted: true));
        policy.Evaluate(2, isCorrect: false).Should().Be(new FlowTransition(1, IsCompleted: false));
    }

    [Fact]
    public void QuestionFlowResolver_ResolvesReviewV6Cleanly()
    {
        var resolver = new QuestionFlowResolver(
            new LegacyQuestionFlowPolicy(),
            new LearningQuestionFlowPolicy(),
            new ReviewQuestionFlowPolicy(),
            new AdaptiveLearningFlowPolicy(),
            new AdaptiveSpeakingLearningFlowPolicy(),
            new AdaptiveLearningV5FlowPolicy(),
            new ReviewV6FlowPolicy());

        resolver.Resolve(SessionType.Review, QuestionFlowVersions.ReviewV6)
            .Should().BeOfType<ReviewV6FlowPolicy>();
        resolver.Resolve(SessionType.Learning, QuestionFlowVersions.ReviewV6)
            .Should().BeOfType<AdaptiveLearningV5FlowPolicy>();
    }

    [Theory]
    [InlineData(true, AnswerOutcome.Correct, 90.0, 0, 5, ReviewGradeReason.MasteredSpeakingRecall)]
    [InlineData(true, AnswerOutcome.Correct, 78.0, 0, 4, ReviewGradeReason.GoodSpeakingRecall)]
    [InlineData(true, AnswerOutcome.Correct, 71.0, 0, 3, ReviewGradeReason.BorderlineSpeakingRecall)]
    [InlineData(true, AnswerOutcome.Correct, 90.0, 1, 3, ReviewGradeReason.BorderlineSpeakingRecall)]
    [InlineData(false, AnswerOutcome.NearMiss, 62.0, 0, 2, ReviewGradeReason.NearMissInitialRecall)]
    [InlineData(false, AnswerOutcome.Forgotten, 35.0, 0, 0, ReviewGradeReason.FailedInitialRecall)]
    public void InitialRecallGradingPolicy_AndRecorder_SupportReviewV6SpeakingScores(
        bool isCorrect,
        AnswerOutcome outcome,
        double pronunciationScore,
        int hintCount,
        int expectedGrade,
        ReviewGradeReason expectedReason)
    {
        var policy = new InitialRecallGradingPolicy();
        InitialRecallGradingPolicy.Version.Should().Be(3);

        var session = new LearningSession { Type = SessionType.Review, FlowVersion = QuestionFlowVersions.ReviewV6 };
        var sv = new SessionVocabulary { VocabularyId = 42, InitialQuestionType = QuestionType.Speaking, InitialVariant = QuestionVariant.SpeakWord };
        var payload = string.Create(
            CultureInfo.InvariantCulture,
            $"speaking:p={pronunciationScore:0.#};a={pronunciationScore:0.#};f={pronunciationScore:0.#};c=100");
        var record = new AnswerRecord
        {
            SubmissionId = Guid.NewGuid(),
            QuestionType = QuestionType.Speaking,
            QuestionPhase = QuestionPhase.InitialRecall,
            FlowVersion = QuestionFlowVersions.ReviewV6,
            StageIndexBefore = 0,
            Answer = payload,
            IsCorrect = isCorrect,
            Outcome = outcome,
            HintCount = hintCount,
            ResponseTimeSeconds = 2.0,
            CreatedAt = Now
        };
        var step = new ReviewV6FlowPolicy().GetStep(0, sv);

        var snapshot = new InitialRecallRecorder(policy).Capture(session, sv, record, step);

        snapshot.Should().NotBeNull();
        snapshot!.Grade.Should().Be(expectedGrade);
        snapshot.GradeReason.Should().Be(expectedReason);
        sv.InitialRecallGrade.Should().Be(expectedGrade);
        sv.InitialRecallGradeReason.Should().Be(expectedReason);
    }

    [Fact]
    public async Task LearningSessionService_ReviewV6Stage0Speaking_HidesSampleAudioAndDisablesInPlaceNearMissRetry()
    {
        var providerMock = new Mock<IPronunciationAssessmentProvider>();
        providerMock
            .Setup(p => p.AssessAsync(
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PronunciationAssessmentOutput
            {
                PronunciationScore = 60,
                AccuracyScore = 60,
                FluencyScore = 60,
                CompletenessScore = 80,
                Confidence = 0.9
            });

        var uowMock = new Mock<IUnitOfWork>();
        var sessionRepo = new Mock<ILearningSessionRepository>();
        var sessionVocabRepo = new Mock<ISessionVocabularyRepository>();
        var answerRecordRepo = new Mock<IAnswerRecordRepository>();
        var progressRepo = new Mock<IUserVocabularyProgressRepository>();
        var srsService = new Mock<ISRSService>();
        var reviewOutcomeProcessor = new Mock<IReviewOutcomeProcessor>();
        var tx = new Mock<IDbContextTransaction>();

        uowMock.SetupGet(x => x.LearningSession).Returns(sessionRepo.Object);
        uowMock.SetupGet(x => x.SessionVocabulary).Returns(sessionVocabRepo.Object);
        uowMock.SetupGet(x => x.AnswerRecord).Returns(answerRecordRepo.Object);
        uowMock.SetupGet(x => x.UserVocabularyProgress).Returns(progressRepo.Object);
        uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(tx.Object);
        uowMock.Setup(x => x.BeginTransactionAsync(IsolationLevel.Serializable, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tx.Object);

        var vocabSpeak = new Vocabulary
        {
            Id = 10,
            Word = "serene",
            Meaning = "thanh binh",
            Description = "The lake is serene.",
            Pronunciation = "/səˈriːn/",
            PronunciationUrl = "https://cdn.example/serene.mp3"
        };
        var svSpeak = new SessionVocabulary
        {
            LearningSessionId = 55,
            VocabularyId = vocabSpeak.Id,
            Order = 1,
            CurrentStageIndex = 0,
            InitialQuestionType = QuestionType.Speaking,
            InitialVariant = QuestionVariant.SpeakWord,
            Vocabulary = vocabSpeak
        };
        var reviewSession = new LearningSession
        {
            Id = 55,
            UserId = 1,
            Type = SessionType.Review,
            FlowVersion = QuestionFlowVersions.ReviewV6,
            SessionVocabularies = [svSpeak]
        };

        var records = new List<AnswerRecord>();
        sessionRepo.Setup(r => r.GetLearningSessionByIdAsync(55, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reviewSession);
        sessionRepo.Setup(r => r.GetExistingLearningSessionForUserAsync(1, 55, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reviewSession);
        sessionVocabRepo.Setup(r => r.GetSessionVocabulariesBySessionIdAsync(55, It.IsAny<CancellationToken>()))
            .ReturnsAsync([svSpeak]);
        sessionVocabRepo.Setup(r => r.GetSessionVocabularyAsync(55, vocabSpeak.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(svSpeak);
        answerRecordRepo.Setup(r => r.GetAnswerRecordsForSessionAsync(55, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => records.ToList());
        answerRecordRepo.Setup(r => r.GetAllAnswerRecordAttemptsForVocabInSession(55, vocabSpeak.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => records.ToList());
        answerRecordRepo.Setup(r => r.GetBySubmissionIdAsync(55, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int _, Guid sid, CancellationToken _) => records.FirstOrDefault(r => r.SubmissionId == sid));
        answerRecordRepo.Setup(r => r.CreateAnswerRecordAsync(It.IsAny<AnswerRecord>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnswerRecord ar, CancellationToken _) =>
            {
                ar.Id = records.Count + 1;
                records.Add(ar);
                return ar;
            });

        var progress = new UserVocabularyProgress
        {
            UserId = 1,
            VocabularyId = vocabSpeak.Id,
            EasinessFactor = 2.6,
            Interval = 30,
            Repetition = 5,
            MemoryState = "Mastered"
        };
        progressRepo.Setup(r => r.GetUserVocabularyProgressAsync(1, vocabSpeak.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(progress);

        reviewOutcomeProcessor
            .Setup(p => p.ProcessAsync(
                1,
                svSpeak,
                progress,
                It.IsAny<InitialRecallSnapshot>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReviewOutcomeResult(
                new VocabularyReviewHistory { UserId = 1, VocabularyId = vocabSpeak.Id, Grade = 2 },
                new SRSUpdateResult { NewInterval = 2, NewEaseFactor = 2.36 }));

        var sysConfig = new Mock<ISystemConfigurationService>();
        sysConfig.Setup(s => s.GetValueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, int d, CancellationToken _) => d);
        sysConfig.Setup(s => s.GetValueAsync(It.IsAny<string>(), It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, double d, CancellationToken _) => d);

        var flowResolver = new QuestionFlowResolver(
            new LegacyQuestionFlowPolicy(),
            new LearningQuestionFlowPolicy(),
            new ReviewQuestionFlowPolicy(),
            new AdaptiveLearningFlowPolicy(),
            new AdaptiveSpeakingLearningFlowPolicy(),
            new AdaptiveLearningV5FlowPolicy(),
            new ReviewV6FlowPolicy());

        var service = new LearningSessionService(
            uowMock.Object,
            new Mock<ILogger<LearningSessionService>>().Object,
            new Mock<IUserOwnedPetService>().Object,
            new Mock<IUserVocabularyProgressService>().Object,
            new Mock<IActivityLogService>().Object,
            new Mock<ISetRewardPetService>().Object,
            srsService.Object,
            new Mock<IDailyQuestService>().Object,
            new Mock<IPetBuffService>().Object,
            new Mock<IPetEffectCatalogService>().Object,
            new FixedTime(Now),
            new Mock<IGymLeaderService>().Object,
            sysConfig.Object,
            flowResolver,
            new InitialRecallRecorder(new InitialRecallGradingPolicy()),
            reviewOutcomeProcessor.Object,
            pronunciationProvider: providerMock.Object,
            pronunciationOptions: Options.Create(new PronunciationOptions { Enabled = true }));

        // 1. GetSessionQuestions hides sample audio on Stage 0 Review Speaking
        var questions = (await service.GetSessionQuestionsAsync(1, 55)).ToList();
        questions.Should().ContainSingle();
        questions[0].QuestionType.Should().Be(QuestionType.Speaking);
        questions[0].Phase.Should().Be(QuestionPhase.InitialRecall);
        questions[0].CountsAsRecall.Should().BeTrue();
        questions[0].PronunciationUrl.Should().BeNull();

        // 2. Submitting NeedsPractice (60) at Stage 0 Review assigns NearMiss WITHOUT in-place retry
        var subId = Guid.NewGuid();
        var submitResult = await service.SubmitSpeakingAnswerAsync(1, 55, new SubmitSpeakingAnswerRequestDto
        {
            SubmissionId = subId,
            VocabularyId = vocabSpeak.Id,
            ResponseTimeSeconds = 2.0,
            AudioBytes = CreateValidWav(),
            AudioContentType = "audio/wav"
        });

        submitResult.AnswerOutcome.Should().Be(AnswerOutcome.NearMiss);
        submitResult.AllowImmediateRetry.Should().BeFalse();
        submitResult.NewStageIndex.Should().Be(1);
        svSpeak.InitialRecallGrade.Should().Be(2);
        svSpeak.InitialRecallGradeReason.Should().Be(ReviewGradeReason.NearMissInitialRecall);

        // 3. Idempotent replay preserves AllowImmediateRetry == false
        var replay = await service.SubmitSpeakingAnswerAsync(1, 55, new SubmitSpeakingAnswerRequestDto
        {
            SubmissionId = subId,
            VocabularyId = vocabSpeak.Id,
            ResponseTimeSeconds = 2.0,
            AudioBytes = CreateValidWav(),
            AudioContentType = "audio/wav"
        });

        replay.AttemptNumber.Should().Be(submitResult.AttemptNumber);
        replay.AnswerOutcome.Should().Be(AnswerOutcome.NearMiss);
        replay.AllowImmediateRetry.Should().BeFalse();
        replay.NewStageIndex.Should().Be(1);
        providerMock.Verify(p => p.AssessAsync(
            It.IsAny<ReadOnlyMemory<byte>>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LearningSessionService_ReviewV6Stage0WordFromMeaning_DoesNotLeakContextSentenceCloze()
    {
        var uowMock = new Mock<IUnitOfWork>();
        var sessionRepo = new Mock<ILearningSessionRepository>();
        var sessionVocabRepo = new Mock<ISessionVocabularyRepository>();
        var answerRecordRepo = new Mock<IAnswerRecordRepository>();

        uowMock.SetupGet(x => x.LearningSession).Returns(sessionRepo.Object);
        uowMock.SetupGet(x => x.SessionVocabulary).Returns(sessionVocabRepo.Object);
        uowMock.SetupGet(x => x.AnswerRecord).Returns(answerRecordRepo.Object);

        var vocab = new Vocabulary
        {
            Id = 20,
            Word = "brisk",
            Meaning = "nhanh nhen",
            Description = "Move at a brisk pace."
        };
        var sv = new SessionVocabulary
        {
            LearningSessionId = 56,
            VocabularyId = vocab.Id,
            Order = 1,
            CurrentStageIndex = 0,
            InitialQuestionType = QuestionType.FillInBlank,
            InitialVariant = QuestionVariant.WordFromMeaning,
            Vocabulary = vocab
        };
        var reviewSession = new LearningSession
        {
            Id = 56,
            UserId = 1,
            Type = SessionType.Review,
            FlowVersion = QuestionFlowVersions.ReviewV6,
            SessionVocabularies = [sv]
        };

        sessionRepo.Setup(r => r.GetLearningSessionByIdAsync(56, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reviewSession);
        sessionVocabRepo.Setup(r => r.GetSessionVocabulariesBySessionIdAsync(56, It.IsAny<CancellationToken>()))
            .ReturnsAsync([sv]);
        answerRecordRepo.Setup(r => r.GetAnswerRecordsForSessionAsync(56, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var sysConfig = new Mock<ISystemConfigurationService>();
        var flowResolver = new QuestionFlowResolver(
            new LegacyQuestionFlowPolicy(),
            new LearningQuestionFlowPolicy(),
            new ReviewQuestionFlowPolicy(),
            new AdaptiveLearningFlowPolicy(),
            new AdaptiveSpeakingLearningFlowPolicy(),
            new AdaptiveLearningV5FlowPolicy(),
            new ReviewV6FlowPolicy());

        var service = new LearningSessionService(
            uowMock.Object,
            new Mock<ILogger<LearningSessionService>>().Object,
            new Mock<IUserOwnedPetService>().Object,
            new Mock<IUserVocabularyProgressService>().Object,
            new Mock<IActivityLogService>().Object,
            new Mock<ISetRewardPetService>().Object,
            new Mock<ISRSService>().Object,
            new Mock<IDailyQuestService>().Object,
            new Mock<IPetBuffService>().Object,
            new Mock<IPetEffectCatalogService>().Object,
            new FixedTime(Now),
            new Mock<IGymLeaderService>().Object,
            sysConfig.Object,
            flowResolver,
            new InitialRecallRecorder(new InitialRecallGradingPolicy()),
            new Mock<IReviewOutcomeProcessor>().Object);

        var questions = (await service.GetSessionQuestionsAsync(1, 56)).ToList();

        questions.Should().ContainSingle();
        questions[0].QuestionType.Should().Be(QuestionType.FillInBlank);
        questions[0].Variant.Should().Be(QuestionVariant.WordFromMeaning);
        questions[0].QuestionPrompt.Should().BeNull();
    }

    private static byte[] CreateValidWav()
    {
        var buffer = new byte[44 + 320];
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
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(40, 4), 320);
        return buffer;
    }
}
