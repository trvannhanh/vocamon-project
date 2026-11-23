using FluentAssertions;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Learning.QuestionFlow;

[Trait("Category", "QuestionFlow")]
[Trait("Suite", "AdaptiveQuestionFlow")]
public class AdaptiveLearningFlowPolicyTests
{
    private readonly AdaptiveLearningFlowPolicy _policy = new();

    private static AnswerVerdict CorrectVerdict =>
        new(AnswerOutcome.Correct, AcademicCorrect: true, LevenshteinDistance: null, ConfusedWithWord: null);

    private static AnswerVerdict WrongVerdict =>
        new(AnswerOutcome.Forgotten, AcademicCorrect: false, LevenshteinDistance: null, ConfusedWithWord: null);

    private static AnswerVerdict NearMissVerdict =>
        new(AnswerOutcome.NearMiss, AcademicCorrect: false, LevenshteinDistance: 1, ConfusedWithWord: null);

    [Fact]
    public void Version_ReturnsAdaptive()
    {
        _policy.Version.Should().Be(QuestionFlowVersions.Adaptive);
    }

    [Fact]
    public void TotalStages_ReturnsFive()
    {
        _policy.TotalStages.Should().Be(5);
    }

    [Theory]
    [InlineData(0, QuestionType.MultipleChoice, QuestionPhase.PreTest, false, true, false)]
    [InlineData(1, QuestionType.Flashcard, QuestionPhase.Study, true, false, false)]
    [InlineData(2, QuestionType.FillInBlank, QuestionPhase.GuidedRecall, false, true, false)]
    [InlineData(3, QuestionType.MultipleChoice, QuestionPhase.Recognition, false, true, false)]
    [InlineData(4, QuestionType.Listening, QuestionPhase.ProductiveRecall, false, true, false)]
    public void GetStep_ReturnsExpectedStep(
        int stageIndex,
        QuestionType expectedType,
        QuestionPhase expectedPhase,
        bool revealsAnswer,
        bool countsAsRecall,
        bool isRemediation)
    {
        var step = _policy.GetStep(stageIndex);

        step.QuestionType.Should().Be(expectedType);
        step.Phase.Should().Be(expectedPhase);
        step.RevealsAnswer.Should().Be(revealsAnswer);
        step.CountsAsRecall.Should().Be(countsAsRecall);
        step.IsRemediation.Should().Be(isRemediation);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    [InlineData(99)]
    public void GetStep_InvalidStage_Throws(int stageIndex)
    {
        var act = () => _policy.GetStep(stageIndex);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage($"*Stage index {stageIndex} is outside adaptive question flow*");
    }

    // ── Stage 0: PreTest ──────────────────────────────────────────────────────────

    [Theory]
    [InlineData(2.0, 0)]
    [InlineData(5.0, 0)]
    public void Stage0_PreTest_FastCorrect_CompletesImmediately(double responseTime, int hints)
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 0,
            verdict: CorrectVerdict,
            responseTimeSeconds: responseTime,
            hintCount: hints);

