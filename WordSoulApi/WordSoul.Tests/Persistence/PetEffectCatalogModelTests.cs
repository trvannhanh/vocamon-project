using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Tests.Persistence;

public sealed class PetEffectCatalogModelTests
{
    [Fact]
    public void Model_EnforcesStableCodeAndConsumerOrder()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new WordSoulDbContext(options);
        var entity = context.Model.FindEntityType(typeof(PetEffectDefinition));

        entity.Should().NotBeNull();
        var indexes = entity!.GetIndexes().ToList();
        indexes.Should().Contain(x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(new[] {
                nameof(PetEffectDefinition.CatalogReleaseId), nameof(PetEffectDefinition.Code) }));
        indexes.Should().Contain(x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(new[] {
                nameof(PetEffectDefinition.CatalogReleaseId), nameof(PetEffectDefinition.ConsumerModule),
                nameof(PetEffectDefinition.ApplicationOrder) }));

        var release = context.Model.FindEntityType(typeof(PetEffectCatalogRelease));
        release.Should().NotBeNull();
        release!.GetIndexes().Should().Contain(x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(PetEffectCatalogRelease.Version) }));
        release.FindProperty(nameof(PetEffectCatalogRelease.BalanceSimulationFingerprint))!
            .GetMaxLength().Should().Be(64);
        release.FindProperty(nameof(PetEffectCatalogRelease.ApprovalNote))!
            .GetMaxLength().Should().Be(500);
    }

    [Fact]
    public void Model_SeedsEveryLegacyBuffDimensionWithExplicitSemantics()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new WordSoulDbContext(options);
        context.Database.EnsureCreated();
        var seed = context.PetEffectDefinitions.AsNoTracking().ToList();
        var release = context.PetEffectCatalogReleases.AsNoTracking().Single();

        seed.Should().HaveCount(4);
        release.Version.Should().Be("PET-EFFECTS-1.0.0");
        seed.Should().OnlyContain(x => x.CatalogReleaseId == release.Id);
        seed.Should().OnlyContain(x =>
            !string.IsNullOrWhiteSpace(x.ConsumerModule) &&
            !string.IsNullOrWhiteSpace(x.Unit) &&
            x.MaximumValue >= x.MinimumValue &&
            x.ApplicationOrder > 0 &&
            !string.IsNullOrWhiteSpace(x.MissingBehavior));
    }
}
