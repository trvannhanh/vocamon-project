using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using WordSoul.Api.Controllers;
using WordSoul.Api.Hubs;
using WordSoul.Api.Options;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Tests.Controllers;

public class M08ModeBoundaryTests
{
    [Fact]
    public void PveController_DependsOnlyOnRestAndHistoryBoundaries()
    {
        var parameterTypes = typeof(ArenaBattleController).GetConstructors().Single()
            .GetParameters().Select(parameter => parameter.ParameterType).ToArray();

        parameterTypes.Should().Contain(typeof(IPveMatchService));
        parameterTypes.Should().Contain(typeof(IMatchHistoryService));
        parameterTypes.Should().NotContain(typeof(IPvpMatchService));
        parameterTypes.Should().NotContain(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IHubContext<>));
    }

    [Fact]
    public void BattleHub_ExposesOnlyPvpCommands()
    {
        var serviceTypes = typeof(BattleHub).GetConstructors().Single()
            .GetParameters().Select(parameter => parameter.ParameterType).ToArray();
        var declaredMethods = typeof(BattleHub).GetMethods()
            .Where(method => method.DeclaringType == typeof(BattleHub))
            .Select(method => method.Name).ToArray();

        serviceTypes.Should().Contain(typeof(IPvpMatchService));
        serviceTypes.Should().NotContain(typeof(IPveMatchService));
        declaredMethods.Should().NotContain("PlayerReady");
        declaredMethods.Should().NotContain("SubmitAnswer");
        declaredMethods.Should().Contain("PlayerReadyPvP");
        declaredMethods.Should().Contain("SubmitPvpAnswer");
    }

    [Fact]
    public void PvpApi_ReturnsServiceUnavailableWhenPhaseDFlagIsOff()
    {
        var controller = new PvpController(
            Mock.Of<IPvpMatchService>(),
            Mock.Of<IMatchmakingQueueService>(),
            Mock.Of<IHubContext<BattleHub>>(),
            Options.Create(new BattleFeatureOptions { PvpRealtimeEnabled = false }),
            NullLogger<PvpController>.Instance);
        var actionContext = new ActionContext(
            new DefaultHttpContext(),
            new RouteData(),
            new ControllerActionDescriptor());
        var context = new ActionExecutingContext(
            actionContext,
            [],
            new Dictionary<string, object?>(),
            controller);

        controller.OnActionExecuting(context);

        var result = context.Result.Should().BeOfType<ObjectResult>().Subject;
        result.StatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);
        var problem = result.Value.Should().BeOfType<ProblemDetails>().Subject;
        problem.Type.Should().Be("https://wordsoul.dev/problems/pvp-realtime-disabled");
    }

    [Fact]
    public void PvpApi_AllowsExecutionOnlyWhenExplicitlyEnabled()
    {
        var controller = new PvpController(
            Mock.Of<IPvpMatchService>(),
            Mock.Of<IMatchmakingQueueService>(),
            Mock.Of<IHubContext<BattleHub>>(),
            Options.Create(new BattleFeatureOptions { PvpRealtimeEnabled = true }),
            NullLogger<PvpController>.Instance);
        var context = new ActionExecutingContext(
            new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()),
            [],
            new Dictionary<string, object?>(),
            controller);

        controller.OnActionExecuting(context);

        context.Result.Should().BeNull();
    }
}