        transition.IsCompleted.Should().BeTrue();
        transition.NextStageIndex.Should().BeNull();
    }

    [Theory]
    [InlineData(5.1, 0)] // slow
    [InlineData(10.0, 0)] // slow
    [InlineData(3.0, 1)] // fast but used hint
    public void Stage0_PreTest_SlowOrHintedCorrect_JumpsToProductiveRecall(double responseTime, int hints)
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 0,
            verdict: CorrectVerdict,
            responseTimeSeconds: responseTime,
            hintCount: hints);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(4); // Stage 4: ProductiveRecall
    }

    [Fact]
    public void Stage0_PreTest_Wrong_FallsBackToStudyFlashcard()
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 0,
            verdict: WrongVerdict,
            responseTimeSeconds: 3.0,
            hintCount: 0);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(1); // Stage 1: Study Flashcard
    }

    [Fact]
    public void Stage0_PreTest_NearMiss_FallsBackToStudyFlashcard()
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 0,
            verdict: NearMissVerdict,
            responseTimeSeconds: 2.0,
            hintCount: 0);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(1);
    }

    // ── Stage 1: Study (Flashcard) ────────────────────────────────────────────────

    [Fact]
    public void Stage1_Study_AdvancesToGuidedRecall()
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 1,
            verdict: CorrectVerdict,
            responseTimeSeconds: 1.0,
            hintCount: 0);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(2); // Stage 2: GuidedRecall
    }

    // ── Stage 2: GuidedRecall (FillInBlank) ────────────────────────────────────────

    [Theory]
    [InlineData(3.0, 0)]
    [InlineData(8.0, 0)]
    public void Stage2_GuidedRecall_FastCorrect_SkipsRecognitionToProductiveRecall(double responseTime, int hints)
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 2,
            verdict: CorrectVerdict,
            responseTimeSeconds: responseTime,
            hintCount: hints);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(4); // Stage 4: ProductiveRecall (skipped Stage 3 Recognition)
    }

    [Theory]
    [InlineData(8.1, 0)] // slow
    [InlineData(12.0, 0)] // slow
    [InlineData(4.0, 1)] // fast but used hint
    public void Stage2_GuidedRecall_SlowOrHintedCorrect_GoesToRecognition(double responseTime, int hints)
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 2,
            verdict: CorrectVerdict,
            responseTimeSeconds: responseTime,
            hintCount: hints);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(3); // Stage 3: Recognition
    }

    [Fact]
    public void Stage2_GuidedRecall_Wrong_FallsBackToStudyFlashcard()
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 2,
            verdict: WrongVerdict,
            responseTimeSeconds: 5.0,
            hintCount: 0);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(1); // Stage 1: Study Flashcard
    }

    // ── Stage 3: Recognition (MCQ) ────────────────────────────────────────────────

    [Fact]
    public void Stage3_Recognition_Correct_AdvancesToProductiveRecall()
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 3,
            verdict: CorrectVerdict,
            responseTimeSeconds: 4.0,
            hintCount: 0);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(4); // Stage 4: ProductiveRecall
    }

    [Fact]
    public void Stage3_Recognition_Wrong_FallsBackToGuidedRecall()
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 3,
            verdict: WrongVerdict,
            responseTimeSeconds: 4.0,
            hintCount: 0);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(2); // Stage 2: GuidedRecall
    }

    // ── Stage 4: ProductiveRecall (Listening) ─────────────────────────────────────

    [Fact]
    public void Stage4_ProductiveRecall_Correct_Completes()
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 4,
            verdict: CorrectVerdict,
            responseTimeSeconds: 6.0,
            hintCount: 0);

        transition.IsCompleted.Should().BeTrue();
        transition.NextStageIndex.Should().BeNull();
    }

    [Fact]
    public void Stage4_ProductiveRecall_Wrong_FallsBackToRecognition()
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 4,
            verdict: WrongVerdict,
            responseTimeSeconds: 6.0,
            hintCount: 0);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(3); // Stage 3: Recognition
    }

    // ── Base Evaluate overload fallback ──────────────────────────────────────────

    [Fact]
    public void Evaluate_BaseOverload_WorksConsistently()
    {
        // Stage 1 -> Stage 2
        var t1 = _policy.Evaluate(1, isCorrect: true);
        t1.NextStageIndex.Should().Be(2);

        // Stage 3 -> Stage 4
        var t3 = _policy.Evaluate(3, isCorrect: true);
        t3.NextStageIndex.Should().Be(4);

        // Stage 4 -> Completed
        var t4 = _policy.Evaluate(4, isCorrect: true);
        t4.IsCompleted.Should().BeTrue();

        // Stage 4 Wrong -> Stage 3
        var t4Wrong = _policy.Evaluate(4, isCorrect: false);
        t4Wrong.NextStageIndex.Should().Be(3);
    }
}
