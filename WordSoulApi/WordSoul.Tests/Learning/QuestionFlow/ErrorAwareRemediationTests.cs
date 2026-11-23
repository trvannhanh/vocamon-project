using FluentAssertions;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Learning.QuestionFlow;

[Trait("Suite", "ErrorAwareRemediation")]
public class ErrorAwareRemediationTests
{
    private static readonly string[] SessionWords = ["apple", "banana", "cherry", "grape", "orange"];

    [Theory]
    [InlineData("apple", "apple", 0)]
    [InlineData("Apple", "apple", 0)]
    [InlineData("aple", "apple", 1)]
    [InlineData("applee", "apple", 1)]
    [InlineData("appl", "apple", 1)]
    [InlineData("bpple", "apple", 1)]
    [InlineData("orange", "apple", 5)]
    [InlineData("", "test", 4)]
    [InlineData("test", "", 4)]
    public void LevenshteinDistance_Compute_ReturnsExpectedDistance(
        string source,
        string target,
        int expectedDistance)
    {
        var distance = LevenshteinDistance.Compute(source, target);
        distance.Should().Be(expectedDistance);
    }

    [Theory]
    [InlineData("cat", "car", false)]       // Length 3: threshold 0 (too short, avoid false positives)
    [InlineData("dog", "dot", false)]       // Length 3: threshold 0
    [InlineData("word", "ward", true)]      // Length 4: distance 1, threshold 1 -> true
    [InlineData("apple", "aple", true)]     // Length 5: distance 1, threshold 1 -> true
    [InlineData("banana", "bannana", true)] // Length 6: distance 1, threshold 2 -> true
    [InlineData("elephant", "elefant", true)]// Length 8: distance 2 (ph -> f is 2 ops), threshold 2 -> true
    [InlineData("elephant", "cat", false)]  // Too different -> false
    [InlineData("apple", "apple", false)]   // Exact match -> false (IsNearMiss requires distance > 0)
    public void LevenshteinDistance_IsNearMiss_RespectsWordLengthThreshold(
        string answer,
        string correct,
        bool expectedNearMiss)
    {
        var isNearMiss = LevenshteinDistance.IsNearMiss(answer, correct, out _);
        isNearMiss.Should().Be(expectedNearMiss);
    }

    [Fact]
    public void Threshold_NarrowsForShortWords()
    {
        LevenshteinDistance.NearMissThreshold(2).Should().Be(0);
        LevenshteinDistance.NearMissThreshold(3).Should().Be(0);
        LevenshteinDistance.NearMissThreshold(4).Should().Be(1);
        LevenshteinDistance.NearMissThreshold(5).Should().Be(1);
        LevenshteinDistance.NearMissThreshold(6).Should().Be(2);
        LevenshteinDistance.NearMissThreshold(10).Should().Be(2);
    }

    [Theory]
    [InlineData("apple", "apple")]
    [InlineData("Apple", "apple")]
    [InlineData("  APPLE  ", "apple")]
    public void AnswerEvaluator_ExactMatch_ReturnsCorrect(string answer, string target)
    {
        var verdict = AnswerEvaluator.Evaluate(
            QuestionType.FillInBlank,
            answer,
            target,
            SessionWords);

        verdict.Outcome.Should().Be(AnswerOutcome.Correct);
        verdict.AcademicCorrect.Should().BeTrue();
        verdict.LevenshteinDistance.Should().Be(0);
        verdict.ConfusedWithWord.Should().BeNull();
    }

    [Fact]
    public void AnswerEvaluator_Flashcard_AlwaysReturnsCorrect()
    {
        var verdict = AnswerEvaluator.Evaluate(
            QuestionType.Flashcard,
            "anything",
            "apple",
            SessionWords);

        verdict.Outcome.Should().Be(AnswerOutcome.Correct);
        verdict.AcademicCorrect.Should().BeTrue();
    }

    [Fact]
    public void AnswerEvaluator_NearMiss_ReturnsNearMissAndPreservesAcademicFalsity()
    {
        var verdict = AnswerEvaluator.Evaluate(
            QuestionType.FillInBlank,
            "aple",
            "apple",
            SessionWords);

        verdict.Outcome.Should().Be(AnswerOutcome.NearMiss);
        verdict.AcademicCorrect.Should().BeFalse("NearMiss must never count as academically correct");
        verdict.LevenshteinDistance.Should().Be(1);
        verdict.ConfusedWithWord.Should().BeNull();
    }

    [Fact]
    public void AnswerEvaluator_ShortWordTypo_DoesNotQualifyAsNearMiss()
    {
        var verdict = AnswerEvaluator.Evaluate(
            QuestionType.FillInBlank,
            "car",
            "cat",
            SessionWords);

        // "cat" is 3 chars, threshold 0 -> distance 1 does not qualify as near miss
        verdict.Outcome.Should().Be(AnswerOutcome.Forgotten);
        verdict.AcademicCorrect.Should().BeFalse();
    }

    [Fact]
    public void AnswerEvaluator_ConfusedWithSessionWord_ReturnsWrongWord()
    {
        // Target is "apple", user entered "banana" which is another word in the session
        var verdict = AnswerEvaluator.Evaluate(
            QuestionType.MultipleChoice,
            "banana",
            "apple",
            SessionWords);

        verdict.Outcome.Should().Be(AnswerOutcome.WrongWord);
        verdict.AcademicCorrect.Should().BeFalse();
        verdict.ConfusedWithWord.Should().Be("banana");
    }

    [Fact]
    public void AnswerEvaluator_UnrelatedAnswer_ReturnsForgotten()
    {
        var verdict = AnswerEvaluator.Evaluate(
            QuestionType.FillInBlank,
            "spaceship",
            "apple",
            SessionWords);

        verdict.Outcome.Should().Be(AnswerOutcome.Forgotten);
        verdict.AcademicCorrect.Should().BeFalse();
        verdict.ConfusedWithWord.Should().BeNull();
    }
}
