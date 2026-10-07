using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.Infrastructure.BackgroundServices;

public sealed class LearningSessionCompletionWorker(IServiceScopeFactory scopes,
    ILogger<LearningSessionCompletionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<WordSoulDbContext>();
                var now = DateTime.UtcNow;
                var events = await db.LearningSessionCompletedOutboxMessages.AsNoTracking()
                    .Where(m => (m.QuestDispatchedAtUtc == null || m.GymDispatchedAtUtc == null) &&
                        (m.RetryAtUtc == null || m.RetryAtUtc <= now))
                    .OrderBy(m => m.OccurredAtUtc).Take(50).Select(m => m.EventId).ToListAsync(stoppingToken);
                foreach (var id in events)
                {
                    try
                    {
                        using var deliveryScope = scopes.CreateScope();
                        await deliveryScope.ServiceProvider.GetRequiredService<LearningSessionCompletionDeliveryService>()
                            .DeliverAsync(id, stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
                    catch { logger.LogWarning("Session completion delivery pending for event {EventId}", id); }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch { logger.LogWarning("Session completion outbox scan unavailable"); }
            try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
        }
    }
}
