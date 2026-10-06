using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.IntegrationTests.Services;

[Trait("Suite", "M02CrossFunctional")]
public sealed class SetRewardConfigurationMutationServiceTests : IntegrationTestBase
{
    [Fact]
    public async Task TwoRelationalContexts_WithSameExpectedVersion_ProduceOneSuccessAndOneConflict()
    {
        var connectionString = $"Data Source=file:m02-reward-cas-{Guid.NewGuid():N}?mode=memory&cache=shared";
        await using var root = new SqliteConnection(connectionString);
        await root.OpenAsync();
        var setupOptions = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseSqlite(root)
            .Options;
        await using (var setup = new WordSoulDbContext(setupOptions))
        {
            await setup.Database.EnsureCreatedAsync();
            setup.VocabularySets.Add(new VocabularySet
            {
                Id = 401,
                Title = "Concurrent reward set",
                IsActive = true
            });
            setup.Pets.AddRange(
                new Pet { Id = 402, Name = "Pet A", IsActive = true },
                new Pet { Id = 403, Name = "Pet B", IsActive = true });
            await setup.SaveChangesAsync();
        }

        await using var connectionA = new SqliteConnection(connectionString);
        await using var connectionB = new SqliteConnection(connectionString);
        await connectionA.OpenAsync();
        await connectionB.OpenAsync();
        await using var contextA = new WordSoulDbContext(
            new DbContextOptionsBuilder<WordSoulDbContext>().UseSqlite(connectionA).Options);
        await using var contextB = new WordSoulDbContext(
            new DbContextOptionsBuilder<WordSoulDbContext>().UseSqlite(connectionB).Options);
        var serviceA = new SetRewardConfigurationMutationService(contextA);
        var serviceB = new SetRewardConfigurationMutationService(contextB);

        var results = await Task.WhenAll(
            serviceA.AddAsync(401, 99, AddRequest(402)),
            serviceB.AddAsync(401, 99, AddRequest(403)));

        results.Should().ContainSingle(x => x.Status == SetRewardMutationStatus.Success);
        results.Should().ContainSingle(x =>
            x.Status == SetRewardMutationStatus.VersionConflict && x.ConfigVersion == 1);

        await using var verificationConnection = new SqliteConnection(connectionString);
        await verificationConnection.OpenAsync();
        await using var verification = new WordSoulDbContext(
            new DbContextOptionsBuilder<WordSoulDbContext>()
                .UseSqlite(verificationConnection)
                .Options);
        (await verification.SetRewardConfigurations.SingleAsync()).Version.Should().Be(1);
        (await verification.SetRewardPets.CountAsync()).Should().Be(1);
        (await verification.SetRewardConfigurationMutations.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task RelationalMutation_PersistsVersionAuditAndReplayAcrossEmptyConfiguration()
    {
        _context.VocabularySets.Add(new VocabularySet
        {
            Id = 301,
            Title = "Relational reward set",
            IsActive = true
        });
        _context.Pets.Add(new Pet { Id = 302, Name = "Reward pet", IsActive = true });
        await _context.SaveChangesAsync();
        var service = new SetRewardConfigurationMutationService(_context);
        var addOperationId = Guid.NewGuid();
        var add = new SetRewardPetDto
        {
            PetId = 302,
            DropRate = 0.2,
            ConfirmHighImpactChange = true,
            OperationId = addOperationId,
            ExpectedConfigVersion = 0
        };

        var added = await service.AddAsync(301, 99, add);
        var replay = await service.AddAsync(301, 99, add);
        var removed = await service.RemoveAsync(301, 302, 99, new SetRewardPetMutationDto
        {
            OperationId = Guid.NewGuid(),
            ExpectedConfigVersion = 1,
            ConfirmHighImpactChange = true
        });
        _context.ChangeTracker.Clear();
        var snapshot = await service.GetAsync(301);

        added.ConfigVersion.Should().Be(1);
        replay.Replayed.Should().BeTrue();
        removed.ConfigVersion.Should().Be(2);
        snapshot.ConfigVersion.Should().Be(2);
        snapshot.Items.Should().BeEmpty();
        _context.SetRewardConfigurationMutations.Should().HaveCount(2);
        _context.SetRewardConfigurations.Single().Version.Should().Be(2);
    }

    private static SetRewardPetDto AddRequest(int petId) => new()
    {
        PetId = petId,
        DropRate = 0.2,
        ConfirmHighImpactChange = true,
        OperationId = Guid.NewGuid(),
        ExpectedConfigVersion = 0
    };
}
