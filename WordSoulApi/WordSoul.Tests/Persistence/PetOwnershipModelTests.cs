using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Tests.Persistence;

[Trait("Suite", "M06CrossFunctional")]
public sealed class PetOwnershipModelTests
{
    [Fact]
    public void Model_EnforcesUniqueOwnershipAndAcquisitionOperation()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new WordSoulDbContext(options);

        var ownership = context.Model.FindEntityType(typeof(UserOwnedPet))!;
        ownership.GetIndexes().Should().Contain(index => index.IsUnique &&
            index.Properties.Select(p => p.Name).SequenceEqual(
                new[] { nameof(UserOwnedPet.UserId), nameof(UserOwnedPet.PetId) }));

        var operation = context.Model.FindEntityType(typeof(PetAcquisitionOperation))!;
        operation.GetIndexes().Should().Contain(index => index.IsUnique &&
            index.Properties.Select(p => p.Name).SequenceEqual(
                new[] { nameof(PetAcquisitionOperation.SourceModule), nameof(PetAcquisitionOperation.ReferenceEventId) }));

        context.Model.FindEntityType(typeof(PetDuplicateClaim))!.GetIndexes()
            .Should().Contain(index => index.IsUnique &&
                index.Properties.Single().Name == nameof(PetDuplicateClaim.AcquisitionOperationId));
        context.Model.FindEntityType(typeof(PetDuplicateLedgerEntry))!.GetIndexes()
            .Should().Contain(index => index.IsUnique &&
                index.Properties.Single().Name == nameof(PetDuplicateLedgerEntry.ClaimId));
        context.Model.FindEntityType(typeof(PetDuplicateLedgerEntry))!.GetIndexes()
            .Should().Contain(index => index.IsUnique &&
                index.Properties.Single().Name == nameof(PetDuplicateLedgerEntry.ResolutionOperationId));
    }
}
