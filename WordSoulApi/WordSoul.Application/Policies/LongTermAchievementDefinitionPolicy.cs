using System.Text.RegularExpressions;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Policies;

public static partial class LongTermAchievementDefinitionPolicy
{
    public const string Version = "M07-LONG-TERM-ACHIEVEMENT-MODEL-1.0";

    private static readonly IReadOnlyDictionary<ConditionType, (AchievementProgressUnit Unit, string Source)> Rules =
        new Dictionary<ConditionType, (AchievementProgressUnit, string)>
        {
            [ConditionType.MasterWords] = (AchievementProgressUnit.LearnedVocabularySense, "M04.VocabularySenseFirstLearnedV1"),
            [ConditionType.DailyStreak] = (AchievementProgressUnit.ConsecutiveStudyDay, "M07.StudyDayMaintainedV1"),
            [ConditionType.CompletedSet] = (AchievementProgressUnit.CompletedLearningSet, "M03.LearningSetCompletedV1"),
            [ConditionType.CatchedPets] = (AchievementProgressUnit.AcquiredPet, "M06.PetAcquiredV1"),
            [ConditionType.GymDefeated] = (AchievementProgressUnit.DefeatedGym, "M08.GymFirstDefeatedV1"),
            [ConditionType.PronunciationMastered] = (AchievementProgressUnit.QualifiedPronunciation, "M05.PronunciationResultReleasedV1")
        };

    public static bool TryGetRule(
        ConditionType conditionType,
        out AchievementProgressUnit progressUnit,
        out string sourceEventType)
    {
        if (Rules.TryGetValue(conditionType, out var rule))
        {
            progressUnit = rule.Unit;
            sourceEventType = rule.Source;
            return true;
        }
        progressUnit = default;
        sourceEventType = string.Empty;
        return false;
    }

    public static void Validate(Achievement achievement)
    {
        if (string.IsNullOrWhiteSpace(achievement.LearningValue))
            throw new InvalidOperationException("Achievement learning value is required.");
        if (achievement.LearningValue.Length > 300)
            throw new InvalidOperationException("Achievement learning value exceeds 300 characters.");
        if (string.IsNullOrWhiteSpace(achievement.TierGroupCode) || achievement.TierOrder < 1)
            throw new InvalidOperationException("A long-term achievement requires an ordered tier group.");
        if (achievement.ConditionValue <= 0)
            throw new InvalidOperationException("Achievement threshold must be positive.");
        if (!Rules.TryGetValue(achievement.ConditionType, out var rule) ||
            achievement.ProgressUnit != rule.Unit ||
            !string.Equals(achievement.SourceEventType, rule.Source, StringComparison.Ordinal))
            throw new InvalidOperationException("Achievement source and progress unit do not match its condition type.");
        if (achievement.EffectiveFromUtc is null || achievement.EffectiveFromUtc.Value.Kind != DateTimeKind.Utc)
            throw new InvalidOperationException("Achievement effective start must be UTC.");
        if (achievement.EffectiveUntilUtc is { Kind: not DateTimeKind.Utc })
            throw new InvalidOperationException("Achievement effective end must be UTC.");
        if (achievement.EffectiveUntilUtc <= achievement.EffectiveFromUtc)
            throw new InvalidOperationException("Achievement effective end must be after its start.");
        if (string.IsNullOrWhiteSpace(achievement.RewardPackageCode) ||
            !SafeCode().IsMatch(achievement.RewardPackageCode))
            throw new InvalidOperationException("Achievement reward package code is invalid.");
        if (achievement.RewardXp != 0 || achievement.RewardItemId is not null)
            throw new InvalidOperationException("Long-term achievements must not embed legacy reward amounts.");
        if (string.IsNullOrWhiteSpace(achievement.DefinitionVersion) ||
            !SafeVersion().IsMatch(achievement.DefinitionVersion))
            throw new InvalidOperationException("Achievement definition version is invalid.");
        SeasonalAchievementPolicy.Validate(achievement);
    }

    [GeneratedRegex("^[A-Z][A-Z0-9_:-]{2,99}$", RegexOptions.CultureInvariant)]
    private static partial Regex SafeCode();

    [GeneratedRegex("^[0-9]+\\.[0-9]+(?:\\.[0-9]+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex SafeVersion();
}
