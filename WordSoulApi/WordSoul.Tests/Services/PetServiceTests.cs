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

[Trait("Suite", "M06CrossFunctional")]
public class PetServiceTests
{
    [Fact]
    public async Task UpdatePet_CycleRejected_DoesNotMutateOrSave()
    {
        var root = Pet(1, "Root", next: 2);
        var target = Pet(2, "Target", baseForm: 1);
        var (service, uow, repo, _) = CreateService([root, target]);
        repo.Setup(r => r.GetPetByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(target);
        var dto = Update(target, next: 1);

        var act = () => service.UpdatePetAsync(2, dto);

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
        var (service, uow, repo, _) = CreateService([root, target]);
        repo.Setup(r => r.GetPetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(root);
        var dto = Update(root, next: 2);
        dto.CreatedAt = DateTime.UtcNow.AddYears(10);

        var result = await service.UpdatePetAsync(1, dto);

        result.CreatedAt.Should().Be(createdAt);
        result.CatalogPolicyVersion.Should().Be(PetCatalogIntegrityPolicy.Version);
        result.CatalogImpacts.Should().Contain("EVOLUTION_GRAPH_CHANGED");
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdatePetsBulk_MissingId_IsReportedInsteadOfSkipped()
    {
        var root = Pet(1, "Root");
        var (service, uow, _, _) = CreateService([root]);

        var act = () => service.UpdatePetsBulkAsync([Update(Pet(99, "Missing"))]);

        var error = await act.Should().ThrowAsync<PetCatalogConflictException>();
        error.Which.IssueCodes.Should().Contain("MISSING_CATALOG_ENTRY");
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreatePet_DuplicateNormalizedName_IsRejectedBeforeWrite()
    {
        var existing = Pet(1, "Fire Fox");
        var (service, uow, repo, _) = CreateService([existing]);
        var dto = new CreatePetDto { Name = " fire   fox ", Description = "duplicate" };

        var act = () => service.CreatePetAsync(dto);

        var error = await act.Should().ThrowAsync<PetCatalogConflictException>();
        error.Which.IssueCodes.Should().Contain("DUPLICATE_CATALOG_NAME");
        repo.Verify(r => r.CreatePetAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()), Times.Never);
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdatePet_ImageUploadFails_KeepsCurrentImageAndDoesNotSave()
    {
        var pet = Pet(1, "Root");
        pet.ImageUrl = "https://cdn/old.png";
        var (service, uow, repo, upload) = CreateService([pet]);
        repo.Setup(r => r.GetPetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(pet);
        upload.Setup(x => x.UploadManagedImageAsync(It.IsAny<Microsoft.AspNetCore.Http.IFormFile>(), "pets", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new PetImageException(ErrorCodes.PetImageUploadFailed, "provider unavailable"));
        var dto = Update(pet);
        dto.ImageFile = PngFile();
        dto.ImageLicense = "CC-BY-4.0";
        dto.ImageAttribution = "Artist";
        dto.ImageRightsCleared = true;

        var act = () => service.UpdatePetAsync(1, dto);

        await act.Should().ThrowAsync<PetImageException>();
        pet.ImageUrl.Should().Be("https://cdn/old.png");
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdatePet_SaveFails_DeletesOnlyNewUpload()
    {
        var pet = Pet(1, "Root");
        pet.ImageUrl = "https://cdn/old.png";
        var (service, uow, repo, upload) = CreateService([pet]);
        repo.Setup(r => r.GetPetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(pet);
        upload.Setup(x => x.UploadManagedImageAsync(It.IsAny<Microsoft.AspNetCore.Http.IFormFile>(), "pets", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ManagedImageUploadResult("https://cdn/new.png", "pets/new", "image/png", 12, new string('a', 64)));
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("db"));
        var dto = Update(pet);
        dto.ImageFile = PngFile();
        dto.ImageLicense = "CC-BY-4.0";
        dto.ImageAttribution = "Artist";
        dto.ImageRightsCleared = true;

        var act = () => service.UpdatePetAsync(1, dto);

        await act.Should().ThrowAsync<InvalidOperationException>();
        upload.Verify(x => x.DeleteImageAsync("pets/new", It.IsAny<CancellationToken>()), Times.Once);
        upload.Verify(x => x.DeleteImageAsync("pets/old", It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdatePet_Success_VersionsImageAndKeepsOldObject()
    {
        var pet = Pet(1, "Root");
        pet.ImageUrl = "https://cdn/old.png";
        pet.ImageAssetVersion = 1;
        pet.ImageSource = "ADMIN_UPLOAD";
        pet.ImageLicense = "CC-BY-4.0";
        pet.ImageAttribution = "Old Artist";
        pet.ImageRightsCleared = true;
        var current = new PetImageAsset
        {
            PetId = 1, Pet = pet, Version = 1, Url = pet.ImageUrl,
            Source = "ADMIN_UPLOAD", License = "CC-BY-4.0", Attribution = "Old Artist",
            RightsCleared = true, Status = "ACTIVE"
        };
        var (service, _, repo, upload) = CreateService([pet]);
        repo.Setup(r => r.GetPetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(pet);
        repo.Setup(r => r.GetCurrentPetImageAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(current);
        upload.Setup(x => x.UploadManagedImageAsync(It.IsAny<Microsoft.AspNetCore.Http.IFormFile>(), "pets", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ManagedImageUploadResult("https://cdn/new.png", "pets/new", "image/png", 12, new string('b', 64)));
        PetImageAsset? next = null;
        repo.Setup(r => r.AddPetImageAsync(It.IsAny<PetImageAsset>(), It.IsAny<CancellationToken>()))
            .Callback<PetImageAsset, CancellationToken>((image, _) => next = image)
            .Returns(Task.CompletedTask);
        var dto = Update(pet);
        dto.ImageFile = PngFile();
        dto.ImageLicense = "CC-BY-SA-4.0";
        dto.ImageAttribution = "New Artist";
        dto.ImageRightsCleared = true;

        var result = await service.UpdatePetAsync(1, dto);

        current.Status.Should().Be("SUPERSEDED");
        current.SupersededAtUtc.Should().NotBeNull();
        pet.ImageAssetVersion.Should().Be(2);
        pet.ImageUrl.Should().Be("https://cdn/new.png");
        next.Should().NotBeNull();
        next!.Version.Should().Be(2);
        next.Status.Should().Be("ACTIVE");
        result.CatalogImpacts.Should().Contain("CATALOG_PRESENTATION_CHANGED");
        upload.Verify(x => x.DeleteImageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdatePet_MissingRights_IsRejectedBeforeProvider()
    {
        var pet = Pet(1, "Root");
        var (service, uow, repo, upload) = CreateService([pet]);
        repo.Setup(r => r.GetPetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(pet);
        var dto = Update(pet);
        dto.ImageFile = PngFile();

        var act = () => service.UpdatePetAsync(1, dto);

        var error = await act.Should().ThrowAsync<PetImageException>();
        error.Which.Code.Should().Be(ErrorCodes.PetImageRightsRequired);
        upload.Verify(x => x.UploadManagedImageAsync(It.IsAny<Microsoft.AspNetCore.Http.IFormFile>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreatePet_WithoutImage_UsesVersionedSystemPlaceholder()
    {
        var (service, _, repo, upload) = CreateService([]);
        PetImageAsset? recorded = null;
        repo.Setup(r => r.AddPetImageAsync(It.IsAny<PetImageAsset>(), It.IsAny<CancellationToken>()))
            .Callback<PetImageAsset, CancellationToken>((image, _) => recorded = image)
            .Returns(Task.CompletedTask);

        var result = await service.CreatePetAsync(new CreatePetDto { Name = "Pet", Description = "D" });

        result.ImageUrl.Should().Be(PetService.DefaultPetImageUrl);
        var adminResult = result.Should().BeOfType<AdminPetDto>().Subject;
        adminResult.ImageSource.Should().Be("SYSTEM_DEFAULT");
        adminResult.ImageRightsCleared.Should().BeTrue();
        recorded.Should().NotBeNull();
        recorded!.Version.Should().Be(1);
        upload.Verify(x => x.UploadManagedImageAsync(It.IsAny<Microsoft.AspNetCore.Http.IFormFile>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreatePet_WithLegacyBrokenCatalog_StillSucceedsForValidNewPet()
    {
        var legacyBroken = Pet(99, "BrokenLegacy", baseForm: 777);
        var (service, uow, repo, _) = CreateService([legacyBroken]);
        repo.Setup(r => r.CreatePetAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pet p, CancellationToken _) => p);
        repo.Setup(r => r.AddPetImageAsync(It.IsAny<PetImageAsset>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await service.CreatePetAsync(new CreatePetDto { Name = "Emberkit", Description = "Healthy" });

        result.Name.Should().Be("Emberkit");
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreatePet_WithRemoveBackgroundEnabled_InvokesBackgroundRemovalUploadOption()
    {
        var (service, uow, repo, upload) = CreateService([]);
        repo.Setup(r => r.CreatePetAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pet p, CancellationToken _) => p);
        PetImageAsset? recorded = null;
        repo.Setup(r => r.AddPetImageAsync(It.IsAny<PetImageAsset>(), It.IsAny<CancellationToken>()))
            .Callback<PetImageAsset, CancellationToken>((asset, _) => recorded = asset)
            .Returns(Task.CompletedTask);
        upload.Setup(x => x.UploadManagedImageAsync(
                It.IsAny<Microsoft.AspNetCore.Http.IFormFile>(),
                "pets",
                It.Is<ManagedImageUploadOptions>(o => o.RemoveBackground),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ManagedImageUploadResult(
                "https://cdn.example/pet-nobg.png",
                "pets/pet-nobg",
                "image/png",
                1234,
                "abc123"));

        var dto = new CreatePetDto
        {
            Name = "NoBgOwl",
            Description = "Transparent sprite",
            ImageFile = PngFile(),
            ImageLicense = "WORDSOUL_INTERNAL",
            ImageAttribution = "WordSoul",
            ImageRightsCleared = true,
            RemoveBackground = true
        };

        var result = await service.CreatePetAsync(dto);

        result.ImageUrl.Should().Be("https://cdn.example/pet-nobg.png");
        recorded.Should().NotBeNull();
        recorded!.ContentType.Should().Be("image/png");
        recorded.Sha256.Should().Be("abc123");
        upload.Verify(x => x.UploadManagedImageAsync(
            It.IsAny<Microsoft.AspNetCore.Http.IFormFile>(),
            "pets",
            It.Is<ManagedImageUploadOptions>(o => o.RemoveBackground),
            It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdatePet_WithRemoveBackgroundEnabled_InvokesBackgroundRemovalUploadOption()
    {
        var pet = Pet(1, "Root");
        pet.ImageUrl = "https://cdn.example/old.png";
        var (service, uow, repo, upload) = CreateService([pet]);
        repo.Setup(r => r.GetPetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(pet);
        repo.Setup(r => r.AddPetImageAsync(It.IsAny<PetImageAsset>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        upload.Setup(x => x.UploadManagedImageAsync(
                It.IsAny<Microsoft.AspNetCore.Http.IFormFile>(),
                "pets",
                It.Is<ManagedImageUploadOptions>(o => o.RemoveBackground),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ManagedImageUploadResult(
                "https://cdn.example/root-nobg.png",
                "pets/root-nobg",
                "image/png",
                2048,
                "def456"));

        var dto = Update(pet);
        dto.ImageFile = PngFile();
        dto.ImageLicense = "WORDSOUL_INTERNAL";
        dto.ImageAttribution = "WordSoul";
        dto.ImageRightsCleared = true;
        dto.RemoveBackground = true;

        var result = await service.UpdatePetAsync(1, dto);

        result.ImageUrl.Should().Be("https://cdn.example/root-nobg.png");
        upload.Verify(x => x.UploadManagedImageAsync(
            It.IsAny<Microsoft.AspNetCore.Http.IFormFile>(),
            "pets",
            It.Is<ManagedImageUploadOptions>(o => o.RemoveBackground),
            It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreatePet_WithoutOrder_AutoAssignsNextCatalogOrder()
    {
        var existing1 = Pet(1, "First");
        existing1.Order = 5;
        var existing2 = Pet(2, "Second");
        existing2.Order = null;
        var (service, uow, repo, _) = CreateService([existing1, existing2]);
        Pet? created = null;
        repo.Setup(r => r.CreatePetAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()))
            .Callback<Pet, CancellationToken>((p, _) => created = p)
            .ReturnsAsync((Pet p, CancellationToken _) => p);
        repo.Setup(r => r.AddPetImageAsync(It.IsAny<PetImageAsset>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await service.CreatePetAsync(new CreatePetDto
        {
            Name = "ThirdPet",
            Description = "Auto ordered",
            Order = null
        });

        result.Order.Should().Be(6);
        created.Should().NotBeNull();
        created!.Order.Should().Be(6);
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreatePetsCatalogBulk_WithoutOrder_AutoAssignsSequentialOrders()
    {
        var existing = Pet(1, "Alpha");
        existing.Order = 10;
        var (service, _, _, _) = CreateService([existing]);

        var request = new BulkCreatePetsRequestDto
        {
            DryRun = true,
            Pets =
            [
                new BulkPetCatalogItemDto { TempKey = "s1", Name = "Plinket", Description = "Stage 1", Order = null, NextEvolutionKey = "s2" },
                new BulkPetCatalogItemDto { TempKey = "s2", Name = "Bulwyr", Description = "Stage 2", Order = null, BaseFormKey = "s1" }
            ]
        };

        var result = await service.CreatePetsCatalogBulkAsync(request);

        result.FailedCount.Should().Be(0);
        result.SucceededCount.Should().Be(2);
        result.CreatedItems.Select(x => x.Order).Should().Equal(11, 12);
    }

    [Fact]
    public async Task UpdatePetCatalogOrders_UpdatesOnlyOrderEvenWhenLegacyPetHasCatalogIssues()
    {
        var legacyA = Pet(1, "SameName", baseForm: 999);
        legacyA.Order = null;
        var legacyB = Pet(2, "samename", baseForm: 888);
        legacyB.Order = null;
        var (service, uow, repo, _) = CreateService([legacyA, legacyB]);
        repo.Setup(r => r.GetPetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(legacyA);
        repo.Setup(r => r.GetPetByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(legacyB);

        var result = await service.UpdatePetCatalogOrdersAsync(new UpdatePetCatalogOrdersRequestDto
        {
            Items =
            [
                new PetCatalogOrderItemDto { PetId = 1, Order = 1 },
                new PetCatalogOrderItemDto { PetId = 2, Order = 2 }
            ]
        });

        result.UpdatedCount.Should().Be(2);
        legacyA.Order.Should().Be(1);
        legacyB.Order.Should().Be(2);
        legacyA.BaseFormId.Should().Be(999);
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdatePetCatalogOrders_InvalidInput_ThrowsArgumentException()
    {
        var pet = Pet(1, "Solo");
        var (service, uow, _, _) = CreateService([pet]);

        var dupAct = () => service.UpdatePetCatalogOrdersAsync(new UpdatePetCatalogOrdersRequestDto
        {
            Items =
            [
                new PetCatalogOrderItemDto { PetId = 1, Order = 1 },
                new PetCatalogOrderItemDto { PetId = 1, Order = 2 }
            ]
        });
        await dupAct.Should().ThrowAsync<ArgumentException>();

        var zeroOrderAct = () => service.UpdatePetCatalogOrdersAsync(new UpdatePetCatalogOrdersRequestDto
        {
            Items =
            [
                new PetCatalogOrderItemDto { PetId = 1, Order = 0 }
            ]
        });
        await zeroOrderAct.Should().ThrowAsync<ArgumentException>();
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AdminGetAllPets_SortsByOrderAscAndDesc_WithNullsLast()
    {
        var petUnordered = Pet(1, "NullPet");
        petUnordered.Order = null;
        var petThree = Pet(2, "Three");
        petThree.Order = 3;
        var petOne = Pet(3, "One");
        petOne.Order = 1;
        var (service, _, repo, _) = CreateService([petUnordered, petThree, petOne]);
        repo.Setup(r => r.GetActivePetImagesByPetIdsAsync(It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var asc = await service.AdminGetAllPetsAsync(sortBy: "order_asc");
        var desc = await service.AdminGetAllPetsAsync(sortBy: "order_desc");

        asc.Select(x => x.Name).Should().Equal("One", "Three", "NullPet");
        desc.Select(x => x.Name).Should().Equal("Three", "One", "NullPet");
    }

    private static (PetService Service, Mock<IUnitOfWork> Uow, Mock<IPetRepository> Repo, Mock<IUploadAssetsService> Upload) CreateService(
        IReadOnlyList<Pet> catalog)
    {
        var uow = new Mock<IUnitOfWork>();
        var repo = new Mock<IPetRepository>();
        var upload = new Mock<IUploadAssetsService>();
        uow.SetupGet(x => x.Pet).Returns(repo.Object);
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        repo.Setup(r => r.GetPetCatalogAsync(It.IsAny<CancellationToken>())).ReturnsAsync(catalog);
        repo.Setup(r => r.UpdatePetAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pet pet, CancellationToken _) => pet);

        var service = new PetService(
            uow.Object,
            new Mock<ILogger<PetService>>().Object,
            upload.Object,
            new Mock<IActivityLogService>().Object);
        return (service, uow, repo, upload);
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

    private static Microsoft.AspNetCore.Http.IFormFile PngFile()
    {
        var bytes = new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a, 0, 0, 0, 0 };
        return new Microsoft.AspNetCore.Http.FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", "pet.png")
        {
            Headers = new Microsoft.AspNetCore.Http.HeaderDictionary(),
            ContentType = "image/png"
        };
    }
}
