using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.BackgroundServices;

public sealed class MatchExpirationWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<MatchExpirationWorker> logger) : BackgroundService
{
    private static readonly TimeSpan ScanInterval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(ScanInterval);
        do
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IMatchExpirationService>();
                var count = await service.ExpireDueMatchesAsync(stoppingToken);
                if (count > 0)
                    logger.LogInformation("Expired {MatchCount} stale match sessions.", count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to expire stale match sessions.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
