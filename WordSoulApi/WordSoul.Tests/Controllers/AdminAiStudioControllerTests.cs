using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using WordSoul.Api.Controllers;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Tests.Controllers;

[Trait("Suite", "M12CrossFunctional")]
public sealed class AdminAiStudioControllerTests
{
    [Fact]
    public async Task GenerateImage_WithUploadToCloud_UploadsBytesAndOmitsBase64()
    {
        var imageService = new Mock<IAiImageGenerationService>();
        var musicService = new Mock<IAiMusicGenerationService>();
        var coachService = new Mock<IAiLanguageCoachService>();
        var uploadService = new Mock<IUploadAssetsService>();

        var bytes = new byte[] { 1, 2, 3 };
        imageService.Setup(x => x.GenerateImageAsync(
                It.IsAny<AiImageGenerationRequestDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiImageGenerationResultDto
            {
                ProviderCode = "GOOGLE_GEMINI",
                ModelVersion = "gemini-nano-banana-2.1",
                Status = AiMediaContract.Succeeded,
                MimeType = "image/png",
                ImageBytes = bytes,
                EstimatedCostMicroUsd = 33_600
            });
        uploadService.Setup(x => x.UploadGeneratedMediaAsync(
                bytes,
                It.IsAny<string>(),
                "wordsoul/pets",
                false,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(("https://cdn.example.com/pet.png", "wordsoul/pets/pet"));

        var controller = new AdminAiStudioController(
            imageService.Object, musicService.Object, coachService.Object, uploadService.Object);

        var response = await controller.GenerateImage(
            new AdminAiStudioController.GenerateImageEndpointRequest(
                "Pixel art fire fox",
                UploadToCloud: true,
                Folder: "wordsoul/pets"),
            CancellationToken.None);

        var ok = response.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().BeEquivalentTo(new
        {
            HostedUrl = "https://cdn.example.com/pet.png",
            PublicId = "wordsoul/pets/pet",
            Base64Data = (string?)null,
            EstimatedCostMicroUsd = 33_600L
        }, opts => opts.ExcludingMissingMembers());
    }

    [Fact]
    public async Task GenerateMusic_WhenDisabled_Returns503()
    {
        var imageService = new Mock<IAiImageGenerationService>();
        var musicService = new Mock<IAiMusicGenerationService>();
        var coachService = new Mock<IAiLanguageCoachService>();
        var uploadService = new Mock<IUploadAssetsService>();

        musicService.Setup(x => x.GenerateMusicAsync(
                It.IsAny<AiMusicGenerationRequestDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiMusicGenerationResultDto
            {
                Status = AiMediaContract.Disabled,
                ReasonCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable
            });

        var controller = new AdminAiStudioController(
            imageService.Object, musicService.Object, coachService.Object, uploadService.Object);

        var response = await controller.GenerateMusic(
            new AdminAiStudioController.GenerateMusicEndpointRequest("Lo-fi study loop"),
            CancellationToken.None);

        response.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);
    }
}
