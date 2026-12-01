using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Api.Controllers
{
    [Route("api/vocabulary-sets")]
    [ApiController]
    [EnableCors("AllowFrontend")]
    public class VocabularySetController : ControllerBase
    {
        private readonly IVocabularySetService _vocabularySetService;
        private readonly ISetVocabularyService _setVocabularyService;
        private readonly IUserVocabularySetService _userVocabularySetService;
        private readonly IUploadAssetsService _uploadAssetsService;
        private readonly ISetRewardConfigurationMutationService _setRewardConfigurationMutationService;
        private readonly IUnitOfWork _uow;
        private readonly ILogger<VocabularySetController> _logger;

        public VocabularySetController(IVocabularySetService vocabularySetService, IUserVocabularySetService userVocabularySetService, ILogger<VocabularySetController> logger, IUploadAssetsService uploadAssetsService, ISetVocabularyService setVocabularyService, IUnitOfWork uow, ISetRewardConfigurationMutationService setRewardConfigurationMutationService)
        {
            _vocabularySetService = vocabularySetService;
            _userVocabularySetService = userVocabularySetService;
            _logger = logger;
            _uploadAssetsService = uploadAssetsService;
            _setVocabularyService = setVocabularyService;
            _uow = uow;
            _setRewardConfigurationMutationService = setRewardConfigurationMutationService;
        }

        //------------------------------ POST -----------------------------------------

        // POST: api/vocabulary-sets : Tạo bộ từ vựng mới
        [HttpPost]
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        public async Task<IActionResult> CreateVocabularySet([FromForm] CreateVocabularySetDto createDto)
        {
            if (createDto == null)
            {
                _logger.LogWarning("CreateVocabularySet failed: DTO is null.");
                return BadRequest("Vocabulary set data is required.");
            }

            // Validation — admin/superadmin can create empty sets; users must supply vocabularies
            bool isAdmin = User.IsInRole("Admin") || User.IsInRole("SuperAdmin");
            if (!isAdmin && (createDto.VocabularyIds == null || !createDto.VocabularyIds.Any()))
            {
                _logger.LogWarning("VocabularyIds is empty or null.");
                return BadRequest("At least one vocabulary ID is required.");
            }

            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            try
            {
                string? imageUrl = null;
                string? publicId = null;

                // Upload ảnh với validation
                if (createDto.ImageFile != null && createDto.ImageFile.Length > 0)
                {
                    if (createDto.ImageFile.Length > 10 * 1024 * 1024) // 10MB
                    {
                        _logger.LogWarning("Image file too large for user {UserId}", userId);
                        return BadRequest("Image file size exceeds 10MB.");
                    }
                    if (!createDto.ImageFile.ContentType.StartsWith("image/"))
                    {
                        _logger.LogWarning("Invalid image type for user {UserId}", userId);
                        return BadRequest("Only image files are allowed.");
                    }
                    (imageUrl, publicId) = await _uploadAssetsService.UploadImageAsync(createDto.ImageFile, "vocabulary_sets");
                }

                if (createDto.RewardAssignmentMode is null)
                {
                    createDto.RewardAssignmentMode = VocabularySetRewardAssignmentMode.AutoAvailable;
                }

                var createdVocabularySet = await _vocabularySetService.CreateVocabularySetAsync(createDto, imageUrl, userId);
                _logger.LogInformation("Created vocabulary set ID: {Id} by user {UserId}", createdVocabularySet.Id, userId);
                return CreatedAtAction(nameof(GetVocabularySetById), new { id = createdVocabularySet.Id }, createdVocabularySet);
            }
            catch (ArgumentException ex)
            {
                _logger.LogError(ex, "Validation error in CreateVocabularySet for user {UserId}: {Message}", userId, ex.Message);
                return BadRequest(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogError(ex, "Key not found in CreateVocabularySet for user {UserId}: {Message}", userId, ex.Message);
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Internal error in CreateVocabularySet for user {UserId}", userId);
                // Rollback ảnh nếu có
                //if (!string.IsNullOrEmpty(publicId))
                //{
                //    await _uploadAssetsService.DeleteImageAsync(publicId);
                //    _logger.LogDebug("Rolled back uploaded image {PublicId} for user {UserId}", publicId, userId);
                //}
                return StatusCode(500, new { Message = "An error occurred while creating the vocabulary set.", Error = ex.Message });
            }
        }

        // POST: api/vocabulary-sets/ai-preview : Xem trước dữ liệu tạo từ vựng
        [HttpPost("ai-preview")]
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [EnableRateLimiting(RateLimitingExtensions.AiVocabulary)] // Token Bucket 20/+5 per 30s — AI provider quota protection
        public async Task<IActionResult> AiPreviewVocabularySet([FromBody] AiPreviewRequestDto dto)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var result = await _vocabularySetService.AiPreviewVocabularySetAsync(
                dto, userId, HttpContext.RequestAborted);
            return Ok(result);
        }

        // POST: api/vocabulary-sets/ai-create : Tạo bộ từ vựng mới với AI hỗ trợ
        [HttpPost("ai-create")]
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [EnableRateLimiting(RateLimitingExtensions.AiVocabulary)] // Token Bucket 20/+5 per 30s — AI provider quota protection
        public async Task<IActionResult> AiCreateVocabularySet([FromForm] AiCreateVocabularySetDto createDto)
        {
            if (createDto == null)
            {
                _logger.LogWarning("AiCreateVocabularySet failed: DTO is null.");
                return BadRequest("Vocabulary set data is required.");
            }

            if (createDto.Vocabularies == null || !createDto.Vocabularies.Any())
            {
                _logger.LogWarning("AiCreateVocabularySet failed: Vocabularies list is empty.");
                return BadRequest("At least one word is required.");
            }

            if (createDto.Vocabularies.Count > 50)
            {
                return BadRequest("Maximum 50 words per request.");
            }

            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            try
            {
                string? imageUrl = null;

                if (createDto.ImageFile != null && createDto.ImageFile.Length > 0)
                {
                    if (createDto.ImageFile.Length > 10 * 1024 * 1024)
                        return BadRequest("Image file size exceeds 10MB.");
                    if (!createDto.ImageFile.ContentType.StartsWith("image/"))
                        return BadRequest("Only image files are allowed.");

                    (imageUrl, _) = await _uploadAssetsService.UploadImageAsync(createDto.ImageFile, "vocabulary_sets");
                }

                _logger.LogInformation("User {UserId} starting AI-create for {Count} words", userId, createDto.Vocabularies.Count);

                if (createDto.RewardAssignmentMode is null)
                {
                    createDto.RewardAssignmentMode = VocabularySetRewardAssignmentMode.AutoAvailable;
                }

                var result = await _vocabularySetService.AiCreateVocabularySetAsync(createDto, imageUrl, userId);

                _logger.LogInformation(
                    "AI-create done: Set={SetId}, New={New}, Existed={Existed}, Failed={Failed}",
                    result.VocabularySet.Id, result.NewlyCreated, result.AlreadyExisted, result.FailedWords.Count);

                return CreatedAtAction(nameof(GetVocabularySetById), new { id = result.VocabularySet.Id }, result);
            }
            catch (ArgumentException ex)
            {
                _logger.LogError(ex, "Validation error in AiCreateVocabularySet for user {UserId}", userId);
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Operation error in AiCreateVocabularySet for user {UserId}", userId);
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning("AI content publication denied for user {UserId}: {ReasonCode}", userId, ex.Message);
                return StatusCode(StatusCodes.Status403Forbidden, new { Code = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Internal error in AiCreateVocabularySet for user {UserId}", userId);
                return StatusCode(500, new { Message = "An error occurred during AI vocabulary set creation.", Error = ex.Message });
            }
        }

        //------------------------------ GET -----------------------------------------

        // GET: api/vocabulary-sets/{id} : Lấy bộ từ vựng theo ID
        [AllowAnonymous]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<VocabularySetDetailDto>> GetVocabularySetById(int id)
        {
            if (id <= 0) return BadRequest("Invalid VocabularySet ID");

            var vocabularySet = await _vocabularySetService.GetVocabularySetByIdAsync(id);
            if (vocabularySet == null) return NotFound();
            return Ok(vocabularySet);
        }

        // GET: api/vocabulary-sets/{id}/details : Lấy bộ từ vựng theo ID kèm chi tiết các từ vựng bên trong với phân trang
        [AllowAnonymous]
        [HttpGet("{id:int}/details")]
        public async Task<ActionResult<VocabularySetFullDetailDto>> GetVocabularySetFullDetails(int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        {
            if (id <= 0) return BadRequest("Invalid VocabularySet ID");
            if (page < 1 || pageSize < 1) return BadRequest("Invalid pagination parameters");

            var vocabularySet = await _setVocabularyService.GetVocabularySetFullDetailsAsync(id, page, pageSize);
            if (vocabularySet == null) return NotFound();
            return Ok(vocabularySet);
        }

        // GET: api/vocabulary-sets/grouped : Lấy tất cả bộ từ vựng gom nhóm theo chủ đề (giảm N+1 query frontend)
        [AllowAnonymous]
        [HttpGet("grouped")]
        public async Task<IActionResult> GetGroupedVocabularySets([FromQuery] string? title, [FromQuery] int limitPerTheme = 6)
        {
            int? userId = User.GetUserId(); // Có thể là 0 nếu chưa đăng nhập
            if (userId == 0) userId = null;

            var results = await _vocabularySetService.GetGroupedVocabularySetsAsync(
                title, userId, limitPerTheme);

            return Ok(results);
        }

        // GET: api/vocabulary-sets : Tìm kiếm bộ từ vựng với các tiêu chí khác nhau và phân trang
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetAllVocabularySets(
            string? title,
            VocabularySetTheme? theme,
            VocabularyDifficultyLevel? difficulty,
            DateTime? createdAfter,
            bool? isOwned, // Bộ lọc sở hữu (chỉ áp dụng khi đăng nhập)
            bool? isPublic = null,
            bool? isActive = null,
            int pageNumber = 1,
            int pageSize = 10)
        {
            int? userId = User.GetUserId(); // Lấy userId từ JWT, trả về 0 nếu chưa đăng nhập

            // Nếu isOwned được yêu cầu nhưng chưa đăng nhập, trả lỗi
            if (isOwned.HasValue && userId == 0)
            {
                return BadRequest("Cannot filter by ownership without logging in.");
            }

            bool isAdmin = User.IsInRole("Admin") || User.IsInRole("SuperAdmin");
            if (isAdmin && !isOwned.HasValue)
            {
                var adminResults = await _vocabularySetService.GetAllVocabularySetsForAdminAsync(
                    title, theme, difficulty, createdAfter, isPublic, isActive, pageNumber, pageSize, HttpContext.RequestAborted);
                return Ok(adminResults);
            }

            var results = await _vocabularySetService.GetAllVocabularySetsAsync(
                title, theme, difficulty, createdAfter, isOwned, userId, pageNumber, pageSize, HttpContext.RequestAborted);

            return Ok(results);
        }




        //------------------------------ PUT -----------------------------------------

        // PUT: api/vocabulary-sets/{id} : Cập nhật bộ từ vựng theo ID
        // Admin/SuperAdmin: không kiểm tra owner
        // User: chỉ cập nhật bộ của chính mình (validate owner trong service)
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateVocabularySet(int id, [FromForm] UpdateVocabularySetDto updateDto)
        {
            if (updateDto == null) return BadRequest("Vocabulary set data is required.");

            // Admin/SuperAdmin không kiểm tra owner (null), User phải là owner
            int? requestingUserId = User.IsInRole("Admin") || User.IsInRole("SuperAdmin")
                ? null
                : User.GetUserId();

            string? imageUrl = null;
            if (updateDto.ImageFile != null && updateDto.ImageFile.Length > 0)
            {
                if (updateDto.ImageFile.Length > 10 * 1024 * 1024)
                    return BadRequest("Image file size exceeds 10MB.");
                if (!updateDto.ImageFile.ContentType.StartsWith("image/"))
                    return BadRequest("Only image files are allowed.");
                (imageUrl, _) = await _uploadAssetsService.UploadImageAsync(updateDto.ImageFile, "vocabulary_sets");
            }

            var updatedVocabularySet = await _vocabularySetService.UpdateVocabularySetAsync(id, updateDto, requestingUserId, imageUrl);
            if (updatedVocabularySet == null) return NotFound();
            return Ok(updatedVocabularySet);
        }

        // PATCH: api/vocabulary-sets/{id}/publish : Chuyển bộ private -> public
        [Authorize(Roles = "User")]
        [HttpPatch("{id:int}/publish")]
        public async Task<IActionResult> PublishVocabularySet(int id)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            try
            {
                var result = await _vocabularySetService.PublishVocabularySetAsync(id, userId);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        // PUT: api/vocabulary-sets/{id}/vocabularies/{vocabId} : Override nghĩa/ví dụ/phát âm từ trong bộ
        [Authorize(Roles = "User")]
        [HttpPut("{id:int}/vocabularies/{vocabId:int}")]
        public async Task<IActionResult> UpdateVocabularyInSet(
            int id, int vocabId,
            [FromBody] UpdateVocabularyInSetDto dto)
        {
            if (dto == null) return BadRequest("Override data is required.");

            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var result = await _setVocabularyService.UpdateVocabularyInSetAsync(id, vocabId, dto, userId);
            if (result == null) return NotFound("Vocabulary not found in this set.");
            return Ok(result);
        }

        //------------------------------ DELETE -----------------------------------------

        // DELETE: api/vocabulary-sets/{id} : Xóa bộ từ vựng theo ID
        // Admin/SuperAdmin: không kiểm tra owner
        // User: chỉ xóa bộ từ vựng của chính mình
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteVocabularySet(int id)
        {
            int? requestingUserId = User.IsInRole("Admin") || User.IsInRole("SuperAdmin")
                ? null
                : User.GetUserId();

            var result = await _vocabularySetService.DeleteVocabularySetAsync(id, requestingUserId);
            if (!result) return NotFound();
            return NoContent();
        }

        //------------------------------ GET (Progress) -----------------------------------------

        // GET: api/vocabulary-sets/{id}/my-progress : Thống kê tiến trình học của user hiện tại
        [Authorize(Roles = "User")]
        [HttpGet("{id:int}/my-progress")]
        public async Task<IActionResult> GetMyProgress(int id)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var result = await _setVocabularyService.GetVocabularySetProgressAsync(id, userId);
            if (result == null)
                return NotFound("No progress found for this vocabulary set.");
            return Ok(result);
        }

        // GET: api/vocabulary-sets/{setId}/vocabularies : Lấy danh sách từ vựng trong bộ từ vựng
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpGet("{setId:int}/vocabularies")]
        public async Task<IActionResult> GetVocabulariesInSet(int setId, int pageNumber = 1, int pageSize = 10)
        {
            if (pageNumber < 1 || pageSize < 1) return BadRequest("Invalid pagination parameters.");

            var result = await _setVocabularyService.GetVocabulariesInSetAsync(setId, pageNumber, pageSize);
            return Ok(result);
        }

        // POST: api/vocabulary-sets/{setId}/vocabularies : Tạo từ vựng mới (multipart/form-data) và gắn vào bộ (Admin)
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost("{setId:int}/vocabularies")]
        public async Task<IActionResult> AddVocabularyToSet(int setId, [FromForm] CreateVocabularyInSetDto vocabularyDto)
        {
            if (vocabularyDto == null)
                return BadRequest("Vocabulary data is required.");

            string? imageUrl = null;
            if (vocabularyDto.ImageFile != null && vocabularyDto.ImageFile.Length > 0)
            {
                (imageUrl, _) = await _uploadAssetsService.UploadImageAsync(vocabularyDto.ImageFile, "vocabularies");
            }

            var createdVocabulary = await _setVocabularyService.AddVocabularyToSetAsync(setId, vocabularyDto, imageUrl);
            if (createdVocabulary == null) return NotFound("Vocabulary set not found.");

            return CreatedAtAction(nameof(GetVocabulariesInSet), new { setId }, createdVocabulary);
        }

        // POST: api/vocabulary-sets/{setId}/vocabularies/custom : Tạo từ vựng mới (JSON preview) + thêm vào bộ (owner hoặc admin)
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpPost("{setId:int}/vocabularies/custom")]
        public async Task<IActionResult> AddNewVocabularyToSet(int setId, [FromBody] VocabularyPreviewDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Word))
                return BadRequest("Từ vựng không được để trống.");

            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            bool bypassOwnerCheck = User.IsInRole("Admin") || User.IsInRole("SuperAdmin");
            var result = await _vocabularySetService.AddNewVocabularyToSetAsync(setId, dto, userId, bypassOwnerCheck, HttpContext.RequestAborted);
            return CreatedAtAction(nameof(GetVocabularySetById), new { id = setId }, result);
        }

        // PATCH: api/vocabulary-sets/{setId}/vocabularies/{vocabId}/core : Cập nhật core fields của từ vựng (owner only, custom vocab only)
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpPatch("{setId:int}/vocabularies/{vocabId:int}/core")]
        public async Task<IActionResult> UpdateVocabularyCore(int setId, int vocabId, [FromForm] UpdateVocabularyCoreDto dto, IFormFile? imageFile)
        {
            if (dto == null) return BadRequest("Dữ liệu không hợp lệ.");

            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            if (imageFile != null && imageFile.Length > 0)
            {
                var (uploadedUrl, _) = await _uploadAssetsService.UploadImageAsync(imageFile, "vocabularies");
                dto.ImageUrl = uploadedUrl;
            }

            var result = await _vocabularySetService.UpdateVocabularyCoreAsync(setId, vocabId, dto, userId);
            return Ok(result);
        }

        // POST: api/vocabulary-sets/{setId}/vocabularies/{vocabId} : Thêm từ vựng đã có vào bộ (owner hoặc admin)
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpPost("{setId:int}/vocabularies/{vocabId:int}")]
        public async Task<IActionResult> AddExistingVocabularyToSet(int setId, int vocabId)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            try
            {
                bool bypassOwnerCheck = User.IsInRole("Admin") || User.IsInRole("SuperAdmin");
                await _setVocabularyService.AddExistingVocabularyToSetAsync(setId, vocabId, userId, bypassOwnerCheck, HttpContext.RequestAborted);
                return Ok(new { message = "Thêm từ vựng thành công." });
            }
            catch (InvalidOperationException ex) { return UnprocessableEntity(new { Code = ex.Message }); }
            catch (ArgumentException ex) { return Conflict(ex.Message); }
        }

        // POST: api/vocabulary-sets/{setId}/vocabularies/batch : Gán hoặc gỡ hàng loạt từ vựng khỏi bộ
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpPost("{setId:int}/vocabularies/batch")]
        public async Task<IActionResult> BatchSetVocabularies(
            int setId,
            [FromBody] BatchSetVocabulariesDto dto,
            CancellationToken ct = default)
        {
            if (dto == null || dto.VocabularyIds.Count == 0)
                return BadRequest("VocabularyIds list is required.");

            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            bool bypassOwnerCheck = User.IsInRole("Admin") || User.IsInRole("SuperAdmin");
            var result = await _setVocabularyService.BatchSetVocabulariesAsync(setId, dto, userId, bypassOwnerCheck, ct);
            return Ok(result);
        }

        // DELETE: api/vocabulary-sets/{setId}/vocabularies/{vocabId} : Gỡ từ vựng khỏi bộ (owner hoặc admin)
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpDelete("{setId:int}/vocabularies/{vocabId:int}")]
        public async Task<IActionResult> RemoveVocabularyFromSet(int setId, int vocabId)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            bool bypassOwnerCheck = User.IsInRole("Admin") || User.IsInRole("SuperAdmin");
            var set = await _vocabularySetService.GetVocabularySetByIdAsync(setId);
            if (set == null) return NotFound("Bộ từ vựng không tồn tại.");
            if (!bypassOwnerCheck && set.CreatedById != userId) return Forbid();

            var removed = await _setVocabularyService.RemoveVocabularyFromSetAsync(setId, vocabId);
            if (!removed) return NotFound("Từ vựng không có trong bộ này.");
            return NoContent();
        }

        
        // ── Admin: Reward Pets CRUD ────────────────────────────────────────────────

        // GET: api/vocabulary-sets/{setId}/reward-pets
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpGet("{setId}/reward-pets")]
        public async Task<IActionResult> GetRewardPets(int setId, CancellationToken ct)
        {
            var snapshot = await _setRewardConfigurationMutationService.GetAsync(setId, ct);
            Response.Headers["X-Reward-Config-Version"] = snapshot.ConfigVersion.ToString();
            Response.Headers.ETag = $"\"{snapshot.ConfigVersion}\"";
            return Ok(snapshot.Items);
        }

        // POST: api/vocabulary-sets/{setId}/reward-pets
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost("{setId}/reward-pets")]
        public async Task<IActionResult> AddRewardPet(int setId, [FromBody] SetRewardPetDto dto, CancellationToken ct)
        {
            var result = await _setRewardConfigurationMutationService.AddAsync(
                setId, User.GetUserId(), dto, ct);
            return RewardMutationResult(result, dto.OperationId, created: true);
        }

        // PUT: api/vocabulary-sets/{setId}/reward-pets/{petId}
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPut("{setId}/reward-pets/{petId}")]
        public async Task<IActionResult> UpdateRewardPet(int setId, int petId, [FromBody] SetRewardPetDto dto, CancellationToken ct)
        {
            var result = await _setRewardConfigurationMutationService.UpdateAsync(
                setId, petId, User.GetUserId(), dto, ct);
            return RewardMutationResult(result, dto.OperationId);
        }

        // DELETE: api/vocabulary-sets/{setId}/reward-pets/{petId}
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpDelete("{setId}/reward-pets/{petId}")]
        public async Task<IActionResult> RemoveRewardPet(
            int setId,
            int petId,
            [FromQuery] Guid operationId,
            [FromQuery] int expectedConfigVersion,
            [FromQuery] bool confirmHighImpactChange,
            CancellationToken ct)
        {
            var request = new SetRewardPetMutationDto
            {
                OperationId = operationId,
                ExpectedConfigVersion = expectedConfigVersion,
                ConfirmHighImpactChange = confirmHighImpactChange
            };
            var result = await _setRewardConfigurationMutationService.RemoveAsync(
                setId, petId, User.GetUserId(), request, ct);
            return RewardMutationResult(result, operationId);
        }

        private IActionResult RewardMutationResult(
            SetRewardConfigurationMutationResult result,
            Guid operationId,
            bool created = false)
        {
            var body = new
            {
                operationId,
                configVersion = result.ConfigVersion,
                replayed = result.Replayed
            };
            return result.Status switch
            {
                SetRewardMutationStatus.Success when created => Created(string.Empty, body),
                SetRewardMutationStatus.Success => Ok(body),
                SetRewardMutationStatus.NotFound => NotFound(),
                SetRewardMutationStatus.VersionConflict => Conflict(new
                {
                    code = "REWARD_CONFIG_VERSION_CONFLICT",
                    issueCode = result.IssueCode,
                    currentConfigVersion = result.ConfigVersion
                }),
                SetRewardMutationStatus.IdempotencyConflict => Conflict(new
                {
                    code = ErrorCodes.IdempotencyConflict,
                    issueCode = result.IssueCode
                }),
                SetRewardMutationStatus.Unavailable => StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new
                    {
                        code = "REWARD_CONFIG_TEMPORARILY_UNAVAILABLE",
                        issueCode = result.IssueCode,
                        currentConfigVersion = result.ConfigVersion
                    }),
                _ when result.IssueCode == "DUPLICATE_OR_INVALID_PET" =>
                    Conflict(new { code = ErrorCodes.PetRewardConfigurationInvalid, result.IssueCode }),
                _ => UnprocessableEntity(new
                {
                    code = ErrorCodes.PetRewardConfigurationInvalid,
                    issueCode = result.IssueCode
                })
            };
        }

    }
}
