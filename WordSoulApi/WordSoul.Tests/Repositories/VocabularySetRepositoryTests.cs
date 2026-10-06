using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Persistence.Repositories;

namespace WordSoul.Tests.Repositories;

[Trait("Suite", "M02CrossFunctional")]
public sealed class VocabularySetRepositoryTests
{
    [Fact]
    public async Task Discovery_ExcludesRecalledPublicSetForAnonymousAndNonOwner()
    {
        await using var db = CreateDb();
        db.VocabularySets.AddRange(
            Set(1, "Active", isActive: true),
            Set(2, "Recalled", isActive: false));
        await db.SaveChangesAsync();
        var repository = new VocabularySetRepository(db);

        var anonymous = await repository.GetAllVocabularySetsAsync(
            null, null, null, null, null, null, 1, 20);
        var nonOwner = await repository.GetAllVocabularySetsAsync(
            null, null, null, null, null, 7, 1, 20);

        anonymous.Select(x => x.Id).Should().Equal(1);
        nonOwner.Select(x => x.Id).Should().Equal(1);
    }

    [Fact]
    public async Task Library_KeepsRecalledSetVisibleToExistingOwnerWithInactiveStatus()
    {
        await using var db = CreateDb();
        var recalled = Set(2, "Recalled", isActive: false);
        recalled.UserVocabularySets.Add(new UserVocabularySet
        {
            UserId = 7,
            VocabularySetId = 2,
            IsActive = true,
            TotalCompletedSession = 5,
            IsCompleted = true
        });
        db.VocabularySets.Add(recalled);
        await db.SaveChangesAsync();
        var repository = new VocabularySetRepository(db);

        var owned = await repository.GetAllVocabularySetsAsync(
            null, null, null, null, true, 7, 1, 20);
        var discovery = await repository.GetAllVocabularySetsAsync(
            null, null, null, null, false, 7, 1, 20);

        owned.Should().ContainSingle();
        owned[0].Id.Should().Be(2);
        owned[0].IsActive.Should().BeFalse();
        owned[0].UserVocabularySets.Single().TotalCompletedSession.Should().Be(5);
        discovery.Should().BeEmpty();
    }

    private static WordSoulDbContext CreateDb() => new(
        new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase($"m02-set-discovery-{Guid.NewGuid():N}")
            .Options);

    private static VocabularySet Set(int id, string title, bool isActive) => new()
    {
        Id = id,
        Title = title,
        IsActive = isActive,
        IsPublic = true
    };
}
