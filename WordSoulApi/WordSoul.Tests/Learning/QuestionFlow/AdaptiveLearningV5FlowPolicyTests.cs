using FluentAssertions;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Learning.QuestionFlow;

[Trait("Category", "QuestionFlow")]
[Trait("Suite", "AdaptiveQuestionFlowV5")]
public class AdaptiveLearningV5FlowPolicyTests
{
    private readonly AdaptiveLearningV5FlowPolicy _policy = new();

    private static AnswerVerdict CorrectVerdict =>
        new(AnswerOutcome.Correct, AcademicCorrect: true, LevenshteinDistance: null, ConfusedWithWord: null);

    private static AnswerVerdict WrongVerdict =>
        new(AnswerOutcome.Forgotten, AcademicCorrect: false, LevenshteinDistance: null, ConfusedWithWord: null);

    [Fact]
    public void Version_AndTotalStages_MatchV5Spec()
    {
        _policy.Version.Should().Be(QuestionFlowVersions.AdaptiveV5);
        _policy.TotalStages.Should().Be(6);
    }

    [Theory]
    [InlineData(0, QuestionType.MultipleChoice, QuestionPhase.PreTest, QuestionVariant.WordFromMeaning, false, true)]
    [InlineData(1, QuestionType.Flashcard, QuestionPhase.Study, QuestionVariant.StandardFlashcard, true, false)]
    [InlineData(2, QuestionType.MultipleChoice, QuestionPhase.Recognition, QuestionVariant.MeaningFromWord, false, true)]
    [InlineData(3, QuestionType.FillInBlank, QuestionPhase.GuidedRecall, QuestionVariant.FillInContext, false, true)]
    [InlineData(4, QuestionType.Listening, QuestionPhase.ProductiveRecall, QuestionVariant.ListenAndType, false, true)]
    [InlineData(5, QuestionType.Speaking, QuestionPhase.ProductiveRecall, QuestionVariant.SpeakWord, false, true)]
    public void GetStep_ReturnsScaffoldedSixStages(
        int stageIndex,
        QuestionType expectedType,
        QuestionPhase expectedPhase,
        QuestionVariant expectedVariant,
        bool expectedRevealsAnswer,
        bool expectedCountsAsRecall)
    {
        var step = _policy.GetStep(stageIndex);

        step.QuestionType.Should().Be(expectedType);
        step.Phase.Should().Be(expectedPhase);
        step.Variant.Should().Be(expectedVariant);
        step.RevealsAnswer.Should().Be(expectedRevealsAnswer);
        step.CountsAsRecall.Should().Be(expectedCountsAsRecall);
        step.IsRemediation.Should().BeFalse();
    }

    [Theory]
    [InlineData(1.5, 0)]
    [InlineData(5.0, 0)]
    public void Stage0_PreTest_FastUnaidedCorrect_JumpsToListeningWithoutCompleting(
        double responseTimeSeconds,
        int hintCount)
    {
        var transition = _policy.EvaluateAdaptive(0, CorrectVerdict, responseTimeSeconds, hintCount);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(4);
    }

    [Theory]
    [InlineData(5.1, 0)]
    [InlineData(3.0, 1)]
    public void Stage0_PreTest_SlowOrHintedCorrect_JumpsToFillInContext(
        double responseTimeSeconds,
        int hintCount)
    {
        var transition = _policy.EvaluateAdaptive(0, CorrectVerdict, responseTimeSeconds, hintCount);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(3);
    }

    [Fact]
    public void Stage0_PreTest_Wrong_FallsBackToStudyFlashcard()
    {
        var transition = _policy.EvaluateAdaptive(0, WrongVerdict, 2.0, 0);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(1);
    }

    [Fact]
    public void Stage2_Recognition_CorrectAlwaysProceedsToFillInContext()
    {
        var fastTransition = _policy.EvaluateAdaptive(2, CorrectVerdict, responseTimeSeconds: 1.0, hintCount: 0);
        fastTransition.IsCompleted.Should().BeFalse();
        fastTransition.NextStageIndex.Should().Be(3);

        var wrongTransition = _policy.EvaluateAdaptive(2, WrongVerdict, responseTimeSeconds: 4.0, hintCount: 0);
        wrongTransition.IsCompleted.Should().BeFalse();
        wrongTransition.NextStageIndex.Should().Be(1);
    }

    [Theory]
    [InlineData(1, true, 2, false)]
    [InlineData(3, true, 4, false)]
    [InlineData(3, false, 2, false)]
    [InlineData(4, true, 5, false)]
    [InlineData(4, false, 3, false)]
    [InlineData(5, true, null, true)]
    [InlineData(5, false, 4, false)]
    public void Transitions_FollowScaffoldedLadder(
        int stageIndex,
        bool isCorrect,
        int? expectedNextStage,
        bool expectedCompleted)
    {
        var transition = _policy.Evaluate(stageIndex, isCorrect);

        transition.NextStageIndex.Should().Be(expectedNextStage);
        transition.IsCompleted.Should().Be(expectedCompleted);
    }

    [Fact]
    public void GetStep_OutOfRange_Throws()
    {
        var act = () => _policy.GetStep(6);
        act.Should().Throw<InvalidOperationException>();
    }
}
