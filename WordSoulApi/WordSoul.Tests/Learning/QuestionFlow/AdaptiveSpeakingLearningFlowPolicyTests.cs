using FluentAssertions;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Learning.QuestionFlow;

[Trait("Category", "QuestionFlow")]
[Trait("Suite", "AdaptiveQuestionFlow")]
public class AdaptiveSpeakingLearningFlowPolicyTests
{
    private readonly AdaptiveSpeakingLearningFlowPolicy _policy = new();

    private static AnswerVerdict CorrectVerdict =>
        new(AnswerOutcome.Correct, AcademicCorrect: true, LevenshteinDistance: null, ConfusedWithWord: null);

    private static AnswerVerdict WrongVerdict =>
        new(AnswerOutcome.Forgotten, AcademicCorrect: false, LevenshteinDistance: null, ConfusedWithWord: null);

    [Fact]
    public void Version_ReturnsAdaptiveWithSpeaking()
    {
        _policy.Version.Should().Be(QuestionFlowVersions.AdaptiveWithSpeaking);
    }

    [Fact]
    public void TotalStages_ReturnsSix()
    {
        _policy.TotalStages.Should().Be(6);
    }

    [Theory]
    [InlineData(0, QuestionType.MultipleChoice, QuestionPhase.PreTest, QuestionVariant.WordFromMeaning)]
    [InlineData(1, QuestionType.Flashcard, QuestionPhase.Study, QuestionVariant.StandardFlashcard)]
    [InlineData(2, QuestionType.FillInBlank, QuestionPhase.GuidedRecall, QuestionVariant.FillInContext)]
    [InlineData(3, QuestionType.MultipleChoice, QuestionPhase.Recognition, QuestionVariant.MeaningFromWord)]
    [InlineData(4, QuestionType.Listening, QuestionPhase.ProductiveRecall, QuestionVariant.ListenAndType)]
    [InlineData(5, QuestionType.Speaking, QuestionPhase.ProductiveRecall, QuestionVariant.SpeakWord)]
    public void GetStep_ReturnsExpectedSixStages(
        int stageIndex,
        QuestionType expectedType,
        QuestionPhase expectedPhase,
        QuestionVariant expectedVariant)
    {
        var step = _policy.GetStep(stageIndex);

        step.QuestionType.Should().Be(expectedType);
        step.Phase.Should().Be(expectedPhase);
        step.Variant.Should().Be(expectedVariant);
    }

    [Fact]
    public void Stage4_Listening_Correct_AdvancesToStage5Speaking()
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 4,
            verdict: CorrectVerdict,
            responseTimeSeconds: 4.0,
            hintCount: 0);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(5);
    }

    [Fact]
    public void Stage5_Speaking_Correct_CompletesVocabulary()
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 5,
            verdict: CorrectVerdict,
            responseTimeSeconds: 3.0,
            hintCount: 0);

        transition.IsCompleted.Should().BeTrue();
        transition.NextStageIndex.Should().BeNull();
    }

    [Fact]
    public void Stage5_Speaking_Wrong_FallsBackToListening()
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 5,
            verdict: WrongVerdict,
            responseTimeSeconds: 4.0,
            hintCount: 0);

        transition.IsCompleted.Should().BeFalse();
        transition.NextStageIndex.Should().Be(4);
    }

    [Fact]
    public void Stage0_PreTest_FastCorrect_StillCompletesImmediately()
    {
        var transition = _policy.EvaluateAdaptive(
            stageIndex: 0,
            verdict: CorrectVerdict,
            responseTimeSeconds: 2.0,
            hintCount: 0);

        transition.IsCompleted.Should().BeTrue();
        transition.NextStageIndex.Should().BeNull();
    }
}
