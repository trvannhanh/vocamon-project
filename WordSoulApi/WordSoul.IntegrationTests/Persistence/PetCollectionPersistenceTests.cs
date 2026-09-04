using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.IntegrationTests.Fixtures;
using WordSoul.Infrastructure.Persistence.Repositories;

namespace WordSoul.IntegrationTests.Persistence;

[Trait("Suite", "M06CrossFunctional")]
public class PetCollectionPersistenceTests
{
    [Fact]
    public async Task CollectionRevisionAndPreferences_PersistWithoutChangingActivePet()
    {
        await using var db = TestDbContextFactory.Create();
        var user = new User
        {
            Username = "collection_owner",
            Email = "collection@test.com",
            PasswordHash = "hash",
            Role = UserRole.User,
            IsActive = true
        };
        var firstPet = new Pet { Name = "First" };
        var secondPet = new Pet { Name = "Second" };
        db.AddRange(user, firstPet, secondPet);
        await db.SaveChangesAsync();
        db.UserOwnedPets.AddRange(
            new UserOwnedPet
            {
                UserId = user.Id,
                PetId = firstPet.Id,
                IsActive = true,
                IsFavorite = true,
                CollectionPosition = 1
            },
            new UserOwnedPet
            {
                UserId = user.Id,
                PetId = secondPet.Id,
                IsActive = false,
                CollectionPosition = 0
            });
        db.PetCollectionStates.Add(new PetCollectionState
        {
            UserId = user.Id,
            Revision = 3,
            UpdatedAtUtc = new DateTime(2026, 8, 30, 14, 0, 0, DateTimeKind.Utc)
        });

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var state = await db.PetCollectionStates.AsNoTracking().SingleAsync();
        var owned = await db.UserOwnedPets.AsNoTracking()
            .OrderBy(x => x.CollectionPosition).ToListAsync();
        state.Revision.Should().Be(3);
        owned.Select(x => x.PetId).Should().Equal(secondPet.Id, firstPet.Id);
        owned.Single(x => x.PetId == firstPet.Id).IsActive.Should().BeTrue();
        owned.Single(x => x.PetId == firstPet.Id).IsFavorite.Should().BeTrue();
    }

    [Fact]
    public async Task RepositoryCollectionRead_LoadsOwnedCatalogSnapshot()
    {
        await using var db = TestDbContextFactory.Create();
        var user = new User
        {
            Username = "collection_reader",
            Email = "collection-reader@test.com",
            PasswordHash = "hash",
            Role = UserRole.User,
            IsActive = true
        };
        var pet = new Pet { Name = "Catalog Pet" };
        db.AddRange(user, pet);
        await db.SaveChangesAsync();
        db.UserOwnedPets.Add(new UserOwnedPet { UserId = user.Id, PetId = pet.Id });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var repository = new UserOwnedPetRepository(db);
        var owned = (await repository.GetAllUserOwnedPetByUserIdAsync(user.Id)).Single();

        owned.Pet.Should().NotBeNull();
        owned.Pet!.Name.Should().Be("Catalog Pet");
    }
}
