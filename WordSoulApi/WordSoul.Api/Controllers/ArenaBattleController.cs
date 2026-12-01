using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WordSoul.Application.DTOs.Battle;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Enums;

namespace WordSoul.Api.Controllers
{
    /// <summary>
    /// REST API for PvE solo matches; no realtime transport is required.
    /// Client flow: POST /api/arena/battles → POST /api/arena/battles/{sessionId}/start → POST /api/arena/battles/answers.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/arena/battles")]
    public class ArenaBattleController : ControllerBase
    {
        private readonly IPveMatchService _pve;
        private readonly IMatchHistoryService _history;
        private readonly ILogger<ArenaBattleController> _logger;

        public ArenaBattleController(
            IPveMatchService pve,
            IMatchHistoryService history,
            ILogger<ArenaBattleController> logger)
        {
            _pve = pve;
            _history = history;
            _logger = logger;
        }

        private int GetUserId() =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        /// <summary>
        /// Tạo một BattleSession mới cho Gym Battle Arena.
        /// Body: { gymLeaderId, selectedPetIds: [id1, id2, id3] }
        /// Response: { sessionId }
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Setup(
            [FromBody] StartArenaBattleRequestDto dto,
            CancellationToken ct)
        {
            try
            {
                var sessionId = await _pve.CreateSessionAsync(dto, GetUserId(), ct);
                return CreatedAtAction(nameof(GetHistoryDetail), new { sessionId }, new { sessionId });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
        }

        [HttpPost("{sessionId:int}/start")]
        public async Task<IActionResult> Start(int sessionId, CancellationToken ct)
        {
            var result = await _pve.StartBattleAsync(sessionId, GetUserId(), ct);
            return result is null
                ? NotFound(new { error = "PvE match was not found or is not available." })
                : Ok(result);
        }

        [HttpPost("answers")]
        public async Task<IActionResult> SubmitAnswer([FromBody] SubmitRoundAnswerDto dto, CancellationToken ct)
        {
            try
            {
                var result = await _pve.SubmitAnswerAsync(dto, GetUserId(), ct);
                return result is null
                    ? NotFound(new { error = "PvE match was not found or is not available." })
                    : Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { error = ex.Message });
            }
        }

        [HttpPost("{sessionId:int}/pause")]
        public async Task<IActionResult> Pause(int sessionId, CancellationToken ct)
        {
            var result = await _pve.PausePveBattleAsync(sessionId, GetUserId(), ct);
            return result is null
                ? NotFound(new { error = "PvE match was not found." })
                : Ok(result);
        }

        [HttpPost("{sessionId:int}/resume")]
        public async Task<IActionResult> Resume(int sessionId, CancellationToken ct)
        {
            var result = await _pve.ResumePveBattleAsync(sessionId, GetUserId(), ct);
            return result is null
                ? NotFound(new { error = "PvE match was not found." })
                : Ok(result);
        }

        [HttpPost("forfeit")]
        public async Task<IActionResult> Forfeit(CancellationToken ct)
        {
            await _pve.ForfeitPveBattleAsync(GetUserId(), ct);
            return NoContent();
        }

        /// <summary>
        /// Lấy lịch sử thi đấu của người dùng hiện tại (bao gồm Gym Battles và PvP Battles).
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetHistory([FromQuery] BattleType? type, [FromQuery] int? gymLeaderId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var userId = GetUserId();
            var history = await _history.GetBattleHistoryAsync(userId, type, gymLeaderId, page, pageSize);
            return Ok(history);
        }

        /// <summary>
        /// Lấy chi tiết lịch sử một trận đấu.
        /// </summary>
        [HttpGet("{sessionId:int}")]
        public async Task<IActionResult> GetHistoryDetail(int sessionId)
        {
            var userId = GetUserId();
            var detail = await _history.GetBattleHistoryDetailAsync(sessionId, userId);
            if (detail == null)
                return NotFound(new { error = "Không tìm thấy chi tiết trận đấu hoặc bạn không có quyền xem." });

            return Ok(detail);
        }
    }
}
