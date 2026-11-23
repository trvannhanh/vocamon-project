using FluentAssertions;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Learning.QuestionFlow;

[Trait("Category", "QuestionFlow")]
[Trait("Suite", "QuestionVariant")]
public class QuestionVariantTests
{
    private readonly AdaptiveLearningFlowPolicy _adaptivePolicy = new();

    [Fact]
    public void FlowStep_DefaultConstructor_SetsWordFromMeaningVariant()
    {
        var step = new FlowStep(
            QuestionType.MultipleChoice,
            QuestionPhase.Recognition,
            RevealsAnswer: false,
            CountsAsRecall: true,
            IsRemediation: false);

        step.Variant.Should().Be(QuestionVariant.WordFromMeaning);
    }

    [Theory]
    [InlineData(0, QuestionVariant.WordFromMeaning)]
    [InlineData(1, QuestionVariant.StandardFlashcard)]
    [InlineData(2, QuestionVariant.FillInContext)]
    [InlineData(3, QuestionVariant.MeaningFromWord)]
    [InlineData(4, QuestionVariant.ListenAndType)]
    public void AdaptivePolicy_StepsHaveExpectedVariants(int stageIndex, QuestionVariant expectedVariant)
    {
        var step = _adaptivePolicy.GetStep(stageIndex);
        step.Variant.Should().Be(expectedVariant);
    }

    [Fact]
    public void Evaluate_MeaningFromWord_ExactMatch_ReturnsCorrect()
    {
        var targetMeaning = "Con mèo";
        var candidates = new List<string> { "Con chó", "Con chim", "Con cá" };

        var verdict = AnswerEvaluator.Evaluate(
            QuestionType.MultipleChoice,
            answer: "Con mèo",
            targetWord: targetMeaning,
            sessionWords: candidates,
            variant: QuestionVariant.MeaningFromWord);

        verdict.Outcome.Should().Be(AnswerOutcome.Correct);
        verdict.AcademicCorrect.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_MeaningFromWord_MatchesAnotherMeaning_ReturnsWrongWord()
    {
        var targetMeaning = "Con mèo";
        var candidates = new List<string> { "Con chó", "Con chim", "Con cá" };

        var verdict = AnswerEvaluator.Evaluate(
            QuestionType.MultipleChoice,
            answer: "Con chó",
            targetWord: targetMeaning,
            sessionWords: candidates,
            variant: QuestionVariant.MeaningFromWord);

        verdict.Outcome.Should().Be(AnswerOutcome.WrongWord);
        verdict.AcademicCorrect.Should().BeFalse();
        verdict.ConfusedWithWord.Should().Be("Con chó");
    }

    [Fact]
    public void Evaluate_MeaningFromWord_RandomAnswer_ReturnsForgotten()
    {
        var targetMeaning = "Con mèo";
        var candidates = new List<string> { "Con chó", "Con chim", "Con cá" };

        var verdict = AnswerEvaluator.Evaluate(
            QuestionType.MultipleChoice,
            answer: "Bầu trời",
            targetWord: targetMeaning,
            sessionWords: candidates,
            variant: QuestionVariant.MeaningFromWord);

        verdict.Outcome.Should().Be(AnswerOutcome.Forgotten);
        verdict.AcademicCorrect.Should().BeFalse();
        verdict.ConfusedWithWord.Should().BeNull();
    }

    [Fact]
    public void Evaluate_MeaningFromWord_WhitespaceAndFormKC_NormalizedProperly()
    {
        // Combined accent vs precomposed accent normalization in Vietnamese
        var targetMeaning = "Học tập";
        var candidates = new List<string> { "Làm việc", "Nghỉ ngơi" };

        var verdict = AnswerEvaluator.Evaluate(
            QuestionType.MultipleChoice,
            answer: "  học   tập  ",
            targetWord: targetMeaning,
            sessionWords: candidates,
            variant: QuestionVariant.MeaningFromWord);

        verdict.Outcome.Should().Be(AnswerOutcome.Correct);
        verdict.AcademicCorrect.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_FillWithFirstLetter_PreservesNearMissAndAcademicCorrect()
    {
        var targetWord = "elephant";
        var candidates = new List<string> { "giraffe", "monkey" };

        // 1 typo in an 8-letter word is NearMiss
        var verdict = AnswerEvaluator.Evaluate(
            QuestionType.FillInBlank,
            answer: "elephent",
            targetWord: targetWord,
            sessionWords: candidates,
            variant: QuestionVariant.FillWithFirstLetter);

        verdict.Outcome.Should().Be(AnswerOutcome.NearMiss);
        verdict.AcademicCorrect.Should().BeFalse();
        verdict.LevenshteinDistance.Should().Be(1);
    }
}
