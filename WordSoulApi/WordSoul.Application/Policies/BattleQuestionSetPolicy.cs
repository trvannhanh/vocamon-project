using WordSoul.Application.DTOs.Battle;
using WordSoul.Application.Exceptions;

namespace WordSoul.Application.Policies;

public static class BattleQuestionSetPolicy
{
    public const string ContractVersion = "M08-BATTLE-QUESTION-SET-1.0";
    public const string GradingPolicyVersion = "M03-TEXT-ANSWER-NORMALIZATION-1.0";
    public const string MultipleChoice = "MULTIPLE_CHOICE";
    public const string ShortText = "SHORT_TEXT";

    public static void EnsureValid(BattleQuestionSetDto questionSet, int requiredCount)
    {
        ArgumentNullException.ThrowIfNull(questionSet);
        var issues = new HashSet<string>(StringComparer.Ordinal);
        if (questionSet.ContractVersion != ContractVersion)
            issues.Add("QUESTION_SET_CONTRACT_UNSUPPORTED");
        if (questionSet.GradingPolicyVersion != GradingPolicyVersion)
            issues.Add("QUESTION_SET_GRADING_POLICY_MISSING");
        if (string.IsNullOrWhiteSpace(questionSet.ContentVersion))
            issues.Add("QUESTION_SET_VERSION_MISSING");
        if (questionSet.Items.Count != requiredCount)
            issues.Add("QUESTION_SET_COUNT_MISMATCH");
        if (questionSet.Items.Select(item => item.VocabularyId).Distinct().Count() != questionSet.Items.Count)
            issues.Add("QUESTION_SET_DUPLICATE_ITEM");

        foreach (var item in questionSet.Items)
        {
            if (item.VocabularyId <= 0 || !item.IsPublished)
                issues.Add("QUESTION_ITEM_NOT_ELIGIBLE");
            if (string.IsNullOrWhiteSpace(item.Word) || string.IsNullOrWhiteSpace(item.CorrectAnswer))
                issues.Add("QUESTION_ITEM_ANSWER_MISSING");
            if (string.IsNullOrWhiteSpace(item.DifficultyCode))
                issues.Add("QUESTION_ITEM_DIFFICULTY_MISSING");
            if (string.IsNullOrWhiteSpace(item.ContentRevision))
                issues.Add("QUESTION_ITEM_VERSION_MISSING");
            if (item.QuestionType is not (MultipleChoice or ShortText))
                issues.Add("QUESTION_TYPE_NOT_ALLOWED");
        }

        if (questionSet.Items.Select(item => item.CorrectAnswer.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase).Count() != questionSet.Items.Count)
            issues.Add("QUESTION_SET_AMBIGUOUS_ANSWERS");

        if (issues.Count != 0)
            throw new BattleQuestionSetInvalidException(issues);
    }
}
