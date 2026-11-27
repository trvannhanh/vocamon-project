using WordSoul.Domain.Entities;

namespace WordSoul.Application.Services;

public static class PetCatalogIntegrityPolicy
{
    public const string Version = "m06-pet-catalog-integrity-v1";

    public static PetCatalogIntegrityResult Evaluate(
        IReadOnlyCollection<Pet> currentCatalog,
        IReadOnlyCollection<Pet> proposedCatalog)
    {
        var issues = Validate(proposedCatalog);
        var impacts = issues.Any(i => i.Code == "DUPLICATE_CATALOG_ID")
            ? []
            : DescribeImpacts(currentCatalog, proposedCatalog);
        return new PetCatalogIntegrityResult(Version, issues, impacts);
    }

    /// <summary>
    /// Evaluates catalog integrity for a mutation while ignoring identical integrity issues that
    /// already existed on unmodified pets in <paramref name="currentCatalog"/>.
    /// </summary>
    public static PetCatalogIntegrityResult EvaluateMutation(
        IReadOnlyCollection<Pet> currentCatalog,
        IReadOnlyCollection<Pet> proposedCatalog,
        IReadOnlyCollection<int>? mutatedPetIds = null)
    {
        var proposedIssues = Validate(proposedCatalog);
        var impacts = proposedIssues.Any(i => i.Code == "DUPLICATE_CATALOG_ID")
            ? []
            : DescribeImpacts(currentCatalog, proposedCatalog);

        if (currentCatalog.Count == 0 || proposedIssues.Count == 0)
            return new PetCatalogIntegrityResult(Version, proposedIssues, impacts);

        var baselineIssues = Validate(currentCatalog).ToHashSet();
        var mutated = mutatedPetIds?.ToHashSet() ?? [];
        var introducedIssues = proposedIssues
            .Where(issue => mutated.Contains(issue.PetId) || !baselineIssues.Contains(issue))
            .ToList();

        return new PetCatalogIntegrityResult(Version, introducedIssues, impacts);
    }

    private static IReadOnlyList<PetCatalogIssue> Validate(IReadOnlyCollection<Pet> catalog)
    {
        var issues = new List<PetCatalogIssue>();
        var duplicateIds = catalog.GroupBy(p => p.Id).Where(g => g.Count() > 1).ToList();
        foreach (var duplicate in duplicateIds)
            issues.Add(new("DUPLICATE_CATALOG_ID", duplicate.Key, nameof(Pet.Id)));

        if (duplicateIds.Count > 0)
            return issues;

        var byId = catalog.ToDictionary(p => p.Id);
        foreach (var duplicate in catalog
                     .Where(p => !string.IsNullOrWhiteSpace(p.Name))
                     .GroupBy(p => NormalizeName(p.Name), StringComparer.Ordinal)
                     .Where(g => g.Count() > 1))
        {
            foreach (var pet in duplicate)
                issues.Add(new("DUPLICATE_CATALOG_NAME", pet.Id, nameof(Pet.Name)));
        }

        foreach (var pet in catalog)
        {
            if (string.IsNullOrWhiteSpace(pet.Name))
                issues.Add(new("CATALOG_NAME_REQUIRED", pet.Id, nameof(Pet.Name)));

            if (pet.SecondaryType == pet.Type)
                issues.Add(new("DUPLICATE_PET_TYPE", pet.Id, nameof(Pet.SecondaryType)));

            if (pet.RequiredLevel is <= 0)
                issues.Add(new("INVALID_REQUIRED_LEVEL", pet.Id, nameof(Pet.RequiredLevel)));

            ValidateBaseForm(pet, byId, issues);
            ValidateNextEvolution(pet, byId, issues);
        }

        DetectNextEvolutionCycles(byId, issues);
        return issues
            .Distinct()
            .OrderBy(i => i.PetId)
            .ThenBy(i => i.Code, StringComparer.Ordinal)
            .ToList();
    }

    private static void ValidateBaseForm(
        Pet pet,
        IReadOnlyDictionary<int, Pet> byId,
        ICollection<PetCatalogIssue> issues)
    {
        if (pet.BaseFormId is not int baseFormId)
            return;

        if (baseFormId == pet.Id)
        {
            issues.Add(new("SELF_BASE_FORM", pet.Id, nameof(Pet.BaseFormId)));
            return;
        }

        if (!byId.TryGetValue(baseFormId, out var baseForm))
        {
            issues.Add(new("MISSING_BASE_FORM", pet.Id, nameof(Pet.BaseFormId)));
            return;
        }

        if (baseForm.BaseFormId is not null)
            issues.Add(new("BASE_FORM_NOT_ROOT", pet.Id, nameof(Pet.BaseFormId)));

        if (pet.IsActive && !baseForm.IsActive)
            issues.Add(new("INACTIVE_BASE_FORM", pet.Id, nameof(Pet.BaseFormId)));
    }

