using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Moq;
using WordSoul.Api.Controllers;
using WordSoul.Api.Hubs;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Tests.Controllers;

[Trait("Suite", "M02CrossFunctional")]
public sealed class AiContentModerationControllerTests
{
    private const string VersionDigest = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    [Fact]
    public async Task Edit_StaleVersion_ReturnsStructuralConflictContract()
    {
        var service = new Mock<IAiContentModerationService>();
        var id = Guid.NewGuid();
        var report = new AiContentConcurrencyConflictDto
        {
            ConflictId = Guid.NewGuid(),
            RecordId = id,
            AttemptedVersionDigest = VersionDigest,
            CurrentVersionDigest = new string('B', 64),
            Fields =
            [
                new AiContentStructuralDiffFieldDto
                {
                    Field = "meaning",
                    BaseValue = "hello",
                    CurrentValue = "xin chào",
                    AttemptedValue = "lời chào",
                    Kind = "HARD_CONFLICT"
                }
            ]
        };
        service.Setup(item => item.EditAsync(
                id, 7,
                It.Is<AiContentMutationContext>(context =>
                    context.ExpectedRevision == 2 && context.ExpectedVersionDigest == VersionDigest),
                It.IsAny<AiGeneratedVocabularyDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AiContentConcurrencyConflictException(report));
        var controller = CreateController(service.Object);

        var response = await controller.Edit(id, new EditAiContentRequestDto
        {
            ExpectedRevision = 2,
            ExpectedVersionDigest = VersionDigest,
            Content = new AiGeneratedVocabularyDto()
        }, CancellationToken.None);

        var conflict = response.Should().BeOfType<ConflictObjectResult>().Subject;
        conflict.Value.Should().BeEquivalentTo(new
        {
            Code = "AI_CONTENT_VERSION_CONFLICT",
            Conflict = report
        });
    }

    [Fact]
    public async Task Edit_RowVersionRace_ReturnsStableVersionConflictCode()
    {
        var service = new Mock<IAiContentModerationService>();
        var id = Guid.NewGuid();
        service.Setup(item => item.EditAsync(
                id, 7, It.IsAny<AiContentMutationContext>(),
                It.IsAny<AiGeneratedVocabularyDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateConcurrencyException());
        var controller = CreateController(service.Object);

        var response = await controller.Edit(id, new EditAiContentRequestDto
        {
            ExpectedRevision = 0,
            ExpectedVersionDigest = VersionDigest,
            Content = new AiGeneratedVocabularyDto()
        }, CancellationToken.None);

        var conflict = response.Should().BeOfType<ConflictObjectResult>().Subject;
        conflict.Value.Should().BeEquivalentTo(new { Code = "AI_CONTENT_VERSION_CONFLICT" });
    }

    [Fact]
    public async Task GetCollaboration_DoesNotBroadcastAndCreateSignalRFeedbackLoop()
    {
        var id = Guid.NewGuid();
        var collaboration = new Mock<IAiContentCollaborationService>();
        collaboration.Setup(item => item.GetAsync(id, 7, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiContentCollaborationSnapshotDto { RecordId = id, CanEdit = true });
        var hub = new Mock<IHubContext<AiContentCollaborationHub>>();
        var controller = CreateController(
            Mock.Of<IAiContentModerationService>(), collaboration.Object, hub.Object);

        var response = await controller.GetCollaboration(id, null, CancellationToken.None);

        response.Should().BeOfType<OkObjectResult>();
        hub.VerifyGet(item => item.Clients, Times.Never);
    }

    private static AiContentModerationController CreateController(
        IAiContentModerationService service,
        IAiContentCollaborationService? collaboration = null,
        IHubContext<AiContentCollaborationHub>? hub = null)
    {
        var controller = new AiContentModerationController(
            service,
            Mock.Of<IVocabularyAiCacheService>(),
            Mock.Of<IAiVocabularyContentService>(),
            collaboration ?? Mock.Of<IAiContentCollaborationService>(),
            hub ?? Mock.Of<IHubContext<AiContentCollaborationHub>>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<AiContentModerationController>>());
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
