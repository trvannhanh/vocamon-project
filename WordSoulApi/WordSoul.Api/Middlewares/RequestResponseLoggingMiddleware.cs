using System.Diagnostics;
using Microsoft.AspNetCore.Routing;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.BackgroundServices;

namespace WordSoul.Api.Middlewares;

// Bodies, headers, query strings and IP addresses are never captured.
public sealed class RequestResponseLoggingMiddleware(
    RequestDelegate next,
    ILogger<RequestResponseLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, SystemLogQueue logQueue)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await next(context);
        }
        finally
        {
            stopwatch.Stop();
            try
            {
                await logQueue.EnqueueAsync(new SystemLog
                {
                    Timestamp = DateTime.UtcNow,
                    Method = context.Request.Method,
                    Path = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "[unmatched]",
                    StatusCode = context.Response.StatusCode,
                    DurationMs = stopwatch.ElapsedMilliseconds
                }, context.RequestAborted);
            }
            catch
            {
                logger.LogWarning("Could not enqueue request metadata log");
            }
        }
    }
}