    private static void ValidateNextEvolution(
        Pet pet,
        IReadOnlyDictionary<int, Pet> byId,
        ICollection<PetCatalogIssue> issues)
    {
        if (pet.NextEvolutionId is not int targetId)
            return;

        if (targetId == pet.Id)
        {
            issues.Add(new("SELF_EVOLUTION", pet.Id, nameof(Pet.NextEvolutionId)));
            return;
        }

        if (!byId.TryGetValue(targetId, out var target))
        {
            issues.Add(new("MISSING_EVOLUTION_TARGET", pet.Id, nameof(Pet.NextEvolutionId)));
            return;
        }

        if (pet.IsActive && !target.IsActive)
            issues.Add(new("INACTIVE_EVOLUTION_TARGET", pet.Id, nameof(Pet.NextEvolutionId)));

        var sourceRootId = pet.BaseFormId ?? pet.Id;
        var targetRootId = target.BaseFormId ?? target.Id;
        if (sourceRootId != targetRootId)
            issues.Add(new("EVOLUTION_FAMILY_MISMATCH", pet.Id, nameof(Pet.NextEvolutionId)));
    }

    private static void DetectNextEvolutionCycles(
        IReadOnlyDictionary<int, Pet> byId,
        ICollection<PetCatalogIssue> issues)
    {
        var state = new Dictionary<int, int>();

        foreach (var petId in byId.Keys)
            Visit(petId);

        void Visit(int petId)
        {
            if (state.GetValueOrDefault(petId) == 2)
                return;

            if (state.GetValueOrDefault(petId) == 1)
            {
                issues.Add(new("EVOLUTION_CYCLE", petId, nameof(Pet.NextEvolutionId)));
                return;
            }

            state[petId] = 1;
            if (byId[petId].NextEvolutionId is int nextId && byId.ContainsKey(nextId))
                Visit(nextId);
            state[petId] = 2;
        }
    }

    private static IReadOnlyList<PetCatalogImpact> DescribeImpacts(
        IReadOnlyCollection<Pet> currentCatalog,
        IReadOnlyCollection<Pet> proposedCatalog)
    {
        var current = currentCatalog.ToDictionary(p => p.Id);
        var proposed = proposedCatalog.ToDictionary(p => p.Id);
        var impacts = new List<PetCatalogImpact>();

        foreach (var pet in proposedCatalog)
        {
            if (!current.TryGetValue(pet.Id, out var before))
            {
                impacts.Add(new("CATALOG_ENTRY_ADDED", pet.Id));
                if (pet.BaseFormId is not null || pet.NextEvolutionId is not null)
                    impacts.Add(new("EVOLUTION_GRAPH_CHANGED", pet.Id));
                continue;
            }

            if (before.BaseFormId != pet.BaseFormId ||
                before.NextEvolutionId != pet.NextEvolutionId ||
                before.RequiredLevel != pet.RequiredLevel)
                impacts.Add(new("EVOLUTION_GRAPH_CHANGED", pet.Id));

            if (before.IsActive != pet.IsActive)
                impacts.Add(new("CATALOG_AVAILABILITY_CHANGED", pet.Id));

            if (before.Name != pet.Name || before.Description != pet.Description ||
                before.ImageUrl != pet.ImageUrl)
                impacts.Add(new("CATALOG_PRESENTATION_CHANGED", pet.Id));

            if (before.Rarity != pet.Rarity || before.Type != pet.Type ||
                before.SecondaryType != pet.SecondaryType)
                impacts.Add(new("CATALOG_BALANCE_CHANGED", pet.Id));
        }

        foreach (var removedId in current.Keys.Except(proposed.Keys))
            impacts.Add(new("CATALOG_ENTRY_REMOVED", removedId));

        return impacts
            .Distinct()
            .OrderBy(i => i.PetId)
            .ThenBy(i => i.Code, StringComparer.Ordinal)
            .ToList();
    }

    private static string NormalizeName(string name) =>
        string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .ToUpperInvariant();
}

public sealed record PetCatalogIssue(string Code, int PetId, string Field);

public sealed record PetCatalogImpact(string Code, int PetId);

public sealed record PetCatalogIntegrityResult(
    string PolicyVersion,
    IReadOnlyList<PetCatalogIssue> Issues,
    IReadOnlyList<PetCatalogImpact> Impacts)
{
    public bool IsValid => Issues.Count == 0;
}
