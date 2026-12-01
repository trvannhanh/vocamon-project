using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using WordSoul.Api.Extensions;
using WordSoul.Api.Hubs;
using WordSoul.Application.DTOs.Admin;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Api.Controllers
{
    [Route("api/admin")]
    [ApiController]
    [EnableCors("AllowFrontend")]
    [Authorize(Roles = "SuperAdmin")]
    public class AdminController : ControllerBase
    {
        private readonly ISystemConfigurationService _systemConfigService;
        private readonly ICombatRulesetCatalogService _combatRulesets;
        private readonly IActivityLogService _activityLogService;
        private readonly IAdminDashboardService _dashboardService;
        private readonly IUserService _userService;
        private readonly INotificationService _notificationService;
        private readonly IEmailService _emailService;
        private readonly IHubContext<BattleHub> _battleHub;
        private readonly ILogger<AdminController> _logger;

        public AdminController(
            ISystemConfigurationService systemConfigService,
            ICombatRulesetCatalogService combatRulesets,
            IActivityLogService activityLogService,
            IAdminDashboardService dashboardService,
            IUserService userService,
            INotificationService notificationService,
            IEmailService emailService,
            IHubContext<BattleHub> battleHub,
            ILogger<AdminController> logger)
        {
            _systemConfigService = systemConfigService;
            _combatRulesets = combatRulesets;
            _activityLogService = activityLogService;
            _dashboardService = dashboardService;
            _userService = userService;
            _notificationService = notificationService;
            _emailService = emailService;
            _battleHub = battleHub;
            _logger = logger;
        }

        // GET: api/admin/setup-readiness
        [HttpGet("setup-readiness")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> GetSetupReadiness(
            [FromServices] ICleanDeployBootstrapService bootstrapService,
            CancellationToken ct = default)
        {
            var readiness = await bootstrapService.GetSetupReadinessAsync(ct);
            return Ok(readiness);
        }

        // POST: api/admin/bootstrap
        [HttpPost("bootstrap")]
        public async Task<IActionResult> RunBootstrap(
            [FromServices] ICleanDeployBootstrapService bootstrapService,
            CancellationToken ct = default)
        {
            var report = await bootstrapService.BootstrapAsync(ct);
            return Ok(report);
        }

        // GET: api/admin/dashboard
        [HttpGet("dashboard")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> GetDashboard(CancellationToken ct = default)
        {
            var stats = await _dashboardService.GetDashboardStatsAsync(ct);
            return Ok(stats);
        }

        // GET: api/admin/configurations
        [HttpGet("configurations")]
        public async Task<IActionResult> GetConfigurations()
        {
            var configs = await _systemConfigService.GetAllConfigurationsAsync();
            return Ok(configs);
        }

        // PUT: api/admin/configurations
        [HttpPut("configurations")]
        public async Task<IActionResult> UpdateConfigurations(
            [FromBody] List<UpdateSystemConfigurationDto> configurations,
            CancellationToken ct)
        {
            if (configurations == null || !configurations.Any())
            {
                return BadRequest("No configurations provided.");
            }

            try
            {
                await _systemConfigService.UpdateConfigurationsAsync(
                    configurations,
                    User.Identity?.Name ?? "SuperAdmin",
                    ct);
                return Ok(new { Message = "Configurations updated successfully." });
            }
            catch (Exception ex) when (
                ex is ArgumentException
                or InvalidOperationException
                or KeyNotFoundException)
            {
                _logger.LogWarning(
                    ex,
                    "Rejected invalid system configuration update.");
                return BadRequest(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating configurations.");
                return StatusCode(500, "An error occurred while updating configurations.");
            }
        }

        [HttpGet("combat-rulesets")]
        public async Task<IActionResult> GetCombatRulesets(CancellationToken ct)
        {
            var versions = await _combatRulesets.GetVersionsAsync(ct);
            return Ok(versions.Select(item => new CombatRulesetVersionDto
            {
                Version = item.Version,
                SnapshotDigest = item.SnapshotDigest,
                IsActive = item.IsActive,
                CreatedAtUtc = item.CreatedAtUtc,
                ActivatedAtUtc = item.ActivatedAtUtc,
                DeactivatedAtUtc = item.DeactivatedAtUtc,
                Snapshot = item.ReadVerifiedSnapshot()
            }));
        }

        [HttpPost("combat-rulesets")]
        public async Task<IActionResult> PublishCombatRuleset(
            [FromBody] PublishCombatRulesetRequestDto request,
            CancellationToken ct)
        {
            try
            {
                var published = await _combatRulesets.PublishAsync(
                    request.Snapshot,
                    User.Identity?.Name ?? "SuperAdmin",
                    ct);
                return CreatedAtAction(
                    nameof(GetCombatRulesets),
                    new { version = published.Version },
                    new { published.Version, published.SnapshotDigest });
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }

        [HttpPatch("combat-rulesets/{version}/activate")]
        public async Task<IActionResult> ActivateCombatRuleset(string version, CancellationToken ct)
        {
            try
            {
                await _combatRulesets.ActivateAsync(
                    version,
                    User.Identity?.Name ?? "SuperAdmin",
                    ct);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }

        [HttpPost("combat-rulesets/emergency-disable")]
        public async Task<IActionResult> EmergencyDisableCombatRulesets(
            [FromBody] EmergencyDisableCombatRulesetRequestDto request,
            CancellationToken ct)
        {
            try
            {
                await _combatRulesets.DisableNewMatchesAsync(
                    request.Reason,
                    User.Identity?.Name ?? "SuperAdmin",
                    ct);
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }

        // GET: api/admin/health
        [HttpGet("health")]
        public async Task<IActionResult> GetSystemHealth(
            [FromServices] WordSoulDbContext db,
            [FromServices] IConnectionMultiplexer? redis = null,
            CancellationToken ct = default)
        {
            bool dbConnected = false;
            try
            {
                dbConnected = await db.Database.CanConnectAsync(ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Health check DB ping failed.");
            }

            bool redisConfigured = redis != null;
            bool redisConnected = redis?.IsConnected ?? false;
            int activeBattles = 0;

            if (dbConnected)
            {
                activeBattles = await db.BattleSessions.CountAsync(
                    b => b.Status == BattleStatus.InProgress
                      || b.Status == BattleStatus.MatchInit
                      || b.Status == BattleStatus.Paused,
                    ct);
            }

            var processStartUtc = Process.GetCurrentProcess().StartTime.ToUniversalTime();
            var uptime = DateTime.UtcNow - processStartUtc;
            var uptimeSeconds = (long)Math.Max(0, uptime.TotalSeconds);
            var uptimeDisplay = uptime.TotalDays >= 1
                ? $"{(int)uptime.TotalDays}d {uptime.Hours}h {uptime.Minutes}m"
                : $"{uptime.Hours}h {uptime.Minutes}m";

            var overallStatus = !dbConnected
                ? "Unhealthy"
                : (redisConfigured && !redisConnected ? "Degraded" : "Healthy");

            return Ok(new
            {
                Status = overallStatus,
                Uptime = uptimeDisplay,
                UptimeSeconds = uptimeSeconds,
                Database = dbConnected ? "Connected" : "Disconnected",
                Redis = !redisConfigured ? "NotConfigured" : (redisConnected ? "Connected" : "Disconnected"),
                ActiveBattles = activeBattles,
                Timestamp = DateTime.UtcNow
            });
        }

        // POST: api/admin/maintenance/redis-flush
        [HttpPost("maintenance/redis-flush")]
        public async Task<IActionResult> FlushRedis(
            [FromServices] IConnectionMultiplexer? redis = null)
        {
            if (redis == null || !redis.IsConnected)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    Message = "Redis is currently unavailable; cache flush skipped.",
                    DeletedKeysCount = 0
                });
            }

            var db = redis.GetDatabase();
            var deletedCount = 0;

            try
            {
                foreach (var endpoint in redis.GetEndPoints())
                {
                    var server = redis.GetServer(endpoint);
                    if (!server.IsConnected) continue;

                    var batch = new List<RedisKey>(100);
                    await foreach (var key in server.KeysAsync(database: db.Database, pattern: "wordsoul:*"))
                    {
                        batch.Add(key);
                        if (batch.Count >= 100)
                        {
                            deletedCount += (int)await db.KeyDeleteAsync(batch.ToArray());
                            batch.Clear();
                        }
                    }

                    if (batch.Count > 0)
                    {
                        deletedCount += (int)await db.KeyDeleteAsync(batch.ToArray());
                    }
                }

                _logger.LogInformation("SuperAdmin flushed {Count} Redis keys matching wordsoul:*.", deletedCount);
                return Ok(new
                {
                    Message = $"Redis cache flushed ({deletedCount} key(s) removed).",
                    DeletedKeysCount = deletedCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Redis key scan/delete failed during maintenance flush.");
                return StatusCode(StatusCodes.Status502BadGateway, new
                {
                    Message = $"Redis flush failed: {ex.Message}",
                    DeletedKeysCount = deletedCount
                });
            }
        }

        // POST: api/admin/maintenance/db-cleanup
        [HttpPost("maintenance/db-cleanup")]
        public async Task<IActionResult> CleanupDatabase(
            [FromServices] WordSoulDbContext db,
            CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            var cutoff = now.AddDays(-365);

            var expiredUsers = await db.Users
                .Where(u => u.RefreshToken != null && u.RefreshTokenExpiryTime != null && u.RefreshTokenExpiryTime < now)
                .ToListAsync(ct);

            foreach (var user in expiredUsers)
            {
                user.RefreshToken = null;
                user.RefreshTokenExpiryTime = null;
            }

            var oldSystemLogs = await db.SystemLogs
                .Where(l => l.Timestamp < cutoff)
                .Take(1000)
                .ToListAsync(ct);
            db.SystemLogs.RemoveRange(oldSystemLogs);

            var oldActivityLogs = await db.ActivityLogs
                .Where(l => l.Timestamp < cutoff)
                .Take(1000)
                .ToListAsync(ct);
            db.ActivityLogs.RemoveRange(oldActivityLogs);

            await db.SaveChangesAsync(ct);

            _logger.LogInformation(
                "SuperAdmin DB cleanup finished: tokens={Tokens}, systemLogs={SystemLogs}, activityLogs={ActivityLogs}",
                expiredUsers.Count, oldSystemLogs.Count, oldActivityLogs.Count);

            return Ok(new
            {
                Message = $"Cleanup completed ({expiredUsers.Count} expired tokens cleared, {oldSystemLogs.Count} system logs and {oldActivityLogs.Count} activity logs removed).",
                ClearedExpiredTokens = expiredUsers.Count,
                DeletedSystemLogs = oldSystemLogs.Count,
                DeletedActivityLogs = oldActivityLogs.Count
            });
        }

        // GET: api/admin/logs
        [HttpGet("logs")]
        public async Task<IActionResult> GetLogs(
            [FromQuery] string? action = null,
            [FromQuery] int? userId = null,
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken ct = default)
        {
            var (items, total) = await _activityLogService.GetAdminLogsAsync(
                action, userId, from, to, pageNumber, pageSize, ct);

            return Ok(new
            {
                Items = items,
                TotalCount = total,
                PageNumber = pageNumber,
                PageSize = pageSize,
            });
        }

        // PATCH: api/admin/users/{id}/balance
        [HttpPatch("users/{id}/balance")]
        public async Task<IActionResult> AdjustUserBalance(int id, [FromBody] AdjustBalanceDto dto, CancellationToken ct = default)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var result = await _userService.AdjustUserBalanceAsync(id, dto, ct);
                return Ok(result);
            }
            catch (KeyNotFoundException)
            {
                return NotFound($"User with ID {id} not found.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adjusting balance for user {UserId}", id);
                return StatusCode(500, "An error occurred while adjusting the balance.");
            }
        }

        // POST: api/admin/notifications/broadcast
        [HttpPost("notifications/broadcast")]
        public async Task<IActionResult> BroadcastNotification(
            [FromBody] BroadcastNotificationDto dto,
            CancellationToken ct = default)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var adminUserId = User.GetUserId();
                var result = await _notificationService.BroadcastAsync(dto, adminUserId, ct);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error broadcasting notification");
                return StatusCode(500, "An error occurred while sending the broadcast.");
            }
        }

        public class TestEmailDto
        {
            [Required]
            [EmailAddress]
            public string ToEmail { get; set; } = string.Empty;
        }

        // POST: api/admin/test-email
        [HttpPost("test-email")]
        public async Task<IActionResult> TestEmail([FromBody] TestEmailDto dto)
        {
            try
            {
                var htmlContent = @"
                    <div style='font-family: Arial, sans-serif; padding: 20px; text-align: center;'>
                        <h2 style='color: #4F46E5;'>🎉 Chào mừng đến với Vocamon!</h2>
                        <p>Đây là email test xác nhận tính năng SendGrid của hệ thống hoạt động bình thường.</p>
                        <p>Chúc bạn một ngày học tập vui vẻ!</p>
                    </div>";

                await _emailService.SendEmailAsync(dto.ToEmail, "Test tính năng gửi Email từ Vocamon", htmlContent);
                return Ok(new { Message = $"Test email sent successfully to {dto.ToEmail}" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending test email");
                return StatusCode(500, $"Error sending email: {ex.Message}");
            }
        }

        // GET: api/admin/pvp/leaderboard?top=50
        [HttpGet("pvp/leaderboard")]
        public async Task<IActionResult> GetPvpLeaderboard(
            [FromQuery] int top = 50,
            CancellationToken ct = default)
        {
            if (top < 1 || top > 200) top = 50;
            var result = await _dashboardService.GetPvpLeaderboardAsync(top, ct);
            return Ok(result);
        }

        // GET: api/admin/users/{id}/learning-progress
        [HttpGet("users/{id:int}/learning-progress")]
        public async Task<IActionResult> GetUserLearningProgress(
            int id,
            CancellationToken ct = default)
        {
            var result = await _dashboardService.GetUserLearningProgressAsync(id, ct);
            return Ok(result);
        }

        // GET: api/admin/analytics/sessions?days=30
        [HttpGet("analytics/sessions")]
        public async Task<IActionResult> GetSessionAnalytics(
            [FromQuery] int days = 30,
            CancellationToken ct = default)
        {
            if (days < 1 || days > 365) days = 30;
            var result = await _dashboardService.GetSessionAnalyticsAsync(days, ct);
            return Ok(result);
        }

        // GET: api/admin/users/{userId}/review-history?page=1&pageSize=30&from=&to=
        [HttpGet("users/{userId:int}/review-history")]
        public async Task<IActionResult> GetUserReviewHistory(
            int userId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 30,
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            CancellationToken ct = default)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 30;
            var result = await _dashboardService.GetUserReviewHistoryAsync(userId, page, pageSize, from, to, ct);
            return Ok(result);
        }

        // GET: api/admin/battles?page=1&pageSize=20&userId=&type=&status=
        [HttpGet("battles")]
        public async Task<IActionResult> GetBattleSessions(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] int? userId = null,
            [FromQuery] string? type = null,
            [FromQuery] string? status = null,
            CancellationToken ct = default)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;
            var result = await _dashboardService.GetBattleSessionsAsync(page, pageSize, userId, type, status, ct);
            return Ok(result);
        }

        // GET: api/admin/battles/{sessionId}
        [HttpGet("battles/{sessionId:int}")]
        public async Task<IActionResult> GetBattleReplay(int sessionId, CancellationToken ct = default)
        {
            var result = await _dashboardService.GetBattleReplayAsync(sessionId, ct);
            if (result == null) return NotFound($"Battle session {sessionId} not found.");
            return Ok(result);
        }

        // POST: api/admin/battles/{sessionId}/abandon
        [HttpPost("battles/{sessionId:int}/abandon")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> AbandonBattle(int sessionId, CancellationToken ct = default)
        {
            var abandoned = await _dashboardService.AbandonBattleAsync(sessionId, ct);
            if (!abandoned)
                return BadRequest($"Battle {sessionId} is not in an active state or does not exist.");

            // Notify connected players via SignalR
            await _battleHub.Clients
                .Group($"battle-{sessionId}")
                .SendAsync("AdminForcedAbandoned",
                    new { sessionId, message = "This battle was stopped by an administrator." },
                    ct);

            _logger.LogInformation("Admin force-abandoned battle session {SessionId}", sessionId);
            return Ok(new { sessionId, status = "Abandoned" });
        }
    }
}
