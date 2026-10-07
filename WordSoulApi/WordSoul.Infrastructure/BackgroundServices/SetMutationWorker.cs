using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.Infrastructure.BackgroundServices;

public sealed class SetMutationWorker(IServiceScopeFactory scopes, ILogger<SetMutationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scanScope = scopes.CreateScope();
                var db = scanScope.ServiceProvider.GetRequiredService<WordSoulDbContext>();
                var now = DateTime.UtcNow;
                var messages = await db.SetMutationOutboxMessages.AsNoTracking()
                    .Where(m => (m.M03DispatchedAtUtc == null || m.M04DispatchedAtUtc == null) &&
                        (m.RetryAtUtc == null || m.RetryAtUtc <= now))
                    .OrderBy(m => m.OccurredAtUtc).Take(100).Select(m => m.EventId).ToListAsync(stoppingToken);
                foreach (var eventId in messages)
                {
                    try
                    {
                        using var scope = scopes.CreateScope();
                        await scope.ServiceProvider.GetRequiredService<SetMutationDeliveryService>().DeliverAsync(eventId, stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
                    catch { logger.LogWarning("Set mutation delivery pending for event {EventId}", eventId); }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch { logger.LogWarning("Set mutation outbox scan unavailable"); }
            try { await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
        }
    }
}
