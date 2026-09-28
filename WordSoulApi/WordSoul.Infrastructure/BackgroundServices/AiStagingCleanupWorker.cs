using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;

namespace WordSoul.Infrastructure.BackgroundServices;

public sealed class AiStagingCleanupWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<AiStagingCleanupWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        do
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IAiStagingGovernanceService>();
                var expired = 0;
                var purged = 0;
                long reclaimed = 0;
                AiStagingCleanupSummaryDto summary;
                do
                {
                    summary = await service.RunCleanupAsync(stoppingToken);
                    expired += summary.ExpiredDraftsCount;
                    purged += summary.PurgedDraftsCount;
                    reclaimed += summary.StorageBytesReclaimed;
                } while (summary.ExpiredDraftsCount == AiStagingGovernancePolicy.CleanupBatchSize ||
                         summary.PurgedDraftsCount == AiStagingGovernancePolicy.CleanupBatchSize);
                logger.LogInformation(
                    "AI staging cleanup expired {ExpiredCount}, purged {PurgedCount}, reclaimed {ReclaimedBytes} bytes.",
                    expired,
                    purged,
                    reclaimed);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "AI staging cleanup failed.");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        } while (!stoppingToken.IsCancellationRequested);
    }
}
