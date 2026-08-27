using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;

namespace WordSoulApi.Controllers
{
    [Route("api/pronunciation-attempts")]
    [ApiController]
    [EnableCors("AllowLocalhost")]
    [Authorize(Roles = "User")]
    public class PronunciationController : ControllerBase
    {
        private readonly IPronunciationPracticeService _pronunciationPracticeService;

        public PronunciationController(IPronunciationPracticeService pronunciationPracticeService)
        {
            _pronunciationPracticeService = pronunciationPracticeService;
        }

        /// <summary>
        /// GET /api/pronunciation-attempts/practice-vocabularies?pageSize=10&amp;cursor=...
        /// Lấy danh sách từ vựng đã học cần được luyện phát âm
        /// </summary>
        [HttpGet("practice-vocabularies")]
        public async Task<ActionResult<PracticeWordsPagedResponseDto>> GetPracticeVocabularies(
            [FromQuery] GetPracticeWordsRequestDto request,
            CancellationToken ct = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            return Ok(await _pronunciationPracticeService.GetWordsForPracticePageAsync(userId, request, ct));
        }

        /// <summary>
        /// POST /api/pronunciation-attempts
        /// Gửi file ghi âm để chấm điểm phát âm và ghi nhận kết quả
        /// </summary>
        [HttpPost]
        [RequestSizeLimit(3 * 1024 * 1024)]
        [RequestFormLimits(
            MemoryBufferThreshold = 3 * 1024 * 1024,
            MultipartBodyLengthLimit = 3 * 1024 * 1024)]
        public async Task<ActionResult<PronunciationAssessResponse>> CreateAttempt(
            [FromForm] PronunciationAssessRequest request,
            CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            using (var audioStream = request.Audio.OpenReadStream())
            {
                var response = await _pronunciationPracticeService.AssessPronunciationAsync(
                    userId,
                    request.AudioAttemptId,
                    request.VocabularyId,
                    request.TargetAccent,
                    request.DurationMs,
                    audioStream,
                    request.Audio.ContentType ?? "",
                    request.PetId,
                    ct);

                return Ok(response);
            }
        }

        [HttpGet("consent")]
        public async Task<ActionResult<VoiceConsentStatusDto>> GetConsent(CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            return Ok(await _pronunciationPracticeService.GetConsentAsync(userId, ct));
        }

        [HttpPost("consent")]
        public async Task<ActionResult<VoiceConsentStatusDto>> GrantConsent(CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            return Ok(await _pronunciationPracticeService.RecordConsentAsync(userId, true, ct));
        }

        [HttpDelete("consent")]
        public async Task<ActionResult<VoiceConsentStatusDto>> WithdrawConsent(CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            return Ok(await _pronunciationPracticeService.RecordConsentAsync(userId, false, ct));
        }

        /// <summary>
        /// POST /api/pronunciation-attempts/model-playbacks
        /// Ghi nhận lượt nghe mẫu tách biệt; không tạo attempt và không phát tiến độ/phần thưởng.
        /// </summary>
        [HttpPost("model-playbacks")]
        public async Task<IActionResult> RecordModelPlayback(
            [FromBody] PronunciationModelPlaybackDto request,
            CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            await _pronunciationPracticeService.RecordModelPlaybackAsync(userId, request, ct);
            return Accepted();
        }

        /// <summary>
        /// GET /api/pronunciation-attempts/vocabularies/{vocabularyId:int}
        /// Lấy lịch sử các lượt phát âm của từ vựng cụ thể
        /// </summary>
        [HttpGet("vocabularies/{vocabularyId:int}")]
        public async Task<ActionResult<PronunciationHistoryPageDto>> GetHistory(
            [Range(1, int.MaxValue)] int vocabularyId,
            [FromQuery] PronunciationHistoryKind kind = PronunciationHistoryKind.All,
            [FromQuery] [Range(1, 100000)] int page = 1,
            [FromQuery] [Range(1, 50)] int pageSize = 20,
            CancellationToken ct = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var history = await _pronunciationPracticeService.GetHistoryAsync(
                userId, vocabularyId, kind, page, pageSize, ct);
            return Ok(history);
        }

        /// <summary>
        /// GET /api/pronunciation-attempts/stats
        /// Lấy số liệu thống kê tổng hợp kết quả phát âm của user
        /// </summary>
        [HttpGet("stats")]
        public async Task<ActionResult<PronunciationStatsDto>> GetStats(CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var stats = await _pronunciationPracticeService.GetStatsAsync(userId, ct);
            return Ok(stats);
        }

        /// <summary>
        /// GET /api/pronunciation-attempts/stats/trend?windowDays=30
        /// Lấy xu hướng theo ngày UTC, tách segment khi cohort đánh giá thay đổi.
        /// </summary>
        [HttpGet("stats/trend")]
        public async Task<ActionResult<PronunciationTrendDto>> GetTrend(
            [FromQuery] [Range(7, 90)] int windowDays = 30,
            CancellationToken ct = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var trend = await _pronunciationPracticeService.GetTrendAsync(userId, windowDays, ct);
            return Ok(trend);
        }
    }

    // ── DTOs ────────────────────────────────────────────────────────────────

    public class PronunciationAssessRequest
    {
        [Required(ErrorMessage = "Audio file is required.")]
        public required IFormFile Audio { get; set; }

        [Required(ErrorMessage = "VocabularyId is required.")]
        [Range(1, int.MaxValue, ErrorMessage = "VocabularyId must be greater than 0.")]
        public int VocabularyId { get; set; }

        [Required]
        public Guid AudioAttemptId { get; set; }

        [Required]
        [Range(1, 15000)]
        public int DurationMs { get; set; }

        [Required]
        [MaxLength(20)]
        public string TargetAccent { get; set; } = "en-US";

        public int? PetId { get; set; }
    }
}
