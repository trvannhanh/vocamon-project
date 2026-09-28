using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using WordSoul.Api.Controllers;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Tests.Controllers;

public sealed class AiContentModerationControllerTests
{
    [Fact]
    public async Task Edit_StaleExpectedRevision_ReturnsStableConflictCode()
    {
        var service = new Mock<IAiContentModerationService>();
        var id = Guid.NewGuid();
        service.Setup(item => item.EditAsync(
                id, 7, 2, It.IsAny<AiGeneratedVocabularyDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("AI_CONTENT_REVISION_CONFLICT"));
        var controller = CreateController(service.Object);

        var response = await controller.Edit(id, new EditAiContentRequestDto
        {
            ExpectedRevision = 2,
            Content = new AiGeneratedVocabularyDto()
        }, CancellationToken.None);

        var conflict = response.Should().BeOfType<ConflictObjectResult>().Subject;
        conflict.Value.Should().BeEquivalentTo(new { Code = "AI_CONTENT_REVISION_CONFLICT" });
    }

    [Fact]
    public async Task Edit_RowVersionRace_ReturnsSameStableConflictCode()
    {
        var service = new Mock<IAiContentModerationService>();
        var id = Guid.NewGuid();
        service.Setup(item => item.EditAsync(
                id, 7, 0, It.IsAny<AiGeneratedVocabularyDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateConcurrencyException());
        var controller = CreateController(service.Object);

        var response = await controller.Edit(id, new EditAiContentRequestDto
        {
            ExpectedRevision = 0,
            Content = new AiGeneratedVocabularyDto()
        }, CancellationToken.None);

        var conflict = response.Should().BeOfType<ConflictObjectResult>().Subject;
        conflict.Value.Should().BeEquivalentTo(new { Code = "AI_CONTENT_REVISION_CONFLICT" });
    }

    private static AiContentModerationController CreateController(
        IAiContentModerationService service)
    {
        var controller = new AiContentModerationController(
            service,
            Mock.Of<IVocabularyAiCacheService>(),
            Mock.Of<IAiVocabularyContentService>());
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, "7")],
                    "test"))
            }
        };
        return controller;
    }
}
