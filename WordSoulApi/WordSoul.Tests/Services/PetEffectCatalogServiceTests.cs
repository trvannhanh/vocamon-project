using FluentAssertions;
using Moq;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Tests.Services;

public sealed class PetEffectCatalogServiceTests
{
    [Fact]
    public async Task Create_NormalizesAndPersistsCompleteDefinition()
    {
        var (service, repository, unitOfWork) = CreateService([]);

        var result = await service.CreateAsync(Request(" xp_multiplier ", 100));

        result.Code.Should().Be("XP_MULTIPLIER");
        result.ConsumerModule.Should().Be("M03");
        repository.Verify(x => x.AddAsync(
            It.Is<PetEffectDefinition>(e => e.Code == "XP_MULTIPLIER" && e.MaximumValue == 1.4m),
            It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_DuplicateCode_DoesNotWrite()
    {
        var existing = Definition(1, "XP_MULTIPLIER", 100);
        var (service, repository, unitOfWork) = CreateService([existing]);

        var action = () => service.CreateAsync(Request("XP_MULTIPLIER", 200));

        var exception = await action.Should().ThrowAsync<PetEffectCatalogInvalidException>();
        exception.Which.IssueCodes.Should().Contain("DUPLICATE_EFFECT_CODE");
        repository.Verify(x => x.AddAsync(It.IsAny<PetEffectDefinition>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_DuplicateConsumerOrder_DoesNotWrite()
    {
        var existing = Definition(1, "XP_MULTIPLIER", 100);
        var (service, repository, _) = CreateService([existing]);

        var action = () => service.CreateAsync(Request("SECOND_EFFECT", 100));

        var exception = await action.Should().ThrowAsync<PetEffectCatalogInvalidException>();
        exception.Which.IssueCodes.Should().Contain("DUPLICATE_APPLICATION_ORDER");
        repository.Verify(x => x.AddAsync(It.IsAny<PetEffectDefinition>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetByCode_MissingDefinition_ThrowsNotFound()
    {
        var (service, _, _) = CreateService([]);

        var action = () => service.GetByCodeAsync("MISSING");

        await action.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task GetCatalog_CorruptPersistedDefinition_FailsClosed()
    {
        var corrupt = Definition(1, "XP_MULTIPLIER", 100);
        corrupt.ConsumerModule = "UNKNOWN";
        var (service, _, _) = CreateService([corrupt]);

        var action = () => service.GetCatalogAsync();

        var exception = await action.Should().ThrowAsync<PetEffectCatalogInvalidException>();
        exception.Which.IssueCodes.Should().Contain("INVALID_CONSUMER_MODULE");
    }

    private static (PetEffectCatalogService Service, Mock<IPetEffectRepository> Repository, Mock<IUnitOfWork> UnitOfWork)
        CreateService(IReadOnlyList<PetEffectDefinition> catalog)
    {
        var repository = new Mock<IPetEffectRepository>();
        repository.Setup(x => x.GetCatalogAsync(It.IsAny<CancellationToken>())).ReturnsAsync(catalog);
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.SetupGet(x => x.PetEffect).Returns(repository.Object);
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        return (new PetEffectCatalogService(unitOfWork.Object), repository, unitOfWork);
    }

    private static UpsertPetEffectDefinitionDto Request(string code, int order) => new()
    {
        Code = code,
        DisplayName = "XP multiplier",
        Description = "Bonus XP without changing academic correctness.",
        ConsumerModule = " m03 ",
        Unit = " multiplier ",
        MinimumValue = 1m,
        MaximumValue = 1.4m,
        ApplicationOrder = order,
        MissingBehavior = " use_baseline ",
        MissingValue = 1m
    };

    private static PetEffectDefinition Definition(int id, string code, int order) => new()
    {
        Id = id,
        Code = code,
        DisplayName = code,
        Description = "Existing effect",
        ConsumerModule = "M03",
        Unit = "MULTIPLIER",
        MinimumValue = 1m,
        MaximumValue = 1.4m,
        ApplicationOrder = order,
        MissingBehavior = "USE_BASELINE",
        MissingValue = 1m
    };
}
