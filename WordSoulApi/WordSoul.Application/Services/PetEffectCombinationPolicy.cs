using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Exceptions;
using WordSoul.Domain.Entities;

namespace WordSoul.Application.Services;

public static class PetEffectCombinationPolicy
{
    public const string ContractVersion = "M06-PET-EFFECT-COMBINATION-1.0";

    public static PetEffectCompositionDto Compose(
        IReadOnlyCollection<PetEffectDefinition> catalog,
        ComposePetEffectsRequestDto request)
    {
        var catalogIssues = PetEffectCatalogPolicy.Validate(catalog);
        if (catalogIssues.Count != 0) throw new PetEffectCatalogInvalidException(catalogIssues);

        var module = (request.ConsumerModule ?? string.Empty).Trim().ToUpperInvariant();
        var requiredCodes = (request.RequiredEffectCodes ?? [])
            .Select(NormalizeCode).ToList();
        var contributions = (request.Contributions ?? [])
            .Select(x => new NormalizedContribution(
                NormalizeCode(x.EffectCode), (x.SourceKey ?? string.Empty).Trim(), x.Value))
            .ToList();
        var targetCodes = requiredCodes.Concat(contributions.Select(x => x.EffectCode))
            .Distinct(StringComparer.Ordinal).ToList();
        var byCode = catalog.ToDictionary(x => x.Code, StringComparer.Ordinal);
        var issues = new HashSet<string>(StringComparer.Ordinal);

        if (!PetEffectCatalogPolicy.ConsumerModules.Contains(module))
            issues.Add("INVALID_CONSUMER_MODULE");
        if (requiredCodes.Count != requiredCodes.Distinct(StringComparer.Ordinal).Count())
            issues.Add("DUPLICATE_REQUIRED_EFFECT");
        foreach (var code in targetCodes)
        {
            if (!byCode.TryGetValue(code, out var definition))
                issues.Add("UNKNOWN_EFFECT_CODE");
            else if (definition.ConsumerModule != module)
                issues.Add("EFFECT_CONSUMER_MISMATCH");
        }

        foreach (var contribution in contributions)
        {
            if (contribution.SourceKey.Length is < 1 or > 120)
                issues.Add("INVALID_SOURCE_KEY");
            if (byCode.TryGetValue(contribution.EffectCode, out var definition) &&
                (contribution.Value < definition.MinimumValue || contribution.Value > definition.MaximumValue))
                issues.Add("CONTRIBUTION_OUT_OF_RANGE");
        }

        foreach (var duplicate in contributions.GroupBy(x => (x.EffectCode, x.SourceKey)))
        {
            if (duplicate.Select(x => x.Value).Distinct().Count() > 1)
                issues.Add("DUPLICATE_SOURCE_CONFLICT");
        }

        if (issues.Count != 0) throw new PetEffectCompositionInvalidException(issues);

        var results = new List<ComposedPetEffectDto>();
        foreach (var definition in targetCodes.Select(x => byCode[x])
                     .OrderBy(x => x.ApplicationOrder).ThenBy(x => x.Code, StringComparer.Ordinal))
        {
            var unique = contributions.Where(x => x.EffectCode == definition.Code)
                .GroupBy(x => x.SourceKey, StringComparer.Ordinal)
                .Select(x => x.First()).OrderBy(x => x.SourceKey, StringComparer.Ordinal).ToList();
            var rawValue = unique.Count == 0
                ? ResolveMissingValue(definition)
                : Aggregate(definition.Unit, unique.Select(x => x.Value));
            var value = Math.Clamp(rawValue, definition.MinimumValue, definition.MaximumValue);
            results.Add(new ComposedPetEffectDto
            {
                EffectCode = definition.Code,
                Unit = definition.Unit,
                Value = value,
                MinimumValue = definition.MinimumValue,
                MaximumValue = definition.MaximumValue,
                ApplicationOrder = definition.ApplicationOrder,
                MissingBehavior = definition.MissingBehavior,
                WasCapped = value != rawValue,
                SourceKeys = unique.Select(x => x.SourceKey).ToList()
            });
        }

        return new PetEffectCompositionDto
        {
            ContractVersion = ContractVersion,
            ConsumerModule = module,
            Effects = results
        };
    }

    private static decimal ResolveMissingValue(PetEffectDefinition definition) => definition.MissingBehavior switch
    {
        PetEffectCatalogPolicy.MissingNoEffect => NeutralValue(definition.Unit),
        PetEffectCatalogPolicy.MissingUseBaseline => definition.MissingValue!.Value,
        _ => throw new PetEffectCompositionInvalidException(["MISSING_REQUIRED_EFFECT"])
    };

    private static decimal Aggregate(string unit, IEnumerable<decimal> values) => unit == "MULTIPLIER"
        ? 1m + values.Sum(x => x - 1m)
        : values.Sum();

    internal static decimal NeutralValue(string unit) => unit == "MULTIPLIER" ? 1m : 0m;

    private static string NormalizeCode(string? value) => (value ?? string.Empty).Trim().ToUpperInvariant();

    private sealed record NormalizedContribution(string EffectCode, string SourceKey, decimal Value);
}
