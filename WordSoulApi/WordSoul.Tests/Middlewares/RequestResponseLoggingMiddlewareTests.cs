using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using WordSoul.Api.Errors;
using WordSoul.Api.Middlewares;
using WordSoul.Infrastructure.BackgroundServices;

namespace WordSoul.Tests.Middlewares;

public sealed class RequestResponseLoggingMiddlewareTests
{
    [Theory]
    [InlineData("/api/auth/login")]
    [InlineData("/api/vocabulary-sets/ai-preview")]
    [InlineData("/api/pronunciation/assess")]
    public async Task CapturesOnlyMetadataAndLeavesBodiesUntouched(string path)
    {
        var context = CreateHttpContext(path);
        context.SetEndpoint(new RouteEndpoint(_ => Task.CompletedTask,
            RoutePatternFactory.Parse(path), 0, EndpointMetadataCollection.Empty, "test"));
        context.Request.Method = "POST";
        context.Request.ContentType = "application/json";
        context.Request.Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("synthetic-request-canary"));
        context.Request.Headers.Authorization = "synthetic-header-canary";
        context.Request.QueryString = new QueryString("?token=synthetic-query-canary");
        context.Connection.RemoteIpAddress = System.Net.IPAddress.Loopback;
        var requestStream = context.Request.Body;
        var responseStream = context.Response.Body;
        var queue = new SystemLogQueue();
        var middleware = new RequestResponseLoggingMiddleware(async http =>
        {
            Assert.Equal(0, http.Request.Body.Position);
            using var reader = new StreamReader(http.Request.Body, leaveOpen: true);
            Assert.Equal("synthetic-request-canary", await reader.ReadToEndAsync());
            await http.Response.WriteAsync("synthetic-response-canary");
        }, NullLogger<RequestResponseLoggingMiddleware>.Instance);

        await middleware.InvokeAsync(context, queue);

        Assert.Same(requestStream, context.Request.Body);
        Assert.Same(responseStream, context.Response.Body);
        responseStream.Position = 0;
        using var responseReader = new StreamReader(responseStream, leaveOpen: true);
        Assert.Equal("synthetic-response-canary", await responseReader.ReadToEndAsync());
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using var logs = queue.DequeueAsync(timeout.Token).GetAsyncEnumerator();
        Assert.True(await logs.MoveNextAsync());
        var log = logs.Current;
        Assert.Equal("POST", log.Method);
        Assert.Equal(path, log.Path);
        Assert.Null(log.RequestPayload);
        Assert.Null(log.ResponsePayload);
        Assert.Null(log.IpAddress);
        Assert.Null(log.UserId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DoesNotCaptureSensitiveValuesInRouteOrUnmatchedPath(bool matched)
    {
        var context = CreateHttpContext("/api/reset/synthetic-secret-in-path");
        if (matched) context.SetEndpoint(new RouteEndpoint(_ => Task.CompletedTask,
            RoutePatternFactory.Parse("/api/reset/{token}"), 0, EndpointMetadataCollection.Empty, "reset"));
        var queue = new SystemLogQueue();
        await new RequestResponseLoggingMiddleware(_ => Task.CompletedTask,
            NullLogger<RequestResponseLoggingMiddleware>.Instance).InvokeAsync(context, queue);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using var logs = queue.DequeueAsync(timeout.Token).GetAsyncEnumerator();
        Assert.True(await logs.MoveNextAsync());
        Assert.Equal(matched ? "/api/reset/{token}" : "[unmatched]", logs.Current.Path);
    }

    [Fact]
    public async Task RestoresResponseStreamBeforeOuterStatusCodePageWrites()
    {
        var context = CreateHttpContext("/");
        var originalBody = context.Response.Body;
        var middleware = new RequestResponseLoggingMiddleware(
            next: _ =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            },
            NullLogger<RequestResponseLoggingMiddleware>.Instance);

        await middleware.InvokeAsync(context, new SystemLogQueue());

        Assert.Same(originalBody, context.Response.Body);

        await ApiProblemDetails.WriteAsync(
            context,
            ApiProblemDetails.CreateForStatus(
                context,
                StatusCodes.Status404NotFound));

        context.Response.Body.Position = 0;
        using var json = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal(
            "RESOURCE_NOT_FOUND",
            json.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task RestoresResponseStreamWhenDownstreamThrows()
    {
        var context = CreateHttpContext("/api/failing");
        var originalBody = context.Response.Body;
        var expectedException = new InvalidOperationException("boom");
        var middleware = new RequestResponseLoggingMiddleware(
            _ => Task.FromException(expectedException),
            NullLogger<RequestResponseLoggingMiddleware>.Instance);

        var actualException = await Assert.ThrowsAsync<InvalidOperationException>(
            () => middleware.InvokeAsync(context, new SystemLogQueue()));

        Assert.Same(expectedException, actualException);
        Assert.Same(originalBody, context.Response.Body);

        await context.Response.WriteAsync("outer middleware can still write");
        Assert.True(context.Response.Body.Length > 0);
    }

    private static DefaultHttpContext CreateHttpContext(string path)
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddOptions();
        serviceCollection.AddProblemDetails();

        var context = new DefaultHttpContext
        {
            RequestServices = serviceCollection.BuildServiceProvider()
        };
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();
        return context;
    }
}
