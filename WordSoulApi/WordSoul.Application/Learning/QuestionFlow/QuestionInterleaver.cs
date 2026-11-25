using WordSoul.Application.DTOs.QuizQuestion;

namespace WordSoul.Application.Learning.QuestionFlow;

/// <summary>
/// Academic question interleaver implementing Spacing and Interleaving effects:
/// 1. Expanding Retry: Recently failed questions (WrongWord/Forgotten) are delayed
///    by a configurable spacing (default 2) so active recall is reinforced.
/// 2. Stage Interleaving: Questions from diverse stages/types are alternated
///    to avoid consecutive same-format cognitive fatigue and enhance discrimination learning.
/// </summary>
public static class QuestionInterleaver
{
    public const int DefaultRetrySpacing = 2;

    public static IReadOnlyList<QuizQuestionDto> Interleave(
        IReadOnlyList<QuizQuestionDto> questions,
        IReadOnlySet<int> recentlyFailedVocabIds,
        int retrySpacing = DefaultRetrySpacing)
    {
        if (questions == null || questions.Count <= 1)
            return questions ?? Array.Empty<QuizQuestionDto>();

        // Tách câu hỏi thành 2 nhóm: normal và delayed (vừa bị sai gần đây)
        var normal = new List<QuizQuestionDto>();
        var delayed = new List<QuizQuestionDto>();

        foreach (var q in questions)
        {
            if (recentlyFailedVocabIds.Contains(q.VocabularyId))
                delayed.Add(q);
            else
                normal.Add(q);
        }

        // Nếu không có câu hỏi nào bị hoãn, hoặc toàn bộ đều bị hoãn
        if (delayed.Count == 0 || normal.Count == 0)
        {
            return ApplyStageInterleaving(questions);
        }

        // Áp dụng stage interleaving cho nhóm normal
        var orderedNormal = ApplyStageInterleaving(normal);

        // Chèn delayed questions vào sau mỗi `retrySpacing` câu hỏi normal
        var result = new List<QuizQuestionDto>(questions.Count);
        int normalIndex = 0;
        int delayedIndex = 0;

        while (normalIndex < orderedNormal.Count || delayedIndex < delayed.Count)
        {
            // Thêm một batch `retrySpacing` câu hỏi normal (nếu còn)
            int addedFromNormal = 0;
            while (normalIndex < orderedNormal.Count && addedFromNormal < retrySpacing)
            {
                result.Add(orderedNormal[normalIndex++]);
                addedFromNormal++;
            }

            // Chèn 1 câu hỏi delayed (nếu còn)
            if (delayedIndex < delayed.Count)
            {
                result.Add(delayed[delayedIndex++]);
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
