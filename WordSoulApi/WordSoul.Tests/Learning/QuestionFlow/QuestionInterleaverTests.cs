using FluentAssertions;
using WordSoul.Application.DTOs.QuizQuestion;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Learning.QuestionFlow;

[Trait("Category", "QuestionFlow")]
[Trait("Suite", "QuestionInterleaving")]
public class QuestionInterleaverTests
{
    private static QuizQuestionDto CreateQuestion(int vocabId, QuestionType type, QuestionPhase phase) =>
        new()
        {
            VocabularyId = vocabId,
            QuestionType = type,
            Phase = phase,
            Word = $"word_{vocabId}",
            Meaning = $"meaning_{vocabId}"
        };

    [Fact]
    public void Interleave_NullOrEmptyOrSingle_ReturnsUnchanged()
    {
        QuestionInterleaver.Interleave(null!, new HashSet<int>()).Should().BeEmpty();

        var single = new List<QuizQuestionDto> { CreateQuestion(1, QuestionType.MultipleChoice, QuestionPhase.PreTest) };
        var result = QuestionInterleaver.Interleave(single, new HashSet<int> { 1 });
        result.Should().HaveCount(1);
        result[0].VocabularyId.Should().Be(1);
    }

    [Fact]
    public void Interleave_NoFailedQuestions_PreservesAllQuestions()
    {
        var questions = new List<QuizQuestionDto>
        {
            CreateQuestion(1, QuestionType.Flashcard, QuestionPhase.Study),
            CreateQuestion(2, QuestionType.Flashcard, QuestionPhase.Study),
            CreateQuestion(3, QuestionType.Flashcard, QuestionPhase.Study)
        };

        var result = QuestionInterleaver.Interleave(questions, new HashSet<int>());

        result.Should().HaveCount(3);
        result.Select(q => q.VocabularyId).Should().ContainInOrder(1, 2, 3);
    }

    [Fact]
    public void Interleave_SingleFailedQuestion_DelaysAfterSpacing()
    {
        // Vocab 1 is failed, Vocab 2 and 3 are normal
        var questions = new List<QuizQuestionDto>
        {
            CreateQuestion(1, QuestionType.MultipleChoice, QuestionPhase.Recognition),
            CreateQuestion(2, QuestionType.MultipleChoice, QuestionPhase.Recognition),
            CreateQuestion(3, QuestionType.MultipleChoice, QuestionPhase.Recognition)
        };

        var failedIds = new HashSet<int> { 1 };

        // With retrySpacing = 2, Vocab 1 should be placed AFTER 2 normal questions
        var result = QuestionInterleaver.Interleave(questions, failedIds, retrySpacing: 2);

        result.Should().HaveCount(3);
        result[0].VocabularyId.Should().Be(2);
        result[1].VocabularyId.Should().Be(3);
        result[2].VocabularyId.Should().Be(1);
    }

    [Fact]
    public void Interleave_MultipleFailedQuestions_SpacedEvenly()
    {
        // 4 questions: Vocab 1 and Vocab 3 failed; Vocab 2 and Vocab 4 normal
        var questions = new List<QuizQuestionDto>
        {
            CreateQuestion(1, QuestionType.MultipleChoice, QuestionPhase.Recognition),
            CreateQuestion(2, QuestionType.MultipleChoice, QuestionPhase.Recognition),
            CreateQuestion(3, QuestionType.MultipleChoice, QuestionPhase.Recognition),
            CreateQuestion(4, QuestionType.MultipleChoice, QuestionPhase.Recognition)
        };

        var failedIds = new HashSet<int> { 1, 3 };

        // With spacing = 1: Normal(2), Delayed(1), Normal(4), Delayed(3)
        var result = QuestionInterleaver.Interleave(questions, failedIds, retrySpacing: 1);

        result.Should().HaveCount(4);
        result[0].VocabularyId.Should().Be(2);
        result[1].VocabularyId.Should().Be(1);
        result[2].VocabularyId.Should().Be(4);
        result[3].VocabularyId.Should().Be(3);
    }

    [Fact]
    public void Interleave_AllFailedQuestions_DoesNotThrowAndPreservesCount()
    {
        var questions = new List<QuizQuestionDto>
        {
            CreateQuestion(1, QuestionType.MultipleChoice, QuestionPhase.Recognition),
            CreateQuestion(2, QuestionType.MultipleChoice, QuestionPhase.Recognition)
        };

        var failedIds = new HashSet<int> { 1, 2 };

        var result = QuestionInterleaver.Interleave(questions, failedIds, retrySpacing: 2);

        result.Should().HaveCount(2);
        result.Select(q => q.VocabularyId).Should().BeEquivalentTo([1, 2]);
    }

    [Fact]
    public void ApplyStageInterleaving_DiverseTypes_AlternatesCognitivePhases()
    {
        var questions = new List<QuizQuestionDto>
        {
            CreateQuestion(1, QuestionType.MultipleChoice, QuestionPhase.Recognition),
            CreateQuestion(2, QuestionType.MultipleChoice, QuestionPhase.Recognition),
            CreateQuestion(3, QuestionType.FillInBlank, QuestionPhase.GuidedRecall),
            CreateQuestion(4, QuestionType.FillInBlank, QuestionPhase.GuidedRecall),
            CreateQuestion(5, QuestionType.Listening, QuestionPhase.ProductiveRecall)
        };

        var interleaved = QuestionInterleaver.ApplyStageInterleaving(questions);

        interleaved.Should().HaveCount(5);

        // First 3 questions should alternate between the 3 distinct types
        interleaved[0].QuestionType.Should().Be(QuestionType.MultipleChoice);
        interleaved[1].QuestionType.Should().Be(QuestionType.FillInBlank);
        interleaved[2].QuestionType.Should().Be(QuestionType.Listening);

        // Next questions take remaining items
        interleaved[3].QuestionType.Should().Be(QuestionType.MultipleChoice);
        interleaved[4].QuestionType.Should().Be(QuestionType.FillInBlank);
    }

    [Fact]
    public void ApplyStageInterleaving_SameType_PreservesOriginalOrder()
    {
        var questions = new List<QuizQuestionDto>
        {
            CreateQuestion(1, QuestionType.MultipleChoice, QuestionPhase.Recognition),
            CreateQuestion(2, QuestionType.MultipleChoice, QuestionPhase.Recognition),
            CreateQuestion(3, QuestionType.MultipleChoice, QuestionPhase.Recognition)
        };

        var interleaved = QuestionInterleaver.ApplyStageInterleaving(questions);

        interleaved.Select(q => q.VocabularyId).Should().ContainInOrder(1, 2, 3);
    }
}
