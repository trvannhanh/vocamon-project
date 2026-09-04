using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.IntegrationTests.Fixtures;

namespace WordSoul.IntegrationTests.Persistence;

[Trait("Suite", "M06CrossFunctional")]
public class ActivePetSelectionPersistenceTests
{
    [Fact]
    public async Task FilteredUniqueIndex_RejectsSecondActivePetForSameUser()
    {
        await using var db = TestDbContextFactory.Create();
        var user = new User
        {
            Username = "active_pet_owner",
            Email = "active-pet@test.com",
            PasswordHash = "hash",
            Role = UserRole.User,
            IsActive = true
        };
        var firstPet = new Pet { Name = "First" };
        var secondPet = new Pet { Name = "Second" };
        db.AddRange(user, firstPet, secondPet);
        await db.SaveChangesAsync();

        var first = new UserOwnedPet
        {
            UserId = user.Id,
            PetId = firstPet.Id,
            IsActive = true
        };
        var second = new UserOwnedPet
        {
            UserId = user.Id,
            PetId = secondPet.Id,
            IsActive = false
        };
        db.AddRange(first, second);
        await db.SaveChangesAsync();

        second.IsActive = true;
        var save = () => db.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task SelectionOperation_PersistsImmutableBeforeAndAfterSnapshot()
    {
        await using var db = TestDbContextFactory.Create();
        var operationId = Guid.NewGuid();
        db.PetActiveSelectionOperations.Add(new PetActiveSelectionOperation
        {
            Id = operationId,
            UserId = 7,
            UserOwnedPetId = 12,
            PetIdSnapshot = 22,
            PreviousUserOwnedPetId = 11,
            PreviousPetIdSnapshot = 21,
            Changed = true,
            RequestFingerprint = new string('A', 64),
            PolicyVersion = "M06-ACTIVE-PET-SELECTION-1.0",
            CompletedAtUtc = new DateTime(2026, 8, 30, 13, 10, 0, DateTimeKind.Utc)
        });

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var stored = await db.PetActiveSelectionOperations.AsNoTracking().SingleAsync();
        stored.Id.Should().Be(operationId);
        stored.UserOwnedPetId.Should().Be(12);
        stored.PreviousUserOwnedPetId.Should().Be(11);
        stored.PetIdSnapshot.Should().Be(22);
        stored.PreviousPetIdSnapshot.Should().Be(21);
        stored.Changed.Should().BeTrue();
        stored.PolicyVersion.Should().Be("M06-ACTIVE-PET-SELECTION-1.0");
    }
}
