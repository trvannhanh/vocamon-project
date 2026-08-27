using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoulApi.Controllers;

namespace WordSoul.Tests.Controllers;

public sealed class PronunciationControllerTests
{
    [Fact]
    public void Create_attempt_keeps_accepted_multipart_body_in_memory()
    {
        var action = typeof(PronunciationController).GetMethod(
            nameof(PronunciationController.CreateAttempt));
        var limits = action!.GetCustomAttribute<RequestFormLimitsAttribute>();

        Assert.NotNull(limits);
        Assert.Equal(3 * 1024 * 1024, limits.MemoryBufferThreshold);
        Assert.Equal(3 * 1024 * 1024, limits.MultipartBodyLengthLimit);
    }

    [Fact]
    public async Task Practice_words_use_authenticated_owner_and_forward_cursor_request()
    {
        var service = new Mock<IPronunciationPracticeService>();
        var request = new GetPracticeWordsRequestDto { PageSize = 50, Cursor = "opaque" };
        var expected = new PracticeWordsPagedResponseDto { PageSize = 20 };
        service.Setup(x => x.GetWordsForPracticePageAsync(7, request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = CreateController(service.Object, userId: 7);

        var result = await controller.GetPracticeVocabularies(request, CancellationToken.None);

        Assert.Same(expected, Assert.IsType<OkObjectResult>(result.Result).Value);
        service.VerifyAll();
    }

    [Fact]
    public async Task Practice_words_without_authenticated_owner_are_unauthorized()
    {
        var service = new Mock<IPronunciationPracticeService>();
        var controller = CreateController(service.Object, userId: null);

        var result = await controller.GetPracticeVocabularies(
            new GetPracticeWordsRequestDto(), CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(result.Result);
        service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Model_playback_uses_authenticated_owner_and_returns_accepted()
    {
        var service = new Mock<IPronunciationPracticeService>();
        var request = new PronunciationModelPlaybackDto
        {
            PlaybackEventId = Guid.NewGuid(), VocabularyId = 9, PlaybackRate = .75,
            CacheHit = true, StartLatencyMs = 6
        };
        service.Setup(x => x.RecordModelPlaybackAsync(7, request, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var controller = CreateController(service.Object, userId: 7);

        var result = await controller.RecordModelPlayback(request, CancellationToken.None);

        Assert.IsType<AcceptedResult>(result);
        service.VerifyAll();
    }

    [Fact]
    public async Task Model_playback_without_authenticated_owner_is_unauthorized()
    {
        var service = new Mock<IPronunciationPracticeService>();
        var controller = CreateController(service.Object, userId: null);

        var result = await controller.RecordModelPlayback(new PronunciationModelPlaybackDto(),
            CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(result);
        service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task History_uses_authenticated_owner_and_forwards_pagination()
    {
        var service = new Mock<IPronunciationPracticeService>();
        var expected = new PronunciationHistoryPageDto
        {
            VocabularyId = 9, Kind = PronunciationHistoryKind.TechnicalFailure,
            PageNumber = 2, PageSize = 5
        };
        service.Setup(x => x.GetHistoryAsync(7, 9, PronunciationHistoryKind.TechnicalFailure,
                2, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = CreateController(service.Object, userId: 7);

        var result = await controller.GetHistory(
            9, PronunciationHistoryKind.TechnicalFailure, 2, 5, CancellationToken.None);

        Assert.Same(expected, Assert.IsType<OkObjectResult>(result.Result).Value);
        service.VerifyAll();
    }

    [Fact]
    public async Task History_without_authenticated_owner_is_unauthorized()
    {
        var service = new Mock<IPronunciationPracticeService>();
        var controller = CreateController(service.Object, userId: null);

        var result = await controller.GetHistory(
            9, PronunciationHistoryKind.All, 1, 20, CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(result.Result);
        service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Stats_uses_authenticated_owner()
    {
        var service = new Mock<IPronunciationPracticeService>();
        var expected = new PronunciationStatsDto { SampleState = PronunciationStatsSampleState.NoData };
        service.Setup(x => x.GetStatsAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        var controller = CreateController(service.Object, userId: 7);

        var result = await controller.GetStats(CancellationToken.None);

        Assert.Same(expected, Assert.IsType<OkObjectResult>(result.Result).Value);
        service.VerifyAll();
    }

    [Fact]
    public async Task Stats_without_authenticated_owner_is_unauthorized()
    {
        var service = new Mock<IPronunciationPracticeService>();
        var controller = CreateController(service.Object, userId: null);

        var result = await controller.GetStats(CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(result.Result);
        service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Trend_uses_authenticated_owner_and_forwards_window()
    {
        var service = new Mock<IPronunciationPracticeService>();
        var expected = new PronunciationTrendDto { WindowDays = 60 };
        service.Setup(x => x.GetTrendAsync(7, 60, It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        var controller = CreateController(service.Object, userId: 7);

        var result = await controller.GetTrend(60, CancellationToken.None);

        Assert.Same(expected, Assert.IsType<OkObjectResult>(result.Result).Value);
        service.VerifyAll();
    }

    [Fact]
    public async Task Trend_without_authenticated_owner_is_unauthorized()
    {
        var service = new Mock<IPronunciationPracticeService>();
        var controller = CreateController(service.Object, userId: null);

        var result = await controller.GetTrend(30, CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(result.Result);
        service.VerifyNoOtherCalls();
    }

    private static PronunciationController CreateController(IPronunciationPracticeService service, int? userId)
    {
        Claim[] claims = userId.HasValue
            ? new[] { new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString()) }
            : [];
        return new PronunciationController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, userId.HasValue ? "test" : null))
                }
            }
        };
    }
}
