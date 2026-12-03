using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Tests.Persistence;

public class PetImageModelTests
{
    [Fact]
    public void Model_EnforcesOneActiveImageAndUniqueVersionPerPetSlot()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new WordSoulDbContext(options);
        var entity = context.Model.FindEntityType(typeof(PetImageAsset));

        entity.Should().NotBeNull();
        var indexes = entity!.GetIndexes().ToList();
        indexes.Should().Contain(index => index.IsUnique &&
            index.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(PetImageAsset.PetId), nameof(PetImageAsset.Slot), nameof(PetImageAsset.Version) }));
        indexes.Should().Contain(index => index.IsUnique &&
            index.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(PetImageAsset.PetId), nameof(PetImageAsset.Slot) }) &&
            index.GetFilter() == "[Status] = 'ACTIVE'");
    }
}
