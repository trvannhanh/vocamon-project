using System.Reflection;
using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using WordSoul.Api.Controllers;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Controllers;

[Trait("Suite", "M02CrossFunctional")]
public sealed class VocabularyAssetReplacementControllerTests
{
    [Fact]
    public void Controller_RequiresContentAdministratorRole()
    {
        var authorize = typeof(VocabularyAssetReplacementController)
            .GetCustomAttribute<AuthorizeAttribute>();

        authorize.Should().NotBeNull();
        authorize!.Roles.Should().Be("Admin,SuperAdmin");
    }

    [Theory]
    [InlineData("ASSET_RIGHTS_NOT_CLEARED")]
    [InlineData("ASSET_MIME_TYPE_MISMATCH")]
    [InlineData("INVALID_ASSET_KIND")]
    public async Task Replace_ValidationFailure_ReturnsBadRequest(string errorCode)
    {
        var service = new Mock<IVocabularyAssetReplacementService>();
        var request = new ReplaceVocabularyAssetDto(
            Guid.NewGuid(), 0, LearningAssetKind.Image, Guid.NewGuid());
        service.Setup(item => item.ReplaceAsync(12, 99, request, default))
            .ThrowsAsync(new InvalidOperationException(errorCode));
        var controller = new VocabularyAssetReplacementController(service.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([
                        new Claim(ClaimTypes.NameIdentifier, "99")
                    ], "test"))
                }
            }
        };

        var result = await controller.Replace(12, request, default);

        result.Should().BeOfType<ObjectResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
    }
}
