using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Tests.Services;

public class PetServiceTests
{
    [Fact]
    public async Task UpdatePet_CycleRejected_DoesNotMutateOrSave()
    {
        var root = Pet(1, "Root", next: 2);
        var target = Pet(2, "Target", baseForm: 1);
        var (service, uow, repo) = CreateService([root, target]);
        repo.Setup(r => r.GetPetByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(target);
        var dto = Update(target, next: 1);

        var act = () => service.UpdatePetAsync(2, dto, null);

        var error = await act.Should().ThrowAsync<PetCatalogConflictException>();
        error.Which.Code.Should().Be(ErrorCodes.PetCatalogConflict);
        error.Which.IssueCodes.Should().Contain("EVOLUTION_CYCLE");
        target.NextEvolutionId.Should().BeNull();
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdatePet_ValidChange_PreservesCreatedAtAndReturnsImpacts()
    {
        var createdAt = new DateTime(2025, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var root = Pet(1, "Root");
        root.CreatedAt = createdAt;
        var target = Pet(2, "Target", baseForm: 1);
        var (service, uow, repo) = CreateService([root, target]);
        repo.Setup(r => r.GetPetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(root);
        var dto = Update(root, next: 2);
        dto.CreatedAt = DateTime.UtcNow.AddYears(10);

        var result = await service.UpdatePetAsync(1, dto, null);

        result.CreatedAt.Should().Be(createdAt);
        result.CatalogPolicyVersion.Should().Be(PetCatalogIntegrityPolicy.Version);
        result.CatalogImpacts.Should().Contain("EVOLUTION_GRAPH_CHANGED");
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdatePetsBulk_MissingId_IsReportedInsteadOfSkipped()
    {
        var root = Pet(1, "Root");
        var (service, uow, _) = CreateService([root]);

        var act = () => service.UpdatePetsBulkAsync([Update(Pet(99, "Missing"))]);

        var error = await act.Should().ThrowAsync<PetCatalogConflictException>();
        error.Which.IssueCodes.Should().Contain("MISSING_CATALOG_ENTRY");
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreatePet_DuplicateNormalizedName_IsRejectedBeforeWrite()
    {
        var existing = Pet(1, "Fire Fox");
        var (service, uow, repo) = CreateService([existing]);
        var dto = new CreatePetDto { Name = " fire   fox ", Description = "duplicate" };

        var act = () => service.CreatePetAsync(dto, null);

        var error = await act.Should().ThrowAsync<PetCatalogConflictException>();
        error.Which.IssueCodes.Should().Contain("DUPLICATE_CATALOG_NAME");
        repo.Verify(r => r.CreatePetAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()), Times.Never);
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static (PetService Service, Mock<IUnitOfWork> Uow, Mock<IPetRepository> Repo) CreateService(
        IReadOnlyList<Pet> catalog)
    {
        var uow = new Mock<IUnitOfWork>();
        var repo = new Mock<IPetRepository>();
        uow.SetupGet(x => x.Pet).Returns(repo.Object);
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        repo.Setup(r => r.GetPetCatalogAsync(It.IsAny<CancellationToken>())).ReturnsAsync(catalog);
        repo.Setup(r => r.UpdatePetAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pet pet, CancellationToken _) => pet);

        var service = new PetService(
            uow.Object,
            new Mock<ILogger<PetService>>().Object,
            new Mock<IUploadAssetsService>().Object,
            new Mock<IActivityLogService>().Object);
        return (service, uow, repo);
    }

    private static Pet Pet(int id, string name, int? baseForm = null, int? next = null) => new()
    {
        Id = id,
        Name = name,
        BaseFormId = baseForm,
        NextEvolutionId = next
    };

    private static UpdatePetDto Update(Pet pet, int? next = null) => new()
    {
        Id = pet.Id,
        Name = pet.Name,
        Description = pet.Description ?? string.Empty,
        Rarity = pet.Rarity,
        Type = pet.Type,
        SecondaryType = pet.SecondaryType,
        BaseFormId = pet.BaseFormId,
        NextEvolutionId = next,
        RequiredLevel = pet.RequiredLevel,
        IsActive = pet.IsActive
    };
}
