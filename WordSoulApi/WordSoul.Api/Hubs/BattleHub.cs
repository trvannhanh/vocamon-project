using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using WordSoul.Application.DTOs.Battle;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Api.Options;

namespace WordSoul.Api.Hubs
{
    /// <summary>
    /// SignalR Hub reserved for PvP realtime matches.
    /// </summary>
    [Authorize]
    public class BattleHub : Hub
    {
        private readonly IPvpMatchService _pvp;
        private readonly ILogger<BattleHub> _logger;
        private readonly BattleFeatureOptions _features;

        public BattleHub(
            IPvpMatchService pvp,
            IOptions<BattleFeatureOptions> features,
            ILogger<BattleHub> logger)
        {
            _pvp = pvp;
            _features = features.Value;
            _logger = logger;
        }

        // ── Helpers ─────────────────────────────────────────────────────────

        private int GetUserId() =>
            int.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private static string RoomGroup(int sessionId) => $"battle-{sessionId}";

        private void EnsurePvpEnabled()
        {
            if (!_features.PvpRealtimeEnabled)
                throw new HubException("PVP_REALTIME_DISABLED");
        }

        // ═══════════════════════════════════════════════════════════
        // PvP – Player vs Player
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Player vào phòng PvP. Khi cả 2 ready → BattleStarted gửi tới cả 2 connection.
        /// </summary>
        public async Task PlayerReadyPvP(int battleSessionId)
        {
            EnsurePvpEnabled();
            var userId = GetUserId();
            await Groups.AddToGroupAsync(Context.ConnectionId, RoomGroup(battleSessionId));
            _logger.LogInformation("User {U} joined BattleHub room {S} (PvP)", userId, battleSessionId);

            var result = await _pvp.StartPvpBattleAsync(battleSessionId, userId, Context.ConnectionId);

            if (result == null)
            {
                // Chưa đủ 2 người – thông báo cho người vừa vào biết đang chờ
                await Clients.Caller.SendAsync("WaitingOpponent", new { message = "Đang chờ đối thủ vào phòng..." });
            }
            else
            {
                // Cả 2 đã sẵn sàng. Caller là người trigger.
                if (result.CallerIsChallenger)
                {
                    // P1 là người trigger (caller)
                    result.IsP1 = true;
                    await Clients.Caller.SendAsync("BattleStarted", result);

                    // Gửi đến P2
                    if (!string.IsNullOrEmpty(result.P2ConnectionId))
                    {
                        result.IsP1 = false;
                        await Clients.Client(result.P2ConnectionId).SendAsync("BattleStarted", result);
                    }
                }
                else
                {
                    // P2 là người trigger (caller)
                    result.IsP1 = false;
                    await Clients.Caller.SendAsync("BattleStarted", result);

                    // Gửi đến P1
                    if (!string.IsNullOrEmpty(result.P1ConnectionId))
                    {
                        result.IsP1 = true;
                        await Clients.Client(result.P1ConnectionId).SendAsync("BattleStarted", result);
                    }
                }
            }
        }

        /// <summary>
        /// Player gửi câu trả lời PvP. Server buffer, khi đủ 2 bên mới resolve round.
        /// </summary>
        public async Task SubmitPvpAnswer(SubmitRoundAnswerDto dto)
        {
            EnsurePvpEnabled();
            var userId = GetUserId();
            var result = await _pvp.SubmitPvpAnswerAsync(dto, userId);

            if (result == null)
            {
                // Chưa đủ 2 bên – báo waiting cho người submit trước
                await Clients.Caller.SendAsync("WaitingOpponent", new { message = "Đang chờ đối thủ trả lời..." });
                return;
            }

            // Cả 2 đã submit → broadcast kết quả round
            await Clients.Group(RoomGroup(dto.BattleSessionId))
                .SendAsync("RoundResult", result.RoundResult);

            if (result.BattleEnded != null)
            {
                await Clients.Group(RoomGroup(dto.BattleSessionId))
                    .SendAsync("BattleEnded", result.BattleEnded);
                return;
            }

            // Gửi câu hỏi tiếp theo sau 2.5 giây
            await Task.Delay(2500);
            if (result.NextQuestion != null)
            {
                await Clients.Group(RoomGroup(dto.BattleSessionId))
                    .SendAsync("NextQuestion", result.NextQuestion);
            }
        }

        // ═══════════════════════════════════════════════════════════
        // Disconnect Handling
        // ═══════════════════════════════════════════════════════════

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            _logger.LogWarning("BattleHub client {C} disconnected: {E}",
                Context.ConnectionId, exception?.Message);

            if (!_features.PvpRealtimeEnabled)
            {
                await base.OnDisconnectedAsync(exception);
                return;
            }

            // Mất kết nối là gián đoạn có thể phục hồi, không phải đầu hàng.
            var lifecycle = await _pvp.PausePvpBattleAsync(Context.ConnectionId);
            if (lifecycle != null)
            {
                await Clients.Group(RoomGroup(lifecycle.BattleSessionId))
                    .SendAsync("MatchLifecycleChanged", lifecycle);

                _logger.LogInformation(
                    "PvP session {S} changed to {State} after disconnect.",
                    lifecycle.BattleSessionId, lifecycle.LifecycleState);
            }

            await base.OnDisconnectedAsync(exception);
        }
    }
}
