using FluentAssertions;
using WordSoul.Application.Learning.InitialRecall;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Learning.InitialRecall;

[Trait("Suite", "MandatoryQuestionFlow")]
[Trait("Suite", "M04CrossFunctional")]
public class InitialRecallRecorderTests
{
    private readonly InitialRecallRecorder _recorder =
        new(new InitialRecallGradingPolicy());

    [Theory]
    [InlineData(true, 2, 0, AnswerOutcome.Correct, 5, ReviewGradeReason.FastUnaidedRecall)]
    [InlineData(true, 8, 0, AnswerOutcome.Correct, 4, ReviewGradeReason.HesitantUnaidedRecall)]
    [InlineData(true, 12, 0, AnswerOutcome.Correct, 3, ReviewGradeReason.DifficultOrAssistedRecall)]
    [InlineData(true, 2, 1, AnswerOutcome.Correct, 3, ReviewGradeReason.DifficultOrAssistedRecall)]
    [InlineData(false, 2, 0, AnswerOutcome.Forgotten, 0, ReviewGradeReason.FailedInitialRecall)]
    [InlineData(false, 2, 1, AnswerOutcome.Forgotten, 0, ReviewGradeReason.FailedInitialRecall)]
    [InlineData(false, 2, 0, AnswerOutcome.NearMiss, 2, ReviewGradeReason.NearMissInitialRecall)]
    public void Capture_ReviewV2InitialRecall_PersistsRawSignalAndGrade(
        bool isCorrect,
        double responseTimeSeconds,
        int hintCount,
        AnswerOutcome outcome,
        int expectedGrade,
        ReviewGradeReason expectedReason)
    {
        var session = CreateSession(SessionType.Review, QuestionFlowVersions.Current);
        var sessionVocabulary = new SessionVocabulary();
        var answer = CreateAnswer(isCorrect, responseTimeSeconds, hintCount, outcome);

        var snapshot = _recorder.Capture(
            session,
            sessionVocabulary,
            answer,
            InitialRecallStep());

        snapshot.Should().NotBeNull();
        sessionVocabulary.InitialRecallAnswerRecord.Should().BeSameAs(answer);
        sessionVocabulary.InitialRecallAt.Should().Be(answer.CreatedAt);
        sessionVocabulary.InitialRecallCorrect.Should().Be(isCorrect);
        sessionVocabulary.InitialRecallGrade.Should().Be(expectedGrade);
        sessionVocabulary.InitialRecallGradingPolicyVersion
            .Should().Be(InitialRecallGradingPolicy.Version);
        sessionVocabulary.InitialRecallGradeReason.Should().Be(expectedReason);
    }

    [Theory]
    [InlineData(SessionType.Learning, QuestionFlowVersions.Current)]
    [InlineData(SessionType.Review, QuestionFlowVersions.Legacy)]
    public void Capture_NonVersionedReview_DoesNotCreateSnapshot(
        SessionType sessionType,
        int flowVersion)
    {
        var sessionVocabulary = new SessionVocabulary();

        var snapshot = _recorder.Capture(
            CreateSession(sessionType, flowVersion),
            sessionVocabulary,
            CreateAnswer(true, 2, 0),
            InitialRecallStep());

        snapshot.Should().BeNull();
        sessionVocabulary.InitialRecallAnswerRecord.Should().BeNull();
        sessionVocabulary.InitialRecallGrade.Should().BeNull();
    }

    [Fact]
    public void Capture_WhenSnapshotAlreadyExists_IsImmutable()
    {
        var firstAnswer = CreateAnswer(false, 7, 0);
        var sessionVocabulary = new SessionVocabulary();
        var session = CreateSession(SessionType.Review, QuestionFlowVersions.Current);

        _recorder.Capture(session, sessionVocabulary, firstAnswer, InitialRecallStep());
        var secondCapture = _recorder.Capture(
            session,
            sessionVocabulary,
            CreateAnswer(true, 1, 0),
            InitialRecallStep());

        secondCapture.Should().BeNull();
        sessionVocabulary.InitialRecallAnswerRecord.Should().BeSameAs(firstAnswer);
        sessionVocabulary.InitialRecallCorrect.Should().BeFalse();
        sessionVocabulary.InitialRecallGrade.Should().Be(0);
        sessionVocabulary.InitialRecallGradeReason
            .Should().Be(ReviewGradeReason.FailedInitialRecall);
    }

    private static LearningSession CreateSession(
        SessionType type,
        int flowVersion) => new()
    {
        Type = type,
        FlowVersion = flowVersion
    };

    private static AnswerRecord CreateAnswer(
        bool isCorrect,
        double responseTimeSeconds,
        int hintCount,
        AnswerOutcome outcome = AnswerOutcome.Correct) => new()
    {
        SubmissionId = Guid.NewGuid(),
        Answer = "answer",
        QuestionType = QuestionType.FillInBlank,
        QuestionPhase = QuestionPhase.InitialRecall,
        FlowVersion = QuestionFlowVersions.Current,
        StageIndexBefore = 0,
        IsCorrect = isCorrect,
        Outcome = outcome,
        ResponseTimeSeconds = responseTimeSeconds,
        HintCount = hintCount,
        CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    private static FlowStep InitialRecallStep() => new(
        QuestionType.FillInBlank,
        QuestionPhase.InitialRecall,
        RevealsAnswer: false,
        CountsAsRecall: true,
        IsRemediation: false);
}
