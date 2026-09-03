using System.Text.RegularExpressions;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;

namespace WordSoul.Application.Services;

public static partial class PetEffectCatalogPolicy
{
    public const string ContractVersion = "M06-PET-EFFECT-CATALOG-1.0";
    public const string MissingNoEffect = "NO_EFFECT";
    public const string MissingUseBaseline = "USE_BASELINE";
    public const string MissingFailClosed = "FAIL_CLOSED";

    public static readonly IReadOnlySet<string> ConsumerModules =
        new HashSet<string>(Enumerable.Range(1, 12).Select(x => $"M{x:00}"), StringComparer.Ordinal);

    public static readonly IReadOnlySet<string> Units =
        new HashSet<string>(["MULTIPLIER", "RATIO_DELTA", "PERCENTAGE_POINTS", "POINTS", "COUNT", "SECONDS"], StringComparer.Ordinal);

    public static IReadOnlyList<string> Validate(IReadOnlyCollection<PetEffectDefinition> catalog)
    {
        var issues = new HashSet<string>(StringComparer.Ordinal);
        foreach (var effect in catalog)
        {
            if (!CodePattern().IsMatch(effect.Code)) issues.Add("INVALID_EFFECT_CODE");
            if (string.IsNullOrWhiteSpace(effect.DisplayName) || effect.DisplayName.Length > 100)
                issues.Add("INVALID_DISPLAY_NAME");
            if (effect.Description.Length > 500) issues.Add("DESCRIPTION_TOO_LONG");
            if (!ConsumerModules.Contains(effect.ConsumerModule)) issues.Add("INVALID_CONSUMER_MODULE");
            if (!Units.Contains(effect.Unit)) issues.Add("INVALID_UNIT");
            if (effect.MinimumValue > effect.MaximumValue) issues.Add("INVALID_VALUE_CAP");
            if (effect.ApplicationOrder is < 1 or > 10_000) issues.Add("INVALID_APPLICATION_ORDER");

            var validMissing = effect.MissingBehavior is MissingNoEffect or MissingUseBaseline or MissingFailClosed;
            if (!validMissing) issues.Add("INVALID_MISSING_BEHAVIOR");
            if (effect.MissingBehavior == MissingUseBaseline &&
                (effect.MissingValue is null || effect.MissingValue < effect.MinimumValue || effect.MissingValue > effect.MaximumValue))
                issues.Add("INVALID_MISSING_BASELINE");
            if (effect.MissingBehavior != MissingUseBaseline && effect.MissingValue is not null)
                issues.Add("UNEXPECTED_MISSING_VALUE");
            if (effect.MissingBehavior == MissingNoEffect &&
                (PetEffectCombinationPolicy.NeutralValue(effect.Unit) < effect.MinimumValue ||
                 PetEffectCombinationPolicy.NeutralValue(effect.Unit) > effect.MaximumValue))
                issues.Add("INVALID_NO_EFFECT_NEUTRAL");
        }

        if (catalog.GroupBy(x => x.Code, StringComparer.Ordinal).Any(x => x.Count() > 1))
            issues.Add("DUPLICATE_EFFECT_CODE");
        if (catalog.GroupBy(x => (x.ConsumerModule, x.ApplicationOrder)).Any(x => x.Count() > 1))
            issues.Add("DUPLICATE_APPLICATION_ORDER");
        issues.UnionWith(LearningPetEffectBoundaryPolicy.ValidateCatalog(catalog));
        issues.UnionWith(BattlePetEffectBoundaryPolicy.ValidateCatalog(catalog));
        return issues.Order().ToList();
    }

    public static void Normalize(PetEffectDefinition effect)
    {
        effect.Code = effect.Code.Trim().ToUpperInvariant();
        effect.DisplayName = effect.DisplayName.Trim();
        effect.Description = effect.Description.Trim();
        effect.ConsumerModule = effect.ConsumerModule.Trim().ToUpperInvariant();
        effect.Unit = effect.Unit.Trim().ToUpperInvariant();
        effect.MissingBehavior = effect.MissingBehavior.Trim().ToUpperInvariant();
    }

    [GeneratedRegex("^[A-Z][A-Z0-9_]{2,49}$", RegexOptions.CultureInvariant)]
    private static partial Regex CodePattern();
}
