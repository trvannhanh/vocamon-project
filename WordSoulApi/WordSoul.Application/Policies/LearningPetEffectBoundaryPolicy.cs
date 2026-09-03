using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Exceptions;
using WordSoul.Domain.Entities;

namespace WordSoul.Application.Policies;

public static class LearningPetEffectBoundaryPolicy
{
    public const string ContractVersion = "M06-LEARNING-PET-EFFECT-BOUNDARY-1.0";
    public const string RewardCategory = "REWARD";
    public const string AssistanceCategory = "ASSISTANCE";
    public const string RewardProtectionCategory = "REWARD_PROTECTION";

    private static readonly IReadOnlyDictionary<string, Boundary> Boundaries =
        new Dictionary<string, Boundary>(StringComparer.Ordinal)
        {
            [PetContextSnapshotPolicy.LearningXpMultiplier] = new(
                "MULTIPLIER", 1m, 1.4m, 100, "USE_BASELINE", 1m, RewardCategory),
            [PetContextSnapshotPolicy.CatchRateBonus] = new(
                "RATIO_DELTA", 0m, 0.2m, 200, "NO_EFFECT", null, RewardCategory),
            [PetContextSnapshotPolicy.SessionHintShield] = new(
                "COUNT", 0m, 1m, 300, "NO_EFFECT", null, AssistanceCategory),
            [PetContextSnapshotPolicy.WrongAnswerPenaltyShield] = new(
                "COUNT", 0m, 1m, 400, "NO_EFFECT", null, RewardProtectionCategory)
        };

    public static IReadOnlySet<string> AllowedEffectCodes { get; } =
        Boundaries.Keys.ToHashSet(StringComparer.Ordinal);

    public static IReadOnlyList<string> ValidateCatalog(
        IReadOnlyCollection<PetEffectDefinition> catalog)
    {
        var issues = new HashSet<string>(StringComparer.Ordinal);
        foreach (var effect in catalog.Where(x => x.ConsumerModule == "M03"))
        {
            if (!Boundaries.TryGetValue(effect.Code, out var boundary))
            {
                issues.Add("ACADEMIC_EFFECT_NOT_ALLOWED");
                continue;
            }

            if (effect.Unit != boundary.Unit ||
                effect.MinimumValue != boundary.MinimumValue ||
                effect.MaximumValue != boundary.MaximumValue ||
                effect.ApplicationOrder != boundary.ApplicationOrder ||
                effect.MissingBehavior != boundary.MissingBehavior ||
                effect.MissingValue != boundary.MissingValue)
            {
                issues.Add("ACADEMIC_EFFECT_BOUNDARY_MISMATCH");
            }
        }

        return issues.Order().ToList();
    }

    public static void EnsureCompositionAllowed(PetEffectCompositionDto composition)
    {
        var issues = new HashSet<string>(StringComparer.Ordinal);
        if (composition.ConsumerModule != "M03")
            issues.Add("ACADEMIC_EFFECT_CONSUMER_MISMATCH");

        foreach (var effect in composition.Effects)
        {
            if (!Boundaries.TryGetValue(effect.EffectCode, out var boundary))
            {
                issues.Add("ACADEMIC_EFFECT_NOT_ALLOWED");
                continue;
            }

            if (effect.Unit != boundary.Unit ||
                effect.MinimumValue != boundary.MinimumValue ||
                effect.MaximumValue != boundary.MaximumValue ||
                effect.ApplicationOrder != boundary.ApplicationOrder ||
                effect.Value < boundary.MinimumValue ||
                effect.Value > boundary.MaximumValue)
            {
                issues.Add("ACADEMIC_EFFECT_BOUNDARY_MISMATCH");
            }
        }

        if (issues.Count != 0)
            throw new PetEffectCompositionInvalidException(issues);
    }

    public static string CategoryFor(string effectCode) =>
        Boundaries.TryGetValue(effectCode, out var boundary)
            ? boundary.Category
            : throw new PetEffectCompositionInvalidException(["ACADEMIC_EFFECT_NOT_ALLOWED"]);

    private sealed record Boundary(
        string Unit,
        decimal MinimumValue,
        decimal MaximumValue,
        int ApplicationOrder,
        string MissingBehavior,
        decimal? MissingValue,
        string Category);
}
