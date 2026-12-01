using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using WordSoul.Application.DTOs.Battle;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Api.Extensions;
using WordSoul.Api.Hubs;
using WordSoul.Api.Options;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Api.Controllers
{
    /// <summary>
    /// REST API cho PvP Battle.
    /// Flow Room Code: POST /rooms → chia sẻ roomCode → Opponent POST /rooms/join → cả 2 kết nối /battleHub → PlayerReadyPvP.
    /// Flow Matchmaking: POST /matchmaking-queue → server ghép cặp → MatchFound (SignalR) → PlayerReadyPvP.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/pvp")]
    public class PvpController : ControllerBase, IActionFilter
    {
        private readonly IPvpMatchService _pvp;
        private readonly IMatchmakingQueueService _queue;
        private readonly IHubContext<BattleHub> _hubContext;
        private readonly ILogger<PvpController> _logger;
        private readonly BattleFeatureOptions _features;

        public PvpController(
            IPvpMatchService pvp,
            IMatchmakingQueueService queue,
            IHubContext<BattleHub> hubContext,
            IOptions<BattleFeatureOptions> features,
            ILogger<PvpController> logger)
        {
            _pvp = pvp;
            _queue = queue;
            _hubContext = hubContext;
            _features = features.Value;
            _logger = logger;
        }

        private int GetUserId() =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        public void OnActionExecuting(ActionExecutingContext context)
        {
            if (!_features.PvpRealtimeEnabled)
            {
                context.Result = new ObjectResult(new ProblemDetails
                {
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Title = "PvP realtime is not available",
                    Detail = "PvP realtime is reserved for Phase D. PvE solo remains available over REST.",
                    Type = "https://wordsoul.dev/problems/pvp-realtime-disabled"
                })
                {
                    StatusCode = StatusCodes.Status503ServiceUnavailable
                };
            }
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
        }

        // ═══════════════════════════════════════════════════
        // ROOM CODE FLOW
        // ═══════════════════════════════════════════════════

        /// <summary>Tạo phòng PvP. Trả về { sessionId, roomCode }.</summary>
        [HttpPost("rooms")]
        public async Task<IActionResult> Create([FromBody] CreatePvpSessionDto dto)
        {
            try
            {
                var result = await _pvp.CreatePvpSessionAsync(dto, GetUserId());
                return Created($"/api/pvp/rooms/{result.SessionId}", result);
            }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        }

        /// <summary>
        /// Người chơi B vào phòng bằng roomCode + chọn 3 pet.
        /// Sau khi join thành công, server notify P1 qua SignalR "OpponentJoined".
        /// </summary>
        [HttpPost("rooms/join")]
        public async Task<IActionResult> Join([FromBody] JoinPvpSessionDto dto)
        {
            try
            {
                // Người chơi B vào phòng bằng roomCode + chọn 3 pet.
                var (sessionId, p1UserId) = await _pvp.JoinPvpSessionAsync(dto, GetUserId());

                // Lấy thông tin người chơi B
                var opponentName = User.FindFirstValue(ClaimTypes.Name)
                    ?? User.FindFirstValue(ClaimTypes.Email)
                    ?? "Opponent";

                // Lấy thông tin rating của người chơi B
                var rating = await _pvp.GetPvpRatingAsync(GetUserId());

                // Gửi thông tin người chơi B cho người chơi A
                await _hubContext.Clients
                    .Group($"battle-{sessionId}")
                    .SendAsync("OpponentJoined", new OpponentJoinedDto
                    {
                        OpponentName = opponentName,
                        AvatarUrl = null,
                        OpponentRating = rating?.PvpRating ?? 1000
                    });

                return Ok(new { sessionId });
            }
            catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        }

        // ═══════════════════════════════════════════════════
        // MATCHMAKING QUEUE FLOW
        // ═══════════════════════════════════════════════════

        /// <summary>
        /// Vào hàng chờ matchmaking ELO-based.
        /// Client cần kết nối BattleHub trước rồi gửi ConnectionId trong body.
        /// Server sẽ push "MatchFound" qua SignalR khi ghép được cặp.
        /// </summary>
        [HttpPost("matchmaking-queue")]
        [EnableRateLimiting(RateLimitingExtensions.MatchmakingJoin)] // 10 req/min per userId — prevent queue spam
        public async Task<IActionResult> JoinQueue([FromBody] JoinQueueDto dto)
        {
            var userId = GetUserId();

            var validation = BattleFormationPolicy.Validate(dto.SelectedPetIds);
            if (!validation.IsValid)
            {
                var code = validation.Failure == BattleFormationFailure.DuplicatePet
                    ? ErrorCodes.DuplicatePetInFormation
                    : validation.Failure == BattleFormationFailure.SlotCount
                        ? ErrorCodes.FormationSlotCountInvalid
                        : ErrorCodes.PetNotEligible;
                throw new BattleFormationException(
                    code,
                    "The matchmaking formation must contain three distinct eligible pet identifiers.",
                    BattleType.PvP,
                    validation.InvalidCatalogPetIds);
            }

            // Kiểm tra ConnectionId
            if (string.IsNullOrWhiteSpace(dto.ConnectionId))
                return BadRequest(new { error = "ConnectionId không hợp lệ. Hãy kết nối BattleHub trước." });

            // Lấy thông tin rating của người chơi
            var rating = await _pvp.GetPvpRatingAsync(userId);
            var pvpRating = rating?.PvpRating ?? 1000;

            // Thêm người chơi vào hàng chờ
            var queueId = _queue.Enqueue(userId, pvpRating, dto.ConnectionId, dto.SelectedPetIds);

            _logger.LogInformation("User {U} (ELO {R}) joined matchmaking queue. QueueId={Q}", userId, pvpRating, queueId);

            return Created($"/api/pvp/matchmaking-queue/{queueId}", new QueueJoinedDto { QueueId = queueId, Status = "queued" });
        }

        /// <summary>Rút khỏi hàng chờ matchmaking.</summary>
        [HttpDelete("matchmaking-queue/{queueId}")]
        public IActionResult LeaveQueue(string queueId)
        {
            var removed = _queue.Dequeue(queueId);
            if (!removed)
                return NotFound(new { error = "Không tìm thấy trong hàng chờ." });

            _logger.LogInformation("User {U} left matchmaking queue. QueueId={Q}", GetUserId(), queueId);
            return NoContent();
        }

        // ═══════════════════════════════════════════════════
        // RATING
        // ═══════════════════════════════════════════════════

        /// <summary>Lấy thông tin ELO/Rating của user hiện tại.</summary>
        [HttpGet("ratings/me")]
        public async Task<IActionResult> GetRating()
        {
            var rating = await _pvp.GetPvpRatingAsync(GetUserId());
            if (rating == null) return NotFound();
            return Ok(rating);
        }

        /// <summary>Lấy thông tin ELO/Rating của user theo ID.</summary>
        [HttpGet("ratings/{userId:int}")]
        public async Task<IActionResult> GetRatingById(int userId)
        {
            var rating = await _pvp.GetPvpRatingAsync(userId);
            if (rating == null) return NotFound();
            return Ok(rating);
        }

        /// <summary>Lấy danh sách các phòng PvP custom đang ở trạng thái chờ (Waiting).</summary>
        [HttpGet("rooms")]
        public async Task<IActionResult> GetWaitingRooms()
        {
            var rooms = await _pvp.GetWaitingPvpRoomsAsync();
            return Ok(rooms);
        }

        /// <summary>Lấy bảng xếp hạng ELO PvP.</summary>
        [HttpGet("leaderboard")]
        public async Task<IActionResult> GetLeaderboard([FromQuery] int top = 50)
        {
            var leaderboard = await _pvp.GetPvpLeaderboardAsync(top);
            return Ok(leaderboard);
        }
    }
}
