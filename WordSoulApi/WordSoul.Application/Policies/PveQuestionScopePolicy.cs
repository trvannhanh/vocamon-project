using WordSoul.Application.DTOs.Battle;
using WordSoul.Application.Exceptions;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Policies;

public static class PveQuestionScopePolicy
{
    public const string Version = "M08-PVE-QUESTION-SCOPE-1.0";
    public const string Learned = "LEARNED_IN_ROOM_SCOPE";
    public const string UnlearnedFallback = "UNLEARNED_IN_ROOM_SCOPE";
    public const string FallbackPolicy = "LEARNED_FIRST_THEN_SAME_SCOPE_UNLEARNED_THEN_FAIL";

    public static bool IsDifficultyEligible(string? itemDifficultyCode, string? minimumDifficultyCode)
    {
        if (string.IsNullOrWhiteSpace(itemDifficultyCode) || string.IsNullOrWhiteSpace(minimumDifficultyCode))
            return false;

        if (Enum.TryParse<CEFRLevel>(itemDifficultyCode, ignoreCase: true, out var itemLevel) &&
            Enum.TryParse<CEFRLevel>(minimumDifficultyCode, ignoreCase: true, out var minLevel))
        {
            return itemLevel >= minLevel;
        }

        return string.Equals(itemDifficultyCode, minimumDifficultyCode, StringComparison.OrdinalIgnoreCase);
    }

    public static void EnsureValid(BattleQuestionSetDto set, int requiredCount)
    {
        var issues = new HashSet<string>(StringComparer.Ordinal);
        var scope = set.PveScope;
        if (scope is null || scope.PolicyVersion != Version)
            issues.Add("PVE_SCOPE_POLICY_MISSING");
        else
        {
            if (string.IsNullOrWhiteSpace(scope.ThemeCode) || string.IsNullOrWhiteSpace(scope.DifficultyCode))
                issues.Add("PVE_SCOPE_BOUNDARY_MISSING");
            if (scope.FallbackPolicyCode != FallbackPolicy)
                issues.Add("PVE_SCOPE_FALLBACK_UNSUPPORTED");
            if (scope.LearnedItemCount + scope.UnlearnedItemCount != set.Items.Count)
                issues.Add("PVE_SCOPE_EVIDENCE_MISMATCH");
            if (set.Items.Any(item => !IsDifficultyEligible(item.DifficultyCode, scope.DifficultyCode)))
                issues.Add("PVE_SCOPE_DIFFICULTY_MISMATCH");
        }

        if (set.Items.Count != requiredCount)
            issues.Add("PVE_SCOPE_INSUFFICIENT_CONTENT");
        if (set.Items.Any(item => item.SelectionSource is not (Learned or UnlearnedFallback)))
            issues.Add("PVE_SCOPE_SELECTION_SOURCE_INVALID");

        if (issues.Count != 0)
            throw new BattleQuestionSetInvalidException(issues);
    }
}
