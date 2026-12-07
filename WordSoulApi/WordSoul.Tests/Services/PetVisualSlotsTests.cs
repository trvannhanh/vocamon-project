using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services;

public class PetVisualSlotsTests
{
    [Fact]
    public async Task Validate_GifWithMatchingMagicBytes_Succeeds()
    {
        var gifBytes = "GIF89a\x01\x00\x01\x00\x80\x00\x00"u8.ToArray();
        var file = new FormFile(new MemoryStream(gifBytes), 0, gifBytes.Length, "file", "quillit-idle.gif")
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/gif"
        };

        var result = await ImageUploadValidationPolicy.ValidateAsync(file);

        result.ContentType.Should().Be("image/gif");
        result.SizeBytes.Should().Be(gifBytes.Length);
    }

    [Fact]
    public async Task UpsertPetImageSlot_AvatarAndIdleSprite_ShouldStorePerSlotWithoutOverwritingBase()
    {
        var pet = new Pet
        {
            Id = 7,
            Name = "Mote",
            Description = "Sun-mote",
            ImageUrl = "https://cdn.example/mote-base.png",
            ImageAssetVersion = 1,
            ImageRightsCleared = true,
            Rarity = PetRarity.Common,
            Type = PetType.Hearth,
            IsActive = true
        };

        var storedAssets = new List<PetImageAsset>();
        var petRepo = new Mock<IPetRepository>();
        petRepo.Setup(r => r.GetPetByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(pet);
        petRepo.Setup(r => r.GetCurrentPetImageBySlotAsync(7, It.IsAny<PetImageSlot>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, PetImageSlot slot, CancellationToken _) =>
                storedAssets.SingleOrDefault(a => a.PetId == id && a.Slot == slot && a.Status == "ACTIVE"));
        petRepo.Setup(r => r.GetMaxPetImageVersionAsync(7, It.IsAny<PetImageSlot>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, PetImageSlot slot, CancellationToken _) =>
                storedAssets.Where(a => a.PetId == id && a.Slot == slot).Select(a => a.Version).DefaultIfEmpty(0).Max());
        petRepo.Setup(r => r.AddPetImageAsync(It.IsAny<PetImageAsset>(), It.IsAny<CancellationToken>()))
            .Callback<PetImageAsset, CancellationToken>((a, _) => storedAssets.Add(a))
            .Returns(Task.CompletedTask);
        petRepo.Setup(r => r.GetActivePetImagesAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => storedAssets.Where(a => a.Status == "ACTIVE").ToList());

        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(x => x.Pet).Returns(petRepo.Object);
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var service = new PetService(
            uow.Object,
            Mock.Of<ILogger<PetService>>(),
            Mock.Of<IUploadAssetsService>(),
            Mock.Of<IActivityLogService>());

        // 1. Add Avatar slot
        var avatar = await service.UpsertPetImageSlotAsync(7, PetImageSlot.Avatar, new UpsertPetImageSlotDto
        {
            ImageUrl = "https://cdn.example/mote-avatar.png",
            ImageLicense = "WORDSOUL_INTERNAL",
            ImageAttribution = "WordSoul",
            ImageRightsCleared = true
        });

        avatar.Slot.Should().Be("Avatar");
        avatar.Version.Should().Be(1);
        pet.ImageUrl.Should().Be("https://cdn.example/mote-base.png");

        // 2. Add IdleSprite slot with sprite-sheet metadata
        var idle = await service.UpsertPetImageSlotAsync(7, PetImageSlot.IdleSprite, new UpsertPetImageSlotDto
        {
            ImageUrl = "https://cdn.example/mote-idle-sheet.png",
            ImageLicense = "WORDSOUL_INTERNAL",
            ImageAttribution = "WordSoul",
            ImageRightsCleared = true,
            FrameCount = 2,
            FrameWidth = 32,
            FrameHeight = 32,
            Fps = 3
        });

        idle.Slot.Should().Be("IdleSprite");
        idle.FrameCount.Should().Be(2);
        idle.Fps.Should().Be(3);

        var map = await service.GetPetVisualAssetsAsync(7);
        map.Keys.Should().Contain(["Base", "Avatar", "IdleSprite"]);
        map["Base"].Url.Should().Be("https://cdn.example/mote-base.png");
        map["Avatar"].Url.Should().Be("https://cdn.example/mote-avatar.png");
        map["IdleSprite"].FrameCount.Should().Be(2);

        // 3. Deleting Base slot is blocked, deleting Avatar succeeds
        var deleteBase = () => service.DeletePetImageSlotAsync(7, PetImageSlot.Base);
        await deleteBase.Should().ThrowAsync<ArgumentException>();

        var removedAvatar = await service.DeletePetImageSlotAsync(7, PetImageSlot.Avatar);
        removedAvatar.Should().BeTrue();
        (await service.GetPetVisualAssetsAsync(7)).Should().NotContainKey("Avatar");
    }

    [Fact]
    public async Task UpsertPetImageSlot_WithRemoveBackgroundEnabled_PassesOptionToUploadService()
    {
        var pet = new Pet
        {
            Id = 9,
            Name = "Loomis",
            Description = "Lantern weaver",
            ImageUrl = "https://cdn.example/loomis-base.png",
            ImageAssetVersion = 1,
            ImageRightsCleared = true,
            Rarity = PetRarity.Rare,
            Type = PetType.Hearth,
            IsActive = true
        };

        var petRepo = new Mock<IPetRepository>();
        petRepo.Setup(r => r.GetPetByIdAsync(9, It.IsAny<CancellationToken>())).ReturnsAsync(pet);
        petRepo.Setup(r => r.GetMaxPetImageVersionAsync(9, PetImageSlot.Avatar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        petRepo.Setup(r => r.AddPetImageAsync(It.IsAny<PetImageAsset>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(x => x.Pet).Returns(petRepo.Object);
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var upload = new Mock<IUploadAssetsService>();
        upload.Setup(x => x.UploadManagedImageAsync(
                It.IsAny<IFormFile>(),
                "pets/avatars",
                It.Is<ManagedImageUploadOptions>(o => o.RemoveBackground),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ManagedImageUploadResult(
                "https://cdn.example/loomis-avatar-nobg.png",
                "pets/avatars/loomis-nobg",
                "image/png",
                512,
                "sha-avatar"));

        var service = new PetService(
            uow.Object,
            Mock.Of<ILogger<PetService>>(),
            upload.Object,
            Mock.Of<IActivityLogService>());

        var pngBytes = new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a, 0, 0, 0, 0 };
        var file = new FormFile(new MemoryStream(pngBytes), 0, pngBytes.Length, "file", "avatar.png")
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/png"
        };

        var slot = await service.UpsertPetImageSlotAsync(9, PetImageSlot.Avatar, new UpsertPetImageSlotDto
        {
            ImageFile = file,
            ImageLicense = "WORDSOUL_INTERNAL",
            ImageAttribution = "WordSoul",
            ImageRightsCleared = true,
            RemoveBackground = true
        });

        slot.Url.Should().Be("https://cdn.example/loomis-avatar-nobg.png");
        slot.ContentType.Should().Be("image/png");
        upload.Verify(x => x.UploadManagedImageAsync(
            It.IsAny<IFormFile>(),
            "pets/avatars",
            It.Is<ManagedImageUploadOptions>(o => o.RemoveBackground),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreatePetsCatalogBulk_WithThreeVisualSlots_PersistsBaseAvatarAndIdleSprite()
    {
        var createdPets = new List<Pet>();
        var createdAssets = new List<PetImageAsset>();
        var nextId = 100;

        var petRepo = new Mock<IPetRepository>();
        petRepo.Setup(r => r.GetPetCatalogAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        petRepo.Setup(r => r.CreatePetAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pet p, CancellationToken _) =>
            {
                p.Id = nextId++;
                createdPets.Add(p);
                return p;
            });
        petRepo.Setup(r => r.AddPetImageAsync(It.IsAny<PetImageAsset>(), It.IsAny<CancellationToken>()))
            .Callback<PetImageAsset, CancellationToken>((a, _) => createdAssets.Add(a))
            .Returns(Task.CompletedTask);

        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(x => x.Pet).Returns(petRepo.Object);
        uow.SetupGet(x => x.HasActiveTransaction).Returns(true);
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var service = new PetService(
            uow.Object,
            Mock.Of<ILogger<PetService>>(),
            Mock.Of<IUploadAssetsService>(),
            Mock.Of<IActivityLogService>());

        var result = await service.CreatePetsCatalogBulkAsync(new BulkCreatePetsRequestDto
        {
            DryRun = false,
            Pets =
            [
                new BulkPetCatalogItemDto
                {
                    TempKey = "rillpup-s1",
                    Name = "Rillpup",
                    Description = "Sinh vật suối núi dễ thương.",
                    Rarity = PetRarity.Common,
                    Type = PetType.Tide,
                    RequiredLevel = 1,
                    NextEvolutionKey = "cascadeer-s2",
                    ImageUrl = "https://cdn.example/rillpup_base.png",
                    AvatarUrl = "https://cdn.example/rillpup_avatar.png",
                    IdleSpriteUrl = "https://cdn.example/rillpup_idle.png",
                    IdleSpriteFrameCount = 6,
                    IdleSpriteFrameWidth = 128,
                    IdleSpriteFrameHeight = 128,
                    IdleSpriteFps = 6,
                    ImageSource = "CREATURE_FACTORY_AI",
                    ImageLicense = "WORDSOUL_AI_GEMINI",
                    ImageAttribution = "WordSoul Creature Factory",
                    ImageRightsCleared = true
                },
                new BulkPetCatalogItemDto
                {
                    TempKey = "cascadeer-s2",
                    Name = "Cascadeer",
                    Description = "Dạng tiến hóa cấp 2 của Rillpup.",
                    Rarity = PetRarity.Rare,
                    Type = PetType.Tide,
                    SecondaryType = PetType.Pulse,
                    RequiredLevel = 12,
                    BaseFormKey = "rillpup-s1",
                    ImageUrl = "https://cdn.example/cascadeer_base.png",
                    ImageLicense = "WORDSOUL_AI_GEMINI",
                    ImageAttribution = "WordSoul Creature Factory",
                    ImageRightsCleared = true
                }
            ]
        });

        result.FailedCount.Should().Be(0);
        result.SucceededCount.Should().Be(2);
        createdPets[0].NextEvolutionId.Should().Be(createdPets[1].Id);
        createdPets[1].BaseFormId.Should().Be(createdPets[0].Id);

        // Rillpup has Base + Avatar + IdleSprite; Cascadeer has Base only
        createdAssets.Count(a => a.Pet == createdPets[0]).Should().Be(3);
        createdAssets.Should().Contain(a =>
            a.Pet == createdPets[0] &&
            a.Slot == PetImageSlot.Avatar &&
            a.Url == "https://cdn.example/rillpup_avatar.png");
        createdAssets.Should().Contain(a =>
            a.Pet == createdPets[0] &&
            a.Slot == PetImageSlot.IdleSprite &&
            a.FrameCount == 6 &&
            a.FrameWidth == 128 &&
            a.Fps == 6);
        createdAssets.Count(a => a.Pet == createdPets[1]).Should().Be(1);

        result.CreatedItems.Should().HaveCount(2);
        result.CreatedItems[0].VisualAssets.Keys.Should().Contain(["Base", "Avatar", "IdleSprite"]);
        result.CreatedItems[0].AvatarUrl.Should().Be("https://cdn.example/rillpup_avatar.png");
    }

    [Fact]
    public async Task CreatePetsCatalogBulk_WithDescriptionTooLongOrInvalidFrames_ReturnsRowErrors()
    {
        var petRepo = new Mock<IPetRepository>();
        petRepo.Setup(r => r.GetPetCatalogAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(x => x.Pet).Returns(petRepo.Object);

        var service = new PetService(
            uow.Object,
            Mock.Of<ILogger<PetService>>(),
            Mock.Of<IUploadAssetsService>(),
            Mock.Of<IActivityLogService>());

        var result = await service.CreatePetsCatalogBulkAsync(new BulkCreatePetsRequestDto
        {
            DryRun = true,
            Pets =
            [
                new BulkPetCatalogItemDto
                {
                    Name = "TooLongPet",
                    Description = new string('x', 301),
                    Rarity = PetRarity.Common,
                    Type = PetType.Hearth,
                    IdleSpriteUrl = "https://cdn.example/idle.png",
                    IdleSpriteFrameCount = 40,
                    ImageLicense = "WORDSOUL_INTERNAL",
                    ImageAttribution = "WordSoul",
                    ImageRightsCleared = true
                }
            ]
        });

        result.FailedCount.Should().Be(1);
        result.Errors.Select(e => e.ErrorCode).Should().Contain(["CATALOG_DESCRIPTION_TOO_LONG", "CATALOG_IDLE_FRAME_COUNT_INVALID"]);
    }
}
