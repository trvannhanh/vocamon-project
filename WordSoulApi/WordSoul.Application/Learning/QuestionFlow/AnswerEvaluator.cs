using WordSoul.Domain.Enums;

namespace WordSoul.Application.Learning.QuestionFlow;

/// <summary>
/// Academic and UX answer evaluator for the learning and review flows.
/// Academic truth is always strictly preserved: only exact matches count
/// as AcademicCorrect. Non-exact matches are classified into NearMiss
/// (typo), WrongWord (confusion with another session word) or Forgotten
/// to guide UX remediation and adaptive transitions.
/// </summary>
public static class AnswerEvaluator
{
    public static AnswerVerdict Evaluate(
        QuestionType questionType,
        string? answer,
        string? targetWord,
        IReadOnlyList<string> sessionWords,
        QuestionVariant variant = QuestionVariant.WordFromMeaning)
    {
        var normalizedAnswer = NormalizeAnswer(answer);
        var normalizedTarget = NormalizeAnswer(targetWord);

        if (questionType == QuestionType.Flashcard)
        {
            return new AnswerVerdict(
                Outcome: AnswerOutcome.Correct,
                AcademicCorrect: true,
                LevenshteinDistance: 0,
                ConfusedWithWord: null);
        }

        var isExactMatch = string.Equals(
            normalizedAnswer,
            normalizedTarget,
            StringComparison.OrdinalIgnoreCase);

        if (isExactMatch)
        {
            return new AnswerVerdict(
                Outcome: AnswerOutcome.Correct,
                AcademicCorrect: true,
                LevenshteinDistance: 0,
                ConfusedWithWord: null);
        }

        // Academic truth: not an exact match
        if (questionType is QuestionType.FillInBlank or QuestionType.Listening)
        {
            if (LevenshteinDistance.IsNearMiss(normalizedAnswer, normalizedTarget, out int distance))
            {
                return new AnswerVerdict(
                    Outcome: AnswerOutcome.NearMiss,
                    AcademicCorrect: false,
                    LevenshteinDistance: distance,
                    ConfusedWithWord: null);
            }
        }

        // Check if the answer matches another candidate in the current session
        var confusedCandidate = sessionWords.FirstOrDefault(w =>
            !string.Equals(w, targetWord, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(NormalizeAnswer(w), normalizedAnswer, StringComparison.OrdinalIgnoreCase));

        if (confusedCandidate != null)
        {
            return new AnswerVerdict(
                Outcome: AnswerOutcome.WrongWord,
                AcademicCorrect: false,
                LevenshteinDistance: null,
                ConfusedWithWord: confusedCandidate);
        }

        return new AnswerVerdict(
            Outcome: AnswerOutcome.Forgotten,
            AcademicCorrect: false,
            LevenshteinDistance: null,
            ConfusedWithWord: null);
    }

    public static string NormalizeAnswer(string? value)
    {
        var normalized = (value ?? string.Empty)
            .Normalize(System.Text.NormalizationForm.FormKC);
        return string.Join(
            ' ',
            normalized.Split(
                (char[]?)null,
                StringSplitOptions.RemoveEmptyEntries));
    }
}
