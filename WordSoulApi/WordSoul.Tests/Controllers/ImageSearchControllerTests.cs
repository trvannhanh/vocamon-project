using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using WordSoul.Api.Controllers;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Tests.Controllers;

public sealed class ImageSearchControllerTests
{
    [Fact]
    public async Task Search_NoResultsReturnsOkWithExplicitStatus()
    {
        var service = new Mock<IImageSearchService>();
        service.Setup(item => item.SearchAsync("mountain", 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImageSearchResultDto
            {
                ProviderCode = "FAKE",
                ProviderVersion = "1",
                Status = ImageSearchContract.NoResults
            });
        var controller = new ImageSearchController(service.Object);

        var response = await controller.Search("mountain");

        var ok = response.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().BeOfType<ImageSearchResultDto>()
            .Which.Status.Should().Be(ImageSearchContract.NoResults);
    }

    [Fact]
    public async Task Search_ProviderUnavailableReturnsServiceUnavailable()
    {
        var service = new Mock<IImageSearchService>();
        service.Setup(item => item.SearchAsync("mountain", 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImageSearchResultDto
            {
                ProviderCode = "FAKE",
                ProviderVersion = "1",
                Status = ImageSearchContract.ProviderUnavailable,
                ReasonCode = "IMAGE_PROVIDER_UNAVAILABLE",
                Retryable = true
            });
        var controller = new ImageSearchController(service.Object);

        var response = await controller.Search("mountain");

        response.Should().BeOfType<ObjectResult>().Which.StatusCode
            .Should().Be(StatusCodes.Status503ServiceUnavailable);
    }
}
