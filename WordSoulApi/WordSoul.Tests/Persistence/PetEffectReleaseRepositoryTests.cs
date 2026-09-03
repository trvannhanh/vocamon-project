using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Persistence.Repositories;

namespace WordSoul.Tests.Persistence;

public sealed class PetEffectReleaseRepositoryTests
{
    [Fact]
    public async Task EffectiveCandidate_SelectsLatestStartedRelease_NotFutureRelease()
    {
        await using var context = CreateContext();
        await context.Database.EnsureCreatedAsync();
        context.PetEffectCatalogReleases.AddRange(
            Release("PET-EFFECTS-1.1.0", new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc)),
            Release("PET-EFFECTS-1.2.0", new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc)));
        await context.SaveChangesAsync();
        var repository = new PetEffectRepository(context);

        var result = await repository.GetEffectiveCandidateAsync(
            new DateTime(2026, 9, 3, 0, 0, 0, DateTimeKind.Utc));

        result!.Version.Should().Be("PET-EFFECTS-1.1.0");
        result.Definitions.Should().ContainSingle();
    }

    [Fact]
    public async Task GetByVersion_IncludesImmutableDefinitions()
    {
        await using var context = CreateContext();
        await context.Database.EnsureCreatedAsync();
        var repository = new PetEffectRepository(context);

        var result = await repository.GetReleaseByVersionAsync("PET-EFFECTS-1.0.0", false);

        result.Should().NotBeNull();
        result!.Definitions.Should().HaveCount(4);
    }

    private static WordSoulDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new WordSoulDbContext(options);
    }

    private static PetEffectCatalogRelease Release(string version, DateTime effectiveFrom) => new()
    {
        Version = version,
        EffectiveFromUtc = effectiveFrom,
        CreatedAtUtc = effectiveFrom,
        Definitions = [new PetEffectDefinition
        {
            Code = "TEST_EFFECT",
            DisplayName = "Test effect",
            Description = "Repository selection test",
            ConsumerModule = "M03",
            Unit = "POINTS",
            MinimumValue = 0m,
            MaximumValue = 10m,
            ApplicationOrder = 100,
            MissingBehavior = "NO_EFFECT",
            CreatedAtUtc = effectiveFrom,
            UpdatedAtUtc = effectiveFrom
        }]
    };
}
