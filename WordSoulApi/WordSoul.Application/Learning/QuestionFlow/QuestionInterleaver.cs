using WordSoul.Application.DTOs.QuizQuestion;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Learning.QuestionFlow;

/// <summary>
/// Academic question interleaver implementing Spacing and Interleaving effects:
/// 1. Expanding Retry: Recently failed questions are delayed dynamically based on
///    in-session streak (consecutive fail -> 1, first fail -> 2, recovered -> 4).
/// 2. Stage Interleaving: Questions from diverse stages/types are alternated
///    to avoid consecutive same-format cognitive fatigue and enhance discrimination learning.
/// </summary>
public static class QuestionInterleaver
{
    public const int StrugglingRetrySpacing = 1;
    public const int DefaultRetrySpacing = 2;
    public const int ExpandingRetrySpacing = 4;

    /// <summary>
    /// Computes per-vocabulary retry spacing from non-bonus session AnswerRecords:
    /// - 2+ consecutive trailing failures -> 1 (tight reinforcement)
    /// - 1 trailing failure -> 2 (default spacing)
    /// - Prior failure followed by at least 1 recent success -> 4 (expanding retrieval)
    /// </summary>
    public static IReadOnlyDictionary<int, int> ComputeDynamicRetrySpacings(
        IEnumerable<AnswerRecord>? sessionRecords)
    {
        var spacings = new Dictionary<int, int>();
        if (sessionRecords == null)
            return spacings;

        foreach (var group in sessionRecords
            .Where(ar => ar.QuestionPhase != QuestionPhase.BonusChallenge)
            .GroupBy(ar => ar.VocabularyId))
        {
            var ordered = group
                .OrderBy(ar => ar.CreatedAt)
                .ThenBy(ar => ar.Id)
                .ToList();
            if (ordered.Count == 0)
                continue;

            static bool IsFailure(AnswerRecord ar) =>
                !ar.IsCorrect || ar.Outcome is AnswerOutcome.Forgotten or AnswerOutcome.WrongWord;

            var trailingFailStreak = 0;
            for (var i = ordered.Count - 1; i >= 0; i--)
            {
                if (!IsFailure(ordered[i]))
                    break;
                trailingFailStreak++;
            }

            if (trailingFailStreak >= 2)
            {
                spacings[group.Key] = StrugglingRetrySpacing;
            }
            else if (trailingFailStreak == 1)
            {
                spacings[group.Key] = DefaultRetrySpacing;
            }
            else if (ordered.Any(IsFailure))
            {
                spacings[group.Key] = ExpandingRetrySpacing;
            }
        }

        return spacings;
    }

    public static IReadOnlyList<QuizQuestionDto> Interleave(
        IReadOnlyList<QuizQuestionDto> questions,
        IReadOnlySet<int> recentlyFailedVocabIds,
        int retrySpacing = DefaultRetrySpacing)
    {
        if (questions == null || questions.Count <= 1)
            return questions ?? Array.Empty<QuizQuestionDto>();

        var effectiveSpacing = Math.Max(1, retrySpacing);
        return InterleaveCore(
            questions,
            vocabId => recentlyFailedVocabIds.Contains(vocabId) ? effectiveSpacing : null);
    }

    public static IReadOnlyList<QuizQuestionDto> InterleaveWithDynamicSpacing(
        IReadOnlyList<QuizQuestionDto> questions,
        IReadOnlyDictionary<int, int> retrySpacingByVocabId)
    {
        if (questions == null || questions.Count <= 1)
            return questions ?? Array.Empty<QuizQuestionDto>();

        if (retrySpacingByVocabId == null || retrySpacingByVocabId.Count == 0)
            return ApplyStageInterleaving(questions);

        return InterleaveCore(
            questions,
            vocabId => retrySpacingByVocabId.TryGetValue(vocabId, out var spacing)
                ? Math.Max(1, spacing)
                : null);
    }

    private static IReadOnlyList<QuizQuestionDto> InterleaveCore(
        IReadOnlyList<QuizQuestionDto> questions,
        Func<int, int?> getSpacingForVocab)
    {
        var normal = new List<QuizQuestionDto>();
        var delayed = new List<(QuizQuestionDto Question, int Spacing, int Order)>();

        for (var i = 0; i < questions.Count; i++)
        {
            var q = questions[i];
            var spacing = getSpacingForVocab(q.VocabularyId);
            if (spacing.HasValue)
                delayed.Add((q, spacing.Value, i));
            else
                normal.Add(q);
        }

        if (delayed.Count == 0 || normal.Count == 0)
            return ApplyStageInterleaving(questions);

        var orderedNormal = ApplyStageInterleaving(normal);
        var delayedQueue = new Queue<(QuizQuestionDto Question, int Spacing)>(
            delayed
                .OrderBy(d => d.Spacing)
                .ThenBy(d => d.Order)
                .Select(d => (d.Question, d.Spacing)));

        var result = new List<QuizQuestionDto>(questions.Count);
        var normalIndex = 0;
        var normalsSinceLastDelayed = 0;

        while (normalIndex < orderedNormal.Count || delayedQueue.Count > 0)
        {
            if (delayedQueue.Count > 0 &&
                (normalsSinceLastDelayed >= delayedQueue.Peek().Spacing || normalIndex >= orderedNormal.Count))
            {
                result.Add(delayedQueue.Dequeue().Question);
                normalsSinceLastDelayed = 0;
                continue;
            }

            if (normalIndex < orderedNormal.Count)
            {
                result.Add(orderedNormal[normalIndex++]);
                normalsSinceLastDelayed++;
            }
        }

        return result;
    }

    /// <summary>
    /// Xáo trộn đan xen các câu hỏi có QuestionType/Phase khác nhau
    /// để tránh việc liên tiếp gặp nhiều câu cùng một dạng thức.
    /// </summary>
    public static IReadOnlyList<QuizQuestionDto> ApplyStageInterleaving(
        IReadOnlyList<QuizQuestionDto> questions)
    {
        if (questions.Count <= 2)
            return questions;

        // Gom nhóm theo (QuestionType, Variant) để đan xen cả các biến thể khác nhau
        var groups = questions
            .GroupBy(q => (q.QuestionType, q.Variant))
            .Select(g => new Queue<QuizQuestionDto>(g))
            .ToList();

        // Nếu tất cả cùng một loại, không cần interleave
        if (groups.Count <= 1)
            return questions;

        var result = new List<QuizQuestionDto>(questions.Count);

        // Round-robin lấy lần lượt từ từng nhóm
        while (result.Count < questions.Count)
        {
            foreach (var group in groups)
            {
                if (group.Count > 0)
                {
                    result.Add(group.Dequeue());
                }
            }
        }

        return result;
    }
}
