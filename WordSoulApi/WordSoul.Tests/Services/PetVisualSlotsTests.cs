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
}
