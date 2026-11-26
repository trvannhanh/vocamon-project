using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WordSoul.Application.DTOs.SRS;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Services.SRS;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.BackgroundServices
{
    public class NotificationBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<NotificationBackgroundService> _logger;
        private readonly ConcurrentDictionary<int, DateTime> _activeScheduleSnapshots = new();

        private readonly string[] _reviewMessages = new[]
        {
            "Cấp báo! Bộ não sắp quên {0} từ vựng này rồi!",
            "Vocamon của bạn đang đói, hãy ôn {0} từ vựng để cho chúng ăn nào!",
            "Bạn có {0} từ cần ôn tập. Đừng để công sức học đổ sông đổ biển nhé!",
            "Chỉ mất vài phút để ôn lại {0} từ. Vào học ngay để duy trì phong độ!"
        };
        private readonly Random _random = new();

        public NotificationBackgroundService(IServiceProvider serviceProvider, ILogger<NotificationBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var context = scope.ServiceProvider.GetRequiredService<WordSoulDbContext>();
                        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
                        var scheduleSignalPolicy = scope.ServiceProvider.GetService<ReviewScheduleSignalPolicy>()
                            ?? new ReviewScheduleSignalPolicy();

                        var now = DateTime.UtcNow;
                        var currentHour = now.Hour;

                        var eligibleActiveUsers = await context.Users
                            .AsNoTracking()
                            .Where(u => u.IsActive && (u.PreferredStudyHour ?? 13) == currentHour)
                            .Select(u => u.Id)
                            .ToListAsync(stoppingToken);

                        if (eligibleActiveUsers.Count > 0)
                        {
                            var progressSummaries = await context.UserVocabularyProgresses
                                .AsNoTracking()
                                .Where(p => eligibleActiveUsers.Contains(p.UserId)
                                         && p.MemoryState != "New"
                                         && p.FirstLearnedAt != null)
                                .GroupBy(p => p.UserId)
                                .Select(g => new
                                {
                                    UserId = g.Key,
                                    DueCount = g.Count(p => p.NextReviewTime <= now),
                                    OverdueCount = g.Count(p => p.NextReviewTime < now.Date),
                                    NextDueAtUtc = g.Where(p => p.NextReviewTime > now)
                                        .OrderBy(p => p.NextReviewTime)
                                        .Select(p => (DateTime?)p.NextReviewTime)
                                        .FirstOrDefault()
                                })
                                .ToListAsync(stoppingToken);

                            foreach (var summary in progressSummaries)
                            {
                                _activeScheduleSnapshots.TryGetValue(summary.UserId, out var activeSnapshotUtc);
                                DateTime? activeSnapshot = activeSnapshotUtc == default ? null : activeSnapshotUtc;

                                var signal = new ReviewScheduleChangedSignal(
                                    Guid.NewGuid(),
                                    summary.UserId,
                                    now,
                                    summary.DueCount,
                                    summary.OverdueCount,
                                    summary.DueCount == 0 ? null : summary.NextDueAtUtc ?? now);

                                var decision = scheduleSignalPolicy.Evaluate(signal, activeSnapshot);
                                if (decision.ActivateSnapshot)
                                {
                                    _activeScheduleSnapshots[summary.UserId] = now;
                                }

                                if (decision.CancelPendingReminders)
                                {
                                    var staleReminders = await context.Notifications
                                        .Where(n => n.UserId == summary.UserId
                                                 && n.Type == NotificationType.Review
                                                 && !n.IsRead)
                                        .ToListAsync(stoppingToken);

                                    if (staleReminders.Count > 0)
                                    {
                                        foreach (var reminder in staleReminders)
                                            reminder.IsRead = true;
                                        await context.SaveChangesAsync(stoppingToken);
                                    }
                                    continue;
                                }

                                if (!decision.ActivateSnapshot || summary.DueCount <= 0)
                                    continue;

                                var existing = await context.Notifications
                                    .AnyAsync(n => n.UserId == summary.UserId
                                                && n.Type == NotificationType.Review
                                                && !n.IsRead
                                                && n.CreatedAt > now.AddHours(-1), stoppingToken);

                                if (!existing)
                                {
                                    string template = _reviewMessages[_random.Next(_reviewMessages.Length)];
                                    string message = string.Format(template, summary.DueCount);
                                    string actionUrl = "/home";
                                    await notificationService.CreateNotificationAsync(
                                        summary.UserId,
                                        "Ôn tập từ vựng",
                                        message,
                                        NotificationType.Review,
                                        actionUrl);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while generating notifications");
                }

                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }
    }
}
