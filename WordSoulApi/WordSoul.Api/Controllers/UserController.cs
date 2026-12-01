using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.DTOs.User;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Enums;

namespace WordSoul.Api.Controllers
{
    [Route("api/users")]
    [ApiController]
    [EnableCors("AllowFrontend")]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IUserVocabularySetService _userVocabularySetService;
        private readonly IActivityLogService _activityLogService;
        private readonly IPetService _petService;
        private readonly IUserOwnedPetService _userOwnedPetService;
        private readonly IUserVocabularyProgressService _userVocabularyProgressService;
        private readonly IUploadAssetsService _uploadAssetsService;
        private readonly ISRSService? _srsService;
        private readonly IUserUsageBudgetService? _userUsageBudgetService;
        public UserController(IUserService userService, IUserVocabularySetService userVocabularySetService, 
                                IActivityLogService activityLogService, IPetService petService, 
                                IUserOwnedPetService userOwnedPetService, IUserVocabularyProgressService userVocabularyProgressService,
                                IUploadAssetsService uploadAssetsService, ISRSService? srsService = null,
                                IUserUsageBudgetService? userUsageBudgetService = null)
        {
            _userService = userService;
            _userVocabularySetService = userVocabularySetService;
            _activityLogService = activityLogService;
            _petService = petService;
            _userOwnedPetService = userOwnedPetService;
            _userVocabularyProgressService = userVocabularyProgressService;
            _uploadAssetsService = uploadAssetsService;
            _srsService = srsService;
            _userUsageBudgetService = userUsageBudgetService;
        }

        //------------------------------ POST -----------------------------------

