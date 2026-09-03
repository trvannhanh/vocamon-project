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
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(PetEffectDefinition.Code) }));
        indexes.Should().Contain(x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(new[] {
                nameof(PetEffectDefinition.ConsumerModule), nameof(PetEffectDefinition.ApplicationOrder) }));
    }

    [Fact]
    public void Model_SeedsEveryLegacyBuffDimensionWithExplicitSemantics()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new WordSoulDbContext(options);
        context.Database.EnsureCreated();
        var seed = context.PetEffectDefinitions.AsNoTracking().ToList();

        seed.Should().HaveCount(4);
        seed.Should().OnlyContain(x =>
            !string.IsNullOrWhiteSpace(x.ConsumerModule) &&
            !string.IsNullOrWhiteSpace(x.Unit) &&
            x.MaximumValue >= x.MinimumValue &&
            x.ApplicationOrder > 0 &&
            !string.IsNullOrWhiteSpace(x.MissingBehavior));
    }
}
