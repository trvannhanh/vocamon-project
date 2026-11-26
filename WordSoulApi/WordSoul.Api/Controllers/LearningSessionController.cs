using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.AnswerRecord;
using WordSoul.Application.DTOs.LearningSession;
using WordSoul.Application.DTOs.QuizQuestion;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Enums;

namespace WordSoulApi.Controllers
{
    [Route("api/learning-sessions")]
    [ApiController]
    [EnableCors("AllowLocalhost")]
    public class LearningSessionController : ControllerBase
    {
        private readonly ILearningSessionService _learningSessionService;
        private readonly ILogger<LearningSessionController> _logger;

        public LearningSessionController(ILearningSessionService learningSessionService, IUserVocabularyProgressService progressService, ILogger<LearningSessionController> logger)
        {
            _learningSessionService = learningSessionService;
            _logger = logger;
        }

        //------------------------------ GET / PREVIEW -----------------------------------

        // GET: api/learning-sessions/preview/{vocaSetId} : Xem trước danh sách từ vựng sẽ tạo thành phiên học mới
        [Authorize(Roles = "User")]
        [HttpGet("preview/{vocaSetId:int}")]
        public Task<ActionResult<LearningSessionPreviewDto>> GetLearningSessionPreview(
            int vocaSetId,
            CancellationToken ct = default) =>
            ExecuteForSetAsync(
                vocaSetId,
                userId => _learningSessionService.GetLearningSessionPreviewAsync(userId, vocaSetId, ct),
                "learning session preview");

        // POST: api/learning-sessions/preview/{vocaSetId}/swap : Đổi 1 từ trong preview bằng 1 từ khác chưa học trong bộ
        [Authorize(Roles = "User")]
        [HttpPost("preview/{vocaSetId:int}/swap")]
        public Task<ActionResult<SwapPreviewVocabularyResponseDto>> SwapPreviewVocabulary(
            int vocaSetId,
            [FromBody] SwapPreviewVocabularyRequestDto request,
            CancellationToken ct = default) =>
            ExecuteForSetAsync(
                vocaSetId,
                userId => _learningSessionService.SwapPreviewVocabularyAsync(userId, vocaSetId, request, ct),
                "preview vocabulary swap",
                conflictOnInvalidOperation: true);

        //------------------------------ POST -----------------------------------

        // POST: api/learning-sessions/{vocaSetId} : Tạo một phiên học mới cho người dùng hiện tại dựa trên bộ từ vựng đã chọn
        [Authorize(Roles = "User")]
        [HttpPost("{vocaSetId:int}")]
        public Task<ActionResult<LearningSessionDto>> CreateLearningSession(
            int vocaSetId,
            CancellationToken ct = default) =>
            ExecuteForSetAsync(
                vocaSetId,
                userId => _learningSessionService.CreateLearningSessionAsync(userId, vocaSetId, ct),
                "create learning session");

        // POST: api/learning-sessions/{vocaSetId}/custom : Tạo phiên học mới theo danh sách VocabularyIds đã chọn từ màn hình preview
        [Authorize(Roles = "User")]
        [HttpPost("{vocaSetId:int}/custom")]
        public Task<ActionResult<LearningSessionDto>> CreateCustomLearningSession(
            int vocaSetId,
            [FromBody] CreateLearningSessionRequestDto request,
            CancellationToken ct = default) =>
            ExecuteForSetAsync(
                vocaSetId,
                userId => _learningSessionService.CreateLearningSessionAsync(userId, vocaSetId, request, ct),
                "create custom learning session");

