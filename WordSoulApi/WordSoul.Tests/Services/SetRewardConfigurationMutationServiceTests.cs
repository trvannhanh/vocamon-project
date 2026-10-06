using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M02CrossFunctional")]
public sealed class SetRewardConfigurationMutationServiceTests
{
    [Fact]
    public async Task Add_PersistsDurableVersionAndAuditableOperation()
    {
        await using var db = CreateContext();
        await SeedAsync(db);
        var operationId = Guid.NewGuid();
        var service = new SetRewardConfigurationMutationService(db);

        var result = await service.AddAsync(10, 42, new SetRewardPetDto
        {
            PetId = 20,
            DropRate = 0.25,
            ConfirmHighImpactChange = true,
            OperationId = operationId,
            ExpectedConfigVersion = 0
        });

        result.Status.Should().Be(SetRewardMutationStatus.Success);
        result.ConfigVersion.Should().Be(1);
        db.SetRewardConfigurations.Should().ContainSingle(x =>
            x.VocabularySetId == 10 && x.Version == 1);
        db.SetRewardConfigurationMutations.Should().ContainSingle(x =>
            x.OperationId == operationId && x.ActorUserId == 42 &&
            x.Action == "ADD" && x.PreviousVersion == 0 && x.ResultVersion == 1 &&
            x.PreviousDropRate == null && x.ResultDropRate == 0.25 &&
            x.ConfirmHighImpactChange);
        db.SetRewardPets.Should().ContainSingle(x =>
            x.VocabularySetId == 10 && x.PetId == 20 && x.ConfigVersion == 1);
    }

    [Fact]
    public async Task SameOperationAndPayload_ReplaysWithoutSecondMutation()
    {
        await using var db = CreateContext();
        await SeedAsync(db);
        var request = AddRequest(Guid.NewGuid());
        var service = new SetRewardConfigurationMutationService(db);

        var first = await service.AddAsync(10, 42, request);
        var replay = await service.AddAsync(10, 42, request);

        first.ConfigVersion.Should().Be(1);
        replay.Status.Should().Be(SetRewardMutationStatus.Success);
        replay.Replayed.Should().BeTrue();
        replay.ConfigVersion.Should().Be(1);
        db.SetRewardConfigurationMutations.Should().ContainSingle();
        db.SetRewardPets.Should().ContainSingle();
    }

    [Fact]
    public async Task SameOperationWithDifferentPayload_ReturnsIdempotencyConflict()
    {
        await using var db = CreateContext();
        await SeedAsync(db);
        var operationId = Guid.NewGuid();
        var service = new SetRewardConfigurationMutationService(db);
        await service.AddAsync(10, 42, AddRequest(operationId));

        var conflict = await service.AddAsync(10, 42, new SetRewardPetDto
        {
            PetId = 20,
            DropRate = 0.5,
            ConfirmHighImpactChange = true,
            OperationId = operationId,
            ExpectedConfigVersion = 0
        });

        conflict.Status.Should().Be(SetRewardMutationStatus.IdempotencyConflict);
        db.SetRewardConfigurationMutations.Should().ContainSingle();
        db.SetRewardPets.Single().DropRate.Should().Be(0.25);
    }

    [Fact]
    public async Task StaleExpectedVersion_ReturnsConflictWithoutMutation()
    {
        await using var db = CreateContext();
        await SeedAsync(db);
        var service = new SetRewardConfigurationMutationService(db);
        await service.AddAsync(10, 42, AddRequest(Guid.NewGuid()));

        var stale = await service.UpdateAsync(10, 20, 42, new SetRewardPetDto
        {
            PetId = 20,
            DropRate = 0.3,
            ConfirmHighImpactChange = true,
            OperationId = Guid.NewGuid(),
            ExpectedConfigVersion = 0
        });

        stale.Status.Should().Be(SetRewardMutationStatus.VersionConflict);
        stale.ConfigVersion.Should().Be(1);
        db.SetRewardConfigurationMutations.Should().ContainSingle();
        db.SetRewardPets.Single().DropRate.Should().Be(0.25);
    }

    [Fact]
    public async Task RemovingLastEntry_KeepsVersionAndNextAddContinuesMonotonically()
    {
        await using var db = CreateContext();
        await SeedAsync(db);
        var service = new SetRewardConfigurationMutationService(db);
        await service.AddAsync(10, 42, AddRequest(Guid.NewGuid()));

        var removed = await service.RemoveAsync(10, 20, 42, new SetRewardPetMutationDto
        {
            OperationId = Guid.NewGuid(),
            ExpectedConfigVersion = 1,
            ConfirmHighImpactChange = true
        });
        var emptySnapshot = await service.GetAsync(10);
        var addedAgain = await service.AddAsync(10, 42, new SetRewardPetDto
        {
            PetId = 20,
            DropRate = 0.4,
            ConfirmHighImpactChange = true,
            OperationId = Guid.NewGuid(),
            ExpectedConfigVersion = 2
        });

        removed.ConfigVersion.Should().Be(2);
        emptySnapshot.ConfigVersion.Should().Be(2);
        emptySnapshot.Items.Should().BeEmpty();
        addedAgain.ConfigVersion.Should().Be(3);
        db.SetRewardConfigurations.Single().Version.Should().Be(3);
        db.SetRewardConfigurationMutations.Should().HaveCount(3);
        var audit = db.SetRewardConfigurationMutations.OrderBy(x => x.ResultVersion).ToList();
        audit[1].PreviousDropRate.Should().Be(0.25);
        audit[1].ResultDropRate.Should().BeNull();
        audit[2].PreviousDropRate.Should().BeNull();
        audit[2].ResultDropRate.Should().Be(0.4);
    }

    private static SetRewardPetDto AddRequest(Guid operationId) => new()
    {
        PetId = 20,
        DropRate = 0.25,
        ConfirmHighImpactChange = true,
        OperationId = operationId,
        ExpectedConfigVersion = 0
    };

    private static async Task SeedAsync(WordSoulDbContext db)
    {
        db.VocabularySets.Add(new VocabularySet { Id = 10, Title = "Set", IsActive = true });
        db.Pets.Add(new Pet { Id = 20, Name = "Pet", IsActive = true });
        await db.SaveChangesAsync();
    }

    private static WordSoulDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new WordSoulDbContext(options);
    }
}
