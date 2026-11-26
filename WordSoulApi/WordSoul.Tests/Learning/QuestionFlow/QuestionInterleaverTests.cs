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

    [Fact]
    public void ComputeDynamicRetrySpacings_AdjustsByStreakAndIgnoresBonusChallenges()
    {
        var baseTime = new DateTime(2026, 11, 26, 10, 0, 0, DateTimeKind.Utc);
        var records = new List<WordSoul.Domain.Entities.AnswerRecord>
        {
            // Vocab 1: 2 consecutive failures -> struggling spacing 1
            new() { VocabularyId = 1, Answer = "x", IsCorrect = false, Outcome = AnswerOutcome.Forgotten, QuestionPhase = QuestionPhase.PreTest, CreatedAt = baseTime },
            new() { VocabularyId = 1, Answer = "y", IsCorrect = false, Outcome = AnswerOutcome.WrongWord, QuestionPhase = QuestionPhase.GuidedRecall, CreatedAt = baseTime.AddSeconds(10) },
            // BonusChallenge correct on Vocab 1 should NOT reset streak
            new() { VocabularyId = 1, Answer = "word_1", IsCorrect = true, Outcome = AnswerOutcome.Correct, QuestionPhase = QuestionPhase.BonusChallenge, CreatedAt = baseTime.AddSeconds(15) },

            // Vocab 2: 1 trailing failure after earlier success -> default spacing 2
            new() { VocabularyId = 2, Answer = "word_2", IsCorrect = true, Outcome = AnswerOutcome.Correct, QuestionPhase = QuestionPhase.PreTest, CreatedAt = baseTime },
            new() { VocabularyId = 2, Answer = "bad", IsCorrect = false, Outcome = AnswerOutcome.Forgotten, QuestionPhase = QuestionPhase.GuidedRecall, CreatedAt = baseTime.AddSeconds(20) },

            // Vocab 3: failed once, then succeeded -> expanded spacing 4
            new() { VocabularyId = 3, Answer = "bad", IsCorrect = false, Outcome = AnswerOutcome.WrongWord, QuestionPhase = QuestionPhase.PreTest, CreatedAt = baseTime },
            new() { VocabularyId = 3, Answer = "word_3", IsCorrect = true, Outcome = AnswerOutcome.Correct, QuestionPhase = QuestionPhase.Recognition, CreatedAt = baseTime.AddSeconds(30) },

            // Vocab 4: clean success only -> omitted (normal queue)
            new() { VocabularyId = 4, Answer = "word_4", IsCorrect = true, Outcome = AnswerOutcome.Correct, QuestionPhase = QuestionPhase.Study, CreatedAt = baseTime }
        };

        var spacings = QuestionInterleaver.ComputeDynamicRetrySpacings(records);

        spacings[1].Should().Be(QuestionInterleaver.StrugglingRetrySpacing);
        spacings[2].Should().Be(QuestionInterleaver.DefaultRetrySpacing);
        spacings[3].Should().Be(QuestionInterleaver.ExpandingRetrySpacing);
        spacings.Should().NotContainKey(4);
    }

    [Fact]
    public void InterleaveWithDynamicSpacing_SchedulesExpandingIntervalsCleanly()
    {
        var questions = Enumerable.Range(1, 10)
            .Select(id => CreateQuestion(id, QuestionType.FillInBlank, QuestionPhase.GuidedRecall))
            .ToList();

        // Vocab 8 struggling (spacing 1), Vocab 9 failed once (spacing 2), Vocab 10 recovered (spacing 4)
        var spacings = new Dictionary<int, int>
        {
            [8] = 1,
            [9] = 2,
            [10] = 4
        };

        var result = QuestionInterleaver.InterleaveWithDynamicSpacing(questions, spacings);

        result.Select(q => q.VocabularyId).Should().ContainInOrder(
            1, 8,
            2, 3, 9,
            4, 5, 6, 7, 10);
    }
}
