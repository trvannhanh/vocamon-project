using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using WordSoul.Application.DTOs.LearningSession;
using WordSoul.Application.Interfaces.Services;
using WordSoulApi.Controllers;

namespace WordSoul.Tests.Controllers;

public sealed class LearningSessionControllerTests
{
    [Fact]
    public async Task GetLearningSessionPreview_WithoutAuthenticatedUser_ReturnsUnauthorized()
    {
        var service = new Mock<ILearningSessionService>();
        var controller = CreateController(service.Object, userId: null);

        var result = await controller.GetLearningSessionPreview(1, CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(result.Result);
        service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetLearningSessionPreview_InvalidSetId_ReturnsBadRequest()
    {
        var service = new Mock<ILearningSessionService>();
        var controller = CreateController(service.Object, userId: 7);

        var result = await controller.GetLearningSessionPreview(0, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetLearningSessionPreview_ValidRequest_ReturnsOk()
    {
        var service = new Mock<ILearningSessionService>();
        var expected = new LearningSessionPreviewDto
        {
            VocabularySetId = 5,
            HasActiveSession = false,
            RemainingSwapCandidates = 3,
            CanSwap = true,
            Vocabularies = [new PreviewVocabularyItemDto { Id = 1, Word = "apple", Meaning = "táo" }]
        };
        service.Setup(x => x.GetLearningSessionPreviewAsync(7, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = CreateController(service.Object, userId: 7);

        var result = await controller.GetLearningSessionPreview(5, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
        service.VerifyAll();
    }

    [Fact]
    public async Task SwapPreviewVocabulary_ValidRequest_ReturnsOk()
    {
        var service = new Mock<ILearningSessionService>();
        var request = new SwapPreviewVocabularyRequestDto { ExcludeVocabularyIds = [1, 2, 3] };
        var expected = new SwapPreviewVocabularyResponseDto
        {
            ReplacementVocabulary = new PreviewVocabularyItemDto { Id = 4, Word = "lucid", Meaning = "minh bạch" },
            RemainingSwapCandidates = 2,
            CanSwap = true
        };
        service.Setup(x => x.SwapPreviewVocabularyAsync(7, 5, request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = CreateController(service.Object, userId: 7);

        var result = await controller.SwapPreviewVocabulary(5, request, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
        service.VerifyAll();
    }

    [Fact]
    public async Task CreateLearningSession_WithoutBody_PassesNullRequest_ForLegacyClients()
    {
        var service = new Mock<ILearningSessionService>();
        var expected = new LearningSessionDto { Id = 88, VocabularyIds = [1, 2] };
        service.Setup(x => x.CreateLearningSessionAsync(7, 5, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = CreateController(service.Object, userId: 7);

        var result = await controller.CreateLearningSession(5, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
        service.VerifyAll();
    }

    [Fact]
    public async Task CreateLearningSession_WithJsonBody_ForwardsCustomVocabularyIds()
    {
        var service = new Mock<ILearningSessionService>();
        var expected = new LearningSessionDto { Id = 89, VocabularyIds = [10, 20, 30] };
        service.Setup(x => x.CreateLearningSessionAsync(
                7,
                5,
                It.Is<CreateLearningSessionRequestDto?>(r =>
                    r != null && r.VocabularyIds != null && r.VocabularyIds.SequenceEqual(new[] { 10, 20, 30 })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = CreateController(
            service.Object,
            userId: 7,
            rawJsonBody: "{\"vocabularyIds\":[10,20,30]}");

        var result = await controller.CreateLearningSession(5, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
        service.VerifyAll();
    }

    [Fact]
    public async Task CreateLearningSession_WithMalformedJsonBody_ReturnsBadRequest()
    {
        var service = new Mock<ILearningSessionService>();
        var controller = CreateController(
            service.Object,
            userId: 7,
            rawJsonBody: "{not-valid-json");

        var result = await controller.CreateLearningSession(5, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        service.VerifyNoOtherCalls();
    }

    private static LearningSessionController CreateController(
        ILearningSessionService service,
        int? userId,
        string? rawJsonBody = null)
    {
        Claim[] claims = userId.HasValue
            ? [new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString())]
            : [];

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, userId.HasValue ? "test" : null))
        };

        if (rawJsonBody is not null)
        {
            var bytes = Encoding.UTF8.GetBytes(rawJsonBody);
            httpContext.Request.Body = new MemoryStream(bytes);
            httpContext.Request.ContentLength = bytes.Length;
            httpContext.Request.ContentType = "application/json";
        }

        return new LearningSessionController(
            service,
            Mock.Of<IUserVocabularyProgressService>(),
            NullLogger<LearningSessionController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            }
        };
    }
}