        // POST: api/users : Tạo người dùng mới từ Admin/SuperAdmin
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] AdminCreateUserDto dto, CancellationToken cancellationToken)
        {
            if (dto == null) return BadRequest("User data is required.");
            try
            {
                var callerIsSuperAdmin = User.IsInRole("SuperAdmin");
                var created = await _userService.CreateUserByAdminAsync(dto, callerIsSuperAdmin, cancellationToken);
                return CreatedAtAction(nameof(GetUserById), new { id = created.Id }, created);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { Message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }

        // POST: api/users/bulk : Tạo nhiều người dùng cùng lúc (hỗ trợ DryRun)
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost("bulk")]
        public async Task<IActionResult> CreateUsersBulk([FromBody] BulkCreateUsersRequestDto request, CancellationToken cancellationToken)
        {
            if (request == null || request.Users.Count == 0)
                return BadRequest("Users list must not be empty.");

            var callerIsSuperAdmin = User.IsInRole("SuperAdmin");
            var result = await _userService.CreateUsersBulkAsync(request, callerIsSuperAdmin, cancellationToken);
            if (result.FailedCount > 0 && !request.DryRun)
                return BadRequest(result);
            return Ok(result);
        }

        // POST: api/users/{userId}/pets/{petId} : Gán pet cho user
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost("{userId:int}/pets/{petId:int}")]
        public async Task<IActionResult> AssignPetToUser(int userId, int petId, [FromBody] AssignPetDto assignDto)
        {
            assignDto.UserId = userId;
            assignDto.PetId = petId;
            var result = await _userOwnedPetService.AssignPetToUserAsync(assignDto);
            if (result == null) return NotFound("User hoặc pet không tồn tại.");
            return Ok(result);
        }

        // POST: api/users/me/hints/consume : Tiêu thụ 1 Hint của người dùng đang đăng nhập
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpPost("me/hints/consume")]
        public async Task<IActionResult> ConsumeHint(CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var result = await _userService.ConsumeHintAsync(userId, cancellationToken);
            if (!result) return BadRequest(new { Message = "Không đủ Hint hoặc có lỗi xảy ra." });

            return Ok(new { Message = "Sử dụng Hint thành công." });
        }

        // POST: api/users/me/streak-freeze/purchase : Đổi Mảnh Nuôi Dưỡng lấy 1 Streak Freeze
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpPost("me/streak-freeze/purchase")]
        public async Task<IActionResult> PurchaseStreakFreeze(CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            try
            {
                var result = await _userService.PurchaseStreakFreezeAsync(userId, cancellationToken);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }

        //------------------------------ GET -----------------------------------

        //GET: api/users : Lấy tất cả người dùng
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpGet]
        public async Task<IActionResult> GetAllUsers(string? name, string?email, UserRole? role, int pageNumber = 1, int pageSize = 10)
        {
            var users = await _userService.GetAllUsersAsync(name, email, role, pageNumber, pageSize);
            return Ok(users);
        }

        // GET: api/users/{id} : Lấy người dùng theo ID
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetUserById(int id)
        {
            var user = await _userService.GetUserByIdAsync(id);
            if (user == null) return NotFound();
            return Ok(user);
        }

        // GET: api/users/me : Lấy thông tin người dùng hiện tại
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpGet("me")]
        public async Task<IActionResult> GetUserById()
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var user = await _userService.GetUserByIdAsync(userId);
            if (user == null) return NotFound();
            return Ok(user);
        }

        // GET: api/users/me/progress : Lấy thông tin tổng hợp của người dùng hiện tại
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpGet("me/progress")]
        public async Task<IActionResult> GetUserProgress()
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var progress = await _userVocabularyProgressService.GetUserProgressAsync(userId);
            return Ok(progress);
        }

        // GET: api/users/me/due-vocabularies : Lấy xem trước hàng đợi từ đến hạn ôn tập
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpGet("me/due-vocabularies")]
        public async Task<IActionResult> GetMyDueVocabularies(
            [FromQuery] int limit = 10,
            CancellationToken cancellationToken = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            if (_srsService is null) return Ok(Array.Empty<object>());

            var clampedLimit = Math.Clamp(limit, 1, 50);
            var due = await _srsService.GetDueVocabulariesAsync(userId, clampedLimit, cancellationToken);
            return Ok(due);
        }


        // GET: api/users/{userId}/activities : Lấy hoạt động của user
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpGet("{userId:int}/activities")]
        public async Task<IActionResult> GetUserActivities(int userId, int pageNumber = 1, int pageSize = 10)
        {
            var activities = await _activityLogService.GetUserActivityLogsAsync(userId, pageNumber, pageSize);
            return Ok(activities);
        }

        // GET: api/users/activities : Lấy tất cả hoạt động hệ thống
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpGet("activities")]
        public async Task<IActionResult> GetAllActivities(string? action = null, DateTime? fromDate = null, int pageNumber = 1, int pageSize = 10)
        {
            var activities = await _activityLogService.GetAllActivityLogsAsync(action, fromDate, pageNumber, pageSize);
            return Ok(activities);
        }

        // GET: api/users/leaderboard : Lấy bảng xếp hạng người dùng
        [AllowAnonymous]
        [HttpGet("leaderboard")]
        public async Task<IActionResult> GetLeaderBoard(bool? topXP, bool? topAP, int pageNumber = 1, int pageSize = 10)
        {
            var leaderboard = await _userService.GetLeaderBoardAsync(topXP, topAP, pageNumber, pageSize);
            return Ok(leaderboard);
        }

        //------------------------------ PUT / PATCH -----------------------------------

        // PUT: api/users/{id} : Cập nhật người dùng theo ID
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateUser(int id, UpdateUserDto userDto, CancellationToken cancellationToken = default)
        {
            if (userDto == null) return BadRequest("User data is required.");

            var currentUserId = User.GetUserId();
            if (currentUserId == 0) return Unauthorized();

            // IDOR check: Chỉ Admin hoặc SuperAdmin mới có quyền chỉnh sửa tài khoản của người khác
            if (!User.IsInRole("Admin") && !User.IsInRole("SuperAdmin") && currentUserId != id)
            {
                return Forbid();
            }

            var updatedUser = await _userService.UpdateUserAsync(id, userDto, cancellationToken);
            if (updatedUser == null) return NotFound();
            return Ok(updatedUser);
        }

        // POST: api/users/me/avatar : Tải lên avatar cho người dùng hiện tại
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpPost("me/avatar")]
        public async Task<IActionResult> UploadAvatar(IFormFile file, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            if (file == null || file.Length == 0)
            {
                return BadRequest("Không có tệp nào được tải lên.");
            }

            var (url, _) = await _uploadAssetsService.UploadImageAsync(file, "avatars");
            if (string.IsNullOrEmpty(url))
            {
                return BadRequest("Tải ảnh lên Cloudinary thất bại.");
            }

            var updateDto = new UpdateUserDto { AvatarUrl = url };
            var updatedUser = await _userService.UpdateUserAsync(userId, updateDto, cancellationToken);
            return Ok(updatedUser);
        }

        // PATCH: api/users/{userId}/role : Gán role cho user
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPatch("{userId:int}/role")]
        public async Task<IActionResult> AssignRoleToUser(int userId, [FromBody] AssignRoleDto assignDto)
        {
            var result = await _userService.AssignRoleToUserAsync(userId, assignDto.RoleName);
            if (!result) return NotFound("User not found or invalid role.");
            return Ok("Role assigned successfully.");
        }

        // PATCH: api/users/{userId}/status : Ban / Unban người dùng
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPatch("{userId:int}/status")]
        public async Task<IActionResult> UpdateUserStatus(int userId, [FromBody] UpdateUserStatusDto statusDto)
        {
            var result = await _userService.UpdateUserStatusAsync(userId, statusDto.IsActive);
            if (!result) return BadRequest("User not found or action not permitted (cannot ban a SuperAdmin).");
            return Ok(new { Message = statusDto.IsActive ? "User unbanned successfully." : "User banned successfully." });
        }

        // PATCH: api/users/me/fcm-token : Cập nhật FCM Token cho thiết bị
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpPatch("me/fcm-token")]
        public async Task<IActionResult> UpdateFcmToken([FromBody] FcmTokenDto dto)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var result = await _userService.UpdateFcmTokenAsync(userId, dto.Token);
            if (!result) return NotFound();
            return NoContent();
        }

        //------------------------------ DELETE -----------------------------------

        // DELETE: api/users/{id} : Xóa người dùng theo ID
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var result = await _userService.DeleteUserAsync(id);
            if (!result) return NotFound();
            return NoContent();
        }

        // DELETE: api/users/{userId}/pets/{petId} : Xóa gán pet
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpDelete("{userId:int}/pets/{petId:int}")]
        public async Task<IActionResult> RemovePetFromUser(int userId, int petId)
        {
            var result = await _userOwnedPetService.RemovePetFromUserAsync(userId, petId);
            return result ? NoContent() : NotFound("Gán pet không tồn tại.");
        }

        // GET: api/users/me/usage : Lấy hạn mức AI/Speech và mức tiêu thụ của người dùng hiện tại
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpGet("me/usage")]
        public async Task<IActionResult> GetMyUsage(
            [FromQuery] string? periodMonth = null,
            CancellationToken cancellationToken = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            if (_userUsageBudgetService is null)
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { Message = "Usage service is unavailable." });

            var snapshot = await _userUsageBudgetService.GetUserSnapshotAsync(userId, periodMonth, cancellationToken);
            return Ok(snapshot);
        }

        // GET: api/users/me/vocabulary-sets/{vocabularySetId} : Lấy thông tin đăng ký bộ từ vựng của user hiện tại
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpGet("me/vocabulary-sets/{vocabularySetId:int}")]
        public async Task<IActionResult> GetUserVocabularySetProgress(int vocabularySetId)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            var progress = await _userVocabularySetService.GetUserVocabularySetAsync(userId, vocabularySetId);
            if (progress == null) return NotFound("No progress found for the specified vocabulary set.");
            return Ok(progress);
        }

        // POST: api/users/me/vocabulary-sets/{vocabularySetId} : Đăng ký bộ từ vựng cho user hiện tại
        [Authorize(Roles = "User")]
        [HttpPost("me/vocabulary-sets/{vocabularySetId:int}")]
        public async Task<IActionResult> EnrollVocabularySet(int vocabularySetId)
        {
            if (vocabularySetId <= 0) return BadRequest("Invalid VocabularySet ID");

            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            try
            {
                await _userVocabularySetService.AddVocabularySetToUserAsync(userId, vocabularySetId);
                return Created(
                    $"/api/users/me/vocabulary-sets/{vocabularySetId}",
                    new { message = "VocabularySet added successfully", userId, vocabularySetId });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        // DELETE: api/users/me/vocabulary-sets/{vocabularySetId} : Hủy đăng ký bộ từ vựng cho user hiện tại
        [Authorize(Roles = "User")]
        [HttpDelete("me/vocabulary-sets/{vocabularySetId:int}")]
        public async Task<IActionResult> UnenrollVocabularySet(int vocabularySetId)
        {
            if (vocabularySetId <= 0) return BadRequest("Invalid VocabularySet ID");

            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var removed = await _userVocabularySetService.RemoveVocabularySetFromUserAsync(userId, vocabularySetId);
            if (!removed) return NotFound("Bạn chưa đăng ký bộ từ vựng này.");
            return NoContent();
        }


    }
}