        // POST: api/learning-sessions/ : Tạo một phiên học ôn tập mới cho người dùng hiện tại 
        [Authorize(Roles = "User")]
        [HttpPost]
        public async Task<ActionResult<LearningSessionDto>> CreateReviewingSession()
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            try
            {
                var learningSessionDto = await _learningSessionService.CreateReviewingSessionAsync(userId);
                return Ok(learningSessionDto);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "No unreviewed vocabularies for user {UserId}", userId);
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating reviewing session for user {UserId}", userId);
                return StatusCode(500, "Internal server error");
            }
        }

        // POST: api/learning-sessions/{sessionId}/answers : Gửi câu trả lời cho một câu hỏi trong phiên học
        [Authorize(Roles = "User")]
        [HttpPost("{sessionId}/answers")]
        public async Task<ActionResult<SubmitAnswerResponseDto>> SubmitAnswer(int sessionId, [FromBody] SubmitAnswerRequestDto request)
        {
            // Lấy userId từ token
            var userId = User.GetUserId();
            // Nếu userId không hợp lệ, trả về lỗi Unauthorized
            if (userId == 0) return Unauthorized();

            // Kiểm tra request hợp lệ
            try
            {
                var result = await _learningSessionService.SubmitAnswerAsync(userId, sessionId, request);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized access for user {UserId}, session {SessionId}", userId, sessionId);
                return Forbid(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Question not found for user {UserId}, session {SessionId}, vocabulary {VocabularyId}", userId, sessionId, request.VocabularyId);
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid request data for user {UserId}, session {SessionId}", userId, sessionId);
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Invalid answer state for user {UserId}, session {SessionId}", userId, sessionId);
                return Conflict(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Internal server error for user {UserId}, session {SessionId}, vocabulary {VocabularyId}", userId, sessionId, request.VocabularyId);
                return StatusCode(500, "Internal server error");
            }
        }

        // POST: api/learning-sessions/{sessionId}/speaking-answers : Gửi bản ghi âm phát âm cho câu hỏi Speaking trong phiên học
        [Authorize(Roles = "User")]
        [HttpPost("{sessionId:int}/speaking-answers")]
        [RequestSizeLimit(3 * 1024 * 1024)]
        [RequestFormLimits(
            MemoryBufferThreshold = 3 * 1024 * 1024,
            MultipartBodyLengthLimit = 3 * 1024 * 1024)]
        public async Task<ActionResult<SubmitAnswerResponseDto>> SubmitSpeakingAnswer(
            int sessionId,
            [FromForm] SubmitSpeakingAnswerFormRequest request,
            CancellationToken ct = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            if (request.Audio.Length is <= 0 or > 3 * 1024 * 1024)
            {
                return BadRequest(new { message = "Audio file size must be between 1 byte and 3 MB." });
            }

            try
            {
                await using var ms = new MemoryStream();
                await request.Audio.CopyToAsync(ms, ct);

                var result = await _learningSessionService.SubmitSpeakingAnswerAsync(
                    userId,
                    sessionId,
                    new SubmitSpeakingAnswerRequestDto
                    {
                        SubmissionId = request.SubmissionId,
                        VocabularyId = request.VocabularyId,
                        ResponseTimeSeconds = request.ResponseTimeSeconds,
                        HintCount = request.HintCount,
                        TargetAccent = request.TargetAccent,
                        AudioBytes = ms.ToArray(),
                        AudioContentType = request.Audio.ContentType ?? string.Empty
                    },
                    ct);

                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized access for user {UserId}, session {SessionId}", userId, sessionId);
                return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Question not found for user {UserId}, session {SessionId}, vocabulary {VocabularyId}", userId, sessionId, request.VocabularyId);
                return NotFound(new { message = ex.Message });
            }
            catch (BadRequestException ex)
            {
                _logger.LogWarning(ex, "Invalid speaking audio for user {UserId}, session {SessionId}", userId, sessionId);
                return BadRequest(new { code = ex.Code, message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid speaking request for user {UserId}, session {SessionId}", userId, sessionId);
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Invalid speaking state for user {UserId}, session {SessionId}", userId, sessionId);
                return Conflict(new { message = ex.Message });
            }
            catch (PronunciationUnavailableException ex)
            {
                _logger.LogWarning(ex, "Speaking assessment unavailable for user {UserId}, session {SessionId}", userId, sessionId);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { code = ex.Code, message = ex.Message });
            }
            catch (SpeechProviderPausedException ex)
            {
                _logger.LogWarning(ex, "Speaking provider paused for user {UserId}, session {SessionId}", userId, sessionId);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { code = ex.FailureCode, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error grading speaking answer for user {UserId}, session {SessionId}, vocabulary {VocabularyId}", userId, sessionId, request.VocabularyId);
                return StatusCode(500, "Internal server error");
            }
        }

        // POST: api/learning-sessions/{sessionId}/learning-completion : Hoàn thành phiên học (cập nhật trạng thái LearningSession, cấp phần thưởng)
        [Authorize(Roles = "User")]
        [HttpPost("{sessionId}/learning-completion")]
        public async Task<ActionResult<CompleteLearningSessionResponseDto>> CompleteLearningSession(int sessionId)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            try
            {
                var response = await _learningSessionService.CompleteSessionAsync(userId, sessionId, SessionType.Learning);
                return Ok(response);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "User {UserId} does not have access to session {SessionId}", userId, sessionId);
                return Unauthorized(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Error completing learning session for user {UserId}, session {SessionId}", userId, sessionId);
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error completing learning session for user {UserId}, session {SessionId}", userId, sessionId);
                return StatusCode(500, "Internal server error");
            }
        }

        // POST: api/learning-sessions/{sessionId}/review-completion : Hoàn thành phiên ôn tập (cập nhật trạng thái LearningSession, cấp phần thưởng)
        [Authorize(Roles = "User")]
        [HttpPost("{sessionId}/review-completion")]
        public async Task<ActionResult<CompleteReviewingSessionResponseDto>> CompleteReviewingSession(int sessionId)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            try
            {
                var response = await _learningSessionService.CompleteSessionAsync(userId, sessionId, SessionType.Review);
                return Ok(response);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "User {UserId} does not have access to session {SessionId}", userId, sessionId);
                return Unauthorized(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Error completing reviewing session for user {UserId}, session {SessionId}", userId, sessionId);
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error completing reviewing session for user {UserId}, session {SessionId}", userId, sessionId);
                return StatusCode(500, "Internal server error");
            }
        }

        //------------------------------ GET -----------------------------------

        // GET: api/learning-sessions/{sessionId} : Lấy thông tin & tiến độ thực tế của phiên học/ôn tập
        [Authorize(Roles = "User")]
        [HttpGet("{sessionId:int}")]
        public async Task<ActionResult<LearningSessionDto>> GetLearningSession(
            int sessionId,
            CancellationToken ct = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            try
            {
                var session = await _learningSessionService.GetLearningSessionByIdAsync(userId, sessionId, ct);
                return Ok(session);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "User {UserId} does not have access to session {SessionId}", userId, sessionId);
                return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Session {SessionId} was not found", sessionId);
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving session {SessionId}", sessionId);
                return StatusCode(500, "Internal server error");
            }
        }

        // GET: api/learning-sessions/{sessionId}/questions : Lấy danh sách câu hỏi cho phiên học cụ thể
        [Authorize(Roles = "User")]
        [HttpGet("{sessionId}/questions")]
        public async Task<ActionResult<IEnumerable<QuizQuestionDto>>> GetSessionQuestions(int sessionId)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            try
            {
                var questions = await _learningSessionService.GetSessionQuestionsAsync(userId, sessionId);
                return Ok(questions);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "User {UserId} does not have access to session {SessionId}", userId, sessionId);
                return Forbid(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Session {SessionId} was not found", sessionId);
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving questions for session {SessionId}", sessionId);
                return StatusCode(500, "Internal server error");
            }
        }

        // POST: api/learning-sessions/{sessionId}/hints/consume : Tiêu thụ gợi ý trong phiên (ưu tiên PetHintShield trước HintBalance)
        [Authorize(Roles = "User")]
        [HttpPost("{sessionId:int}/hints/consume")]
        public Task<ActionResult<ConsumeSessionHintResponseDto>> ConsumeSessionHint(
            int sessionId,
            CancellationToken ct = default) =>
            ExecuteSessionActionAsync(
                sessionId,
                userId => _learningSessionService.ConsumeSessionHintAsync(userId, sessionId, ct),
                "session hint");

        // PATCH: api/learning-sessions/{sessionId}/listening-mode : Tạm tắt hoặc bật lại câu hỏi Listening theo cooldown
        [Authorize(Roles = "User")]
        [HttpPatch("{sessionId:int}/listening-mode")]
        public Task<ActionResult<ListeningModeResponseDto>> SetListeningMode(
            int sessionId,
            [FromBody] UpdateListeningModeRequestDto request,
            CancellationToken ct = default) =>
            ExecuteSessionActionAsync(
                sessionId,
                userId => _learningSessionService.SetListeningModeAsync(userId, sessionId, request.IsMuted, ct),
                "listening mode");

        // PATCH: api/learning-sessions/{sessionId}/speaking-mode : Tạm tắt hoặc bật lại câu hỏi Speaking theo cooldown
        [Authorize(Roles = "User")]
        [HttpPatch("{sessionId:int}/speaking-mode")]
        public Task<ActionResult<SpeakingModeResponseDto>> SetSpeakingMode(
            int sessionId,
            [FromBody] UpdateSpeakingModeRequestDto request,
            CancellationToken ct = default) =>
            ExecuteSessionActionAsync(
                sessionId,
                userId => _learningSessionService.SetSpeakingModeAsync(userId, sessionId, request.IsMuted, ct),
                "speaking mode");

        private async Task<ActionResult<T>> ExecuteSessionActionAsync<T>(
            int sessionId,
            Func<int, Task<T>> action,
            string modeLabel)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            try
            {
                return Ok(await action(userId));
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized access for user {UserId}, session {SessionId}", userId, sessionId);
                return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Session {SessionId} was not found", sessionId);
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid request for {ModeLabel} on user {UserId}, session {SessionId}", modeLabel, userId, sessionId);
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Cannot update {ModeLabel} on user {UserId}, session {SessionId}", modeLabel, userId, sessionId);
                return Conflict(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating {ModeLabel} for user {UserId}, session {SessionId}", modeLabel, userId, sessionId);
                return StatusCode(500, "Internal server error");
            }
        }

        private async Task<ActionResult<T>> ExecuteForSetAsync<T>(
            int vocaSetId,
            Func<int, Task<T>> action,
            string errorOperation,
            bool conflictOnInvalidOperation = false)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            if (vocaSetId <= 0) return BadRequest(new { message = "Invalid VocabularySet ID" });

            try
            {
                return Ok(await action(userId));
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid request during {Operation} for user {UserId} and set {SetId}", errorOperation, userId, vocaSetId);
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Operation {Operation} blocked for user {UserId} and set {SetId}", errorOperation, userId, vocaSetId);
                if (conflictOnInvalidOperation || ex.Message.Contains("recalled", StringComparison.OrdinalIgnoreCase))
                    return Conflict(new { message = ex.Message });
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during {Operation} for user {UserId} and set {SetId}", errorOperation, userId, vocaSetId);
                return StatusCode(500, "Internal server error");
            }
        }

        public class SubmitSpeakingAnswerFormRequest
        {
            [Required(ErrorMessage = "Audio file is required.")]
            public required IFormFile Audio { get; set; }

            [Required]
            public Guid SubmissionId { get; set; }

            [Range(1, int.MaxValue)]
            public int VocabularyId { get; set; }

            [Range(0, double.MaxValue)]
            public double ResponseTimeSeconds { get; set; }

            [Range(0, 100)]
            public int HintCount { get; set; }

            public string TargetAccent { get; set; } = "en-US";
        }
    }
}
