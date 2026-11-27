using FluentAssertions;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Tests.Services;

public class PetCatalogIntegrityPolicyTests
{
    [Fact]
    public void Evaluate_ValidLinearFamily_HasNoIssues()
    {
        var catalog = ValidFamily();

        var result = PetCatalogIntegrityPolicy.Evaluate(catalog, catalog);

        result.IsValid.Should().BeTrue();
        result.PolicyVersion.Should().Be(PetCatalogIntegrityPolicy.Version);
    }

    [Fact]
    public void Evaluate_NormalizedDuplicateName_ReportsEveryConflictingEntry()
    {
        var catalog = new[] { Pet(1, "Fire Fox"), Pet(2, "  fire   fox ") };

        var result = PetCatalogIntegrityPolicy.Evaluate([], catalog);

        result.Issues.Where(i => i.Code == "DUPLICATE_CATALOG_NAME")
            .Select(i => i.PetId).Should().BeEquivalentTo([1, 2]);
    }

    [Fact]
    public void Evaluate_MissingTarget_ReportsConflict()
    {
        var catalog = new[] { Pet(1, "Root", next: 99) };

        var result = PetCatalogIntegrityPolicy.Evaluate([], catalog);

        result.Issues.Should().ContainSingle(i => i.Code == "MISSING_EVOLUTION_TARGET");
    }

    [Fact]
    public void Evaluate_InactiveTargetOfActivePet_ReportsConflict()
    {
        var catalog = new[]
        {
            Pet(1, "Root", next: 2),
            Pet(2, "Target", baseForm: 1, active: false)
        };

        var result = PetCatalogIntegrityPolicy.Evaluate([], catalog);

        result.Issues.Should().ContainSingle(i => i.Code == "INACTIVE_EVOLUTION_TARGET");
    }

    [Fact]
    public void Evaluate_CyclicNextEvolution_ReportsCycle()
    {
        var catalog = new[]
        {
            Pet(1, "Root", next: 2),
            Pet(2, "Target", baseForm: 1, next: 1)
        };

        var result = PetCatalogIntegrityPolicy.Evaluate([], catalog);

        result.Issues.Should().Contain(i => i.Code == "EVOLUTION_CYCLE");
    }

    [Fact]
    public void Evaluate_TargetOutsideFamily_ReportsConflict()
    {
        var catalog = new[]
        {
            Pet(1, "Root A", next: 2),
            Pet(2, "Root B")
        };

        var result = PetCatalogIntegrityPolicy.Evaluate([], catalog);

        result.Issues.Should().ContainSingle(i => i.Code == "EVOLUTION_FAMILY_MISMATCH");
    }

    [Fact]
    public void Evaluate_ChangedRelationshipAndAvailability_DescribesImpacts()
    {
        var before = new[] { Pet(1, "Root"), Pet(2, "Target", baseForm: 1) };
        var proposed = new[] { Pet(1, "Root", next: 2, active: false), Pet(2, "Target", baseForm: 1) };

        var result = PetCatalogIntegrityPolicy.Evaluate(before, proposed);

        result.Impacts.Where(i => i.PetId == 1).Select(i => i.Code).Should().BeEquivalentTo(
            ["EVOLUTION_GRAPH_CHANGED", "CATALOG_AVAILABILITY_CHANGED"]);
    }

    [Fact]
    public void EvaluateMutation_LegacyBrokenUnmodifiedPets_DoesNotBlockAddingValidFamily()
    {
        var existing = new[]
        {
            Pet(1, "LegacyRoot", next: 2),
            Pet(2, "LegacyMid", baseForm: null, next: 3), // pre-existing EVOLUTION_FAMILY_MISMATCH on 1 & 2
            Pet(3, "LegacyOrphan", baseForm: 99) // pre-existing MISSING_BASE_FORM on 3
        };
        var newRoot = Pet(-1, "Emberkit", next: -2);
        var newMid = Pet(-2, "Emberlynx", baseForm: -1);

        var result = PetCatalogIntegrityPolicy.EvaluateMutation(
            existing,
            [.. existing, newRoot, newMid],
            [-1, -2]);

        result.IsValid.Should().BeTrue();
        result.Issues.Should().BeEmpty();
    }

    [Fact]
    public void EvaluateMutation_BrokenMutatedPet_StillReportsIssue()
    {
        var existing = new[]
        {
            Pet(1, "LegacyOrphan", baseForm: 99),
            Pet(2, "OtherOrphan", baseForm: 88)
        };
        var editedFirst = Pet(1, "LegacyOrphan", baseForm: 77);

        var result = PetCatalogIntegrityPolicy.EvaluateMutation(
            existing,
            [editedFirst, existing[1]],
            [1]);

        result.IsValid.Should().BeFalse();
        result.Issues.Should().ContainSingle(i => i.PetId == 1 && i.Code == "MISSING_BASE_FORM");
    }

    private static List<Pet> ValidFamily() =>
    [
        Pet(1, "Seed", next: 2, requiredLevel: 10),
        Pet(2, "Bloom", baseForm: 1, next: 3, requiredLevel: 20),
        Pet(3, "Crown", baseForm: 1)
    ];

    private static Pet Pet(
        int id,
        string name,
        int? baseForm = null,
        int? next = null,
        int? requiredLevel = null,
        bool active = true) => new()
    {
        Id = id,
        Name = name,
        BaseFormId = baseForm,
        NextEvolutionId = next,
        RequiredLevel = requiredLevel,
        IsActive = active
    };
}
