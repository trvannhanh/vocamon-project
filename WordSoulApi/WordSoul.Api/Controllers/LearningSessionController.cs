using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.AnswerRecord;
using WordSoul.Application.DTOs.LearningSession;
using WordSoul.Application.DTOs.QuizQuestion;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Enums;

namespace WordSoulApi.Controllers
{
    [Route("api/learning-sessions")]
    [ApiController]
    [EnableCors("AllowLocalhost")]
    public class LearningSessionController : ControllerBase
    {
        private static readonly JsonSerializerOptions OptionalBodyJsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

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
        public async Task<ActionResult<LearningSessionPreviewDto>> GetLearningSessionPreview(
            int vocaSetId,
            CancellationToken ct = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            if (vocaSetId <= 0) return BadRequest(new { message = "Invalid VocabularySet ID" });

            try
            {
                var preview = await _learningSessionService.GetLearningSessionPreviewAsync(userId, vocaSetId, ct);
                return Ok(preview);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid preview request for user {UserId} and set {SetId}", userId, vocaSetId);
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Preview unavailable for user {UserId} and set {SetId}", userId, vocaSetId);
                if (ex.Message.Contains("recalled", StringComparison.OrdinalIgnoreCase))
                    return Conflict(new { message = ex.Message });
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating learning session preview for user {UserId} and set {SetId}", userId, vocaSetId);
                return StatusCode(500, "Internal server error");
            }
        }

        // POST: api/learning-sessions/preview/{vocaSetId}/swap : Đổi 1 từ trong preview bằng 1 từ khác chưa học trong bộ
        [Authorize(Roles = "User")]
        [HttpPost("preview/{vocaSetId:int}/swap")]
        public async Task<ActionResult<SwapPreviewVocabularyResponseDto>> SwapPreviewVocabulary(
            int vocaSetId,
            [FromBody] SwapPreviewVocabularyRequestDto request,
            CancellationToken ct = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            if (vocaSetId <= 0) return BadRequest(new { message = "Invalid VocabularySet ID" });

            try
            {
                var swapped = await _learningSessionService.SwapPreviewVocabularyAsync(userId, vocaSetId, request, ct);
                return Ok(swapped);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid swap request for user {UserId} and set {SetId}", userId, vocaSetId);
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Cannot swap preview vocabulary for user {UserId} and set {SetId}", userId, vocaSetId);
                return Conflict(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error swapping preview vocabulary for user {UserId} and set {SetId}", userId, vocaSetId);
                return StatusCode(500, "Internal server error");
            }
        }

        //------------------------------ POST -----------------------------------

        // POST: api/learning-sessions/{vocaSetId} : Tạo một phiên học mới cho người dùng hiện tại dựa trên bộ từ vựng đã chọn (hỗ trợ tùy chọn danh sách vocabularyIds từ preview)
        [Authorize(Roles = "User")]
        [HttpPost("{vocaSetId:int}")]
        public async Task<ActionResult<LearningSessionDto>> CreateLearningSession(
            int vocaSetId,
            CancellationToken ct = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            if (vocaSetId <= 0) return BadRequest(new { message = "Invalid VocabularySet ID" });

            var (bodyValid, request) = await TryReadOptionalBodyAsync<CreateLearningSessionRequestDto>(ct);
            if (!bodyValid)
                return BadRequest(new { message = "Invalid request body" });

            try
            {
                var learningSessionDto = await _learningSessionService.CreateLearningSessionAsync(userId, vocaSetId, request, ct);
                return Ok(learningSessionDto);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid custom vocabulary selection for user {UserId} and set {SetId}", userId, vocaSetId);
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "No unlearned vocabularies for user {UserId} and set {SetId}", userId, vocaSetId);
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating learning session for user {UserId} and set {SetId}", userId, vocaSetId);
                return StatusCode(500, "Internal server error");
            }
        }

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

        //POST: api/learning-sessions/{sessionId}/learning-completion : Hoàn thành phiên học (cập nhật trạng thái LearningSession, cấp phần thưởng)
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

        private async Task<(bool IsValid, T? Value)> TryReadOptionalBodyAsync<T>(CancellationToken ct)
        {
            var httpRequest = HttpContext?.Request;
            if (httpRequest?.Body is null)
                return (true, default);

            if (httpRequest.ContentLength == 0)
                return (true, default);

            if (httpRequest.Body.CanSeek && httpRequest.Body.Length == 0)
                return (true, default);

            using var reader = new StreamReader(httpRequest.Body, leaveOpen: true);
            var rawBody = await reader.ReadToEndAsync(ct);
            if (string.IsNullOrWhiteSpace(rawBody))
                return (true, default);

            try
            {
                var value = JsonSerializer.Deserialize<T>(rawBody, OptionalBodyJsonOptions);
                return (true, value);
            }
            catch (JsonException)
            {
                return (false, default);
            }
        }
    }
}
