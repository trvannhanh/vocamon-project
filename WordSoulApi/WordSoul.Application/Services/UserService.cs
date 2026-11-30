using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using WordSoul.Application.Common;
using WordSoul.Application.DTOs.Admin;
using WordSoul.Application.DTOs.Common;
using WordSoul.Application.DTOs.User;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Application.Services
{
    public class UserService : IUserService
    {
        private readonly IUnitOfWork _uow;
        private readonly IActivityLogService _activityLogService;
        private readonly ILogger<UserService> _logger;
        private readonly ITimeProvider? _timeProvider;
        private readonly ISystemConfigurationService? _sysConfig;

        public UserService(
            IUnitOfWork uow,
            IActivityLogService activityLogService,
            ILogger<UserService> logger,
            ITimeProvider? timeProvider = null,
            ISystemConfigurationService? sysConfig = null)
        {
            _uow = uow;
            _activityLogService = activityLogService;
            _logger = logger;
            _timeProvider = timeProvider;
            _sysConfig = sysConfig;
        }

        // ============================================================================
        // READ
        // ============================================================================

        /// <summary>
        /// Lấy danh sách người dùng với bộ lọc và phân trang.
        /// </summary>
        public async Task<IEnumerable<UserDto>> GetAllUsersAsync(
            string? name = null,
            string? email = null,
            UserRole? role = null,
            int pageNumber = 1,
            int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Fetching users - Name: {Name}, Email: {Email}, Role: {Role}, Page: {Page}", 
                name, email, role, pageNumber);

            var users = await _uow.User.GetAllUsersAsync(name, email, role, null, null, pageNumber, pageSize, cancellationToken);

            return users.Select(u => new UserDto
            {
                Id = u.Id,
                Username = u.Username,
                Email = u.Email,
                Role = u.Role.ToString(),
                CreatedAt = u.CreatedAt,
                IsActive = u.IsActive
            });
        }

        /// <summary>
        /// Lấy thông tin chi tiết người dùng kèm thống kê: level, streak, pet active, v.v.
        /// </summary>
        /// <exception cref="KeyNotFoundException">Khi không tìm thấy user.</exception>
        public async Task<UserDetailDto> GetUserByIdAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Fetching detailed profile for user ID {UserId}", userId);

            var user = await _uow.User.GetUserWithRelationsAsync(userId, cancellationToken)
                ?? throw new KeyNotFoundException($"User with ID {userId} not found.");

            var utcNow = _timeProvider?.UtcNow ?? DateTime.UtcNow;
            var sessionDates = await _uow.User.GetLearningSessionDatesAsync(userId, cancellationToken);
            var freezeHistories = (await _uow.User.GetStreakFreezeHistoriesAsync(userId, cancellationToken)) ?? [];
            var frozenDates = freezeHistories.Select(f => f.FrozenVietnamDate.Date).ToHashSet();

            var todayVn = VietnamTimeHelper.GetVietnamToday(utcNow);
            var yesterdayVn = todayVn.AddDays(-1);
            var dayBeforeYesterdayVn = todayVn.AddDays(-2);
            var studyDatesVn = sessionDates.Select(VietnamTimeHelper.ToVietnamDate).ToHashSet();

            var wasProtectedYesterday = frozenDates.Contains(yesterdayVn);
            if (!wasProtectedYesterday
                && user.StreakFreezeCount > 0
                && !studyDatesVn.Contains(todayVn)
                && !studyDatesVn.Contains(yesterdayVn)
                && (studyDatesVn.Contains(dayBeforeYesterdayVn) || frozenDates.Contains(dayBeforeYesterdayVn)))
            {
                await _uow.User.AddStreakFreezeHistoryAsync(new UserStreakFreezeHistory
                {
                    UserId = user.Id,
                    FrozenVietnamDate = yesterdayVn,
                    CostGrowthMaterial = 0,
                    Source = "AUTO_ON_MISSED_DAY",
                    CreatedAtUtc = utcNow
                }, cancellationToken);

                user.StreakFreezeCount--;
                await _uow.SaveChangesAsync(cancellationToken);

                frozenDates.Add(yesterdayVn);
                wasProtectedYesterday = true;
            }

            var (streakDays, isStreakAtRiskToday) = ComputeStreakStatus(
                sessionDates,
                frozenDates,
                utcNow);

            var growthBalance = _uow.UserOwnedPet is null
                ? 0
                : (await _uow.UserOwnedPet.GetGrowthMaterialBalanceAsync(userId, cancellationToken))?.Quantity ?? 0;

            var (freezeCost, maxFreezes) = await ResolveStreakFreezeConfigAsync(cancellationToken);

            var activePet = user.UserOwnedPets?.FirstOrDefault(p => p.IsActive);
            var activePetImageUrl = activePet?.Pet is { } activePetEntity
                ? activePetEntity.ImageRightsCleared
                    ? activePetEntity.ImageUrl ?? PetService.DefaultPetImageUrl
                    : PetService.DefaultPetImageUrl
                : null;

            return new UserDetailDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                Role = user.Role.ToString(),
                CreatedAt = user.CreatedAt,
                IsActive = user.IsActive,
                TotalXP = user.XP,
                TotalAP = user.AP,
                HintBalance = user.HintBalance,
                Level = RoomUnlockPolicy.CalculatePlayerLevel(user.XP),
                StreakDays = streakDays,
                IsStreakAtRiskToday = isStreakAtRiskToday,
                StreakFreezeCount = user.StreakFreezeCount,
                MaxStreakFreezes = maxFreezes,
                GrowthMaterialBalance = growthBalance,
                StreakFreezeCostGrowthMaterial = freezeCost,
                WasStreakProtectedYesterday = wasProtectedYesterday,
                PetCount = user.UserOwnedPets?.Count ?? 0,
                AvatarUrl = user.AvatarUrl ?? activePetImageUrl,
                PetActiveId = activePet?.PetId,
                PvpRating = user.PvpRating,
                PvpWins = user.PvpWins,
                PvpLosses = user.PvpLosses,
                ListeningMutedUntilUtc = user.ListeningMutedUntilUtc,
                SpeakingMutedUntilUtc = user.SpeakingMutedUntilUtc,
            };
        }

        /// <summary>
        /// Lấy bảng xếp hạng người chơi theo XP hoặc AP.
        /// </summary>
        public async Task<List<LeaderBoardDto>> GetLeaderBoardAsync(
            bool? topXP = null,
            bool? topAP = null,
            int pageNumber = 1,
            int pageSize = 50,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Fetching leaderboard - TopXP: {TopXP}, TopAP: {TopAP}", topXP, topAP);

            var users = await _uow.User.GetAllUsersAsync(
                name: null,
                email: null,
                role: UserRole.User,
                topXP,
                topAP,
                pageNumber: pageNumber,
                pageSize: pageSize,
                cancellationToken: cancellationToken);

            return users.Select(u => new LeaderBoardDto
            {
                UserId = u.Id,
                UserName = u.Username,
                TotalXP = u.XP,
                TotalAP = u.AP,
                //Level = u.XP / 100,
                //AvatarUrl = u.UserOwnedPets?.FirstOrDefault(p => p.IsActive)?.Pet.ImageUrl
            }).ToList();
        }

        // ============================================================================
        // UPDATE
        // ============================================================================

        /// <summary>
        /// Cập nhật thông tin cơ bản của người dùng.
        /// </summary>
        public async Task<UserDetailDto> UpdateUserAsync(
            int id,
            UpdateUserDto dto,
            CancellationToken cancellationToken = default)
        {
            var user = await _uow.User.GetUserByIdAsync(id, cancellationToken)
                ?? throw new KeyNotFoundException($"User with ID {id} not found.");

            if (dto.Username != null && dto.Username != user.Username)
            {
                if (await _uow.Auth.UserExistsAsync(dto.Username, cancellationToken))
                {
                    throw new ArgumentException("Tên người dùng đã tồn tại.");
                }
                user.Username = dto.Username;
            }

            if (dto.AvatarUrl == "clear" || dto.AvatarUrl == "")
            {
                user.AvatarUrl = null;
            }
            else if (!string.IsNullOrEmpty(dto.AvatarUrl))
            {
                user.AvatarUrl = dto.AvatarUrl;
            }

            await _uow.User.UpdateUserAsync(user, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("User {UserId} updated basic profile details", id);

            return await GetUserByIdAsync(id, cancellationToken);
        }

        /// <summary>
        /// Cập nhật trạng thái hoạt động (ban/unban) của người dùng.
        /// </summary>
        public async Task<bool> UpdateUserStatusAsync(
            int userId,
            bool isActive,
            CancellationToken cancellationToken = default)
        {
            var user = await _uow.User.GetUserByIdAsync(userId, cancellationToken);
            if (user == null)
            {
                _logger.LogWarning("Attempt to update status for non-existent user ID {UserId}", userId);
                return false;
            }

            if (user.Role == UserRole.SuperAdmin)
            {
                _logger.LogWarning("Attempt to ban SuperAdmin user ID {UserId} was rejected", userId);
                return false;
            }

            user.IsActive = isActive;

            // Invalidate refresh token when banning to force logout
            if (!isActive)
            {
                user.RefreshToken = null;
                user.RefreshTokenExpiryTime = null;
            }

            await _uow.User.UpdateUserAsync(user, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            var action = isActive ? "UserUnbanned" : "UserBanned";
            await _activityLogService.CreateActivityLogAsync(
                userId, action, $"User {user.Username} was {(isActive ? "unbanned" : "banned")}", cancellationToken);

            _logger.LogInformation("User {UserId} status set to IsActive={IsActive}", userId, isActive);
            return true;
        }

        /// <summary>
        /// Tiêu thụ 1 Hint của người dùng.
        /// </summary>
        public async Task<bool> ConsumeHintAsync(int userId, CancellationToken cancellationToken = default)
        {
            var user = await _uow.User.GetUserByIdAsync(userId, cancellationToken)
                ?? throw new KeyNotFoundException($"User with ID {userId} not found.");

            if (user.HintBalance <= 0)
                return false; // Hết Hint

            user.HintBalance--;
            await _uow.User.UpdateUserAsync(user, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("User {UserId} consumed a hint. Remaining: {HintBalance}", userId, user.HintBalance);
            return true;
        }

        /// <summary>
        /// Gán vai trò (role) cho người dùng.
        /// </summary>
        /// <returns>true nếu gán thành công.</returns>
        public async Task<bool> AssignRoleToUserAsync(
            int userId,
            string roleName,
            CancellationToken cancellationToken = default)
        {
            var user = await _uow.User.GetUserByIdAsync(userId, cancellationToken);
            if (user == null)
            {
                _logger.LogWarning("Attempt to assign role to non-existent user ID {UserId}", userId);
                return false;
            }

            if (!Enum.TryParse<UserRole>(roleName, ignoreCase: true, out var role))
            {
                _logger.LogWarning("Invalid role name: {RoleName}", roleName);
                return false;
            }

            var oldRole = user.Role;
            user.Role = role;

            await _uow.User.UpdateUserAsync(user, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            await _activityLogService.CreateActivityLogAsync(
                userId, "RoleAssigned", $"Role changed from {oldRole} → {role}", cancellationToken);

            _logger.LogInformation("Role assigned to user {UserId}: {Role}", userId, role);
            return true;
        }

        /// <summary>
        /// Điều chỉnh XP, AP, HintBalance của user bởi admin.
        /// Clamp về 0 nếu kết quả âm. Ghi audit log.
        /// </summary>
        public async Task<AdjustBalanceResultDto> AdjustUserBalanceAsync(
            int userId,
            AdjustBalanceDto dto,
            CancellationToken cancellationToken = default)
        {
            var user = await _uow.User.GetUserByIdAsync(userId, cancellationToken)
                ?? throw new KeyNotFoundException($"User with ID {userId} not found.");

            user.XP = Math.Max(0, user.XP + dto.XpDelta);
            user.AP = Math.Max(0, user.AP + dto.ApDelta);
            user.HintBalance = Math.Max(0, user.HintBalance + dto.HintDelta);

            await _uow.User.UpdateUserAsync(user, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            var logDetails = $"XP {(dto.XpDelta >= 0 ? "+" : "")}{dto.XpDelta}, AP {(dto.ApDelta >= 0 ? "+" : "")}{dto.ApDelta}, Hint {(dto.HintDelta >= 0 ? "+" : "")}{dto.HintDelta}. Reason: {dto.Reason}";
            await _activityLogService.CreateActivityLogAsync(
                userId, "ADMIN_BALANCE_ADJUST", logDetails, cancellationToken);

            _logger.LogInformation("Balance adjusted for user {UserId}: {Details}", userId, logDetails);

            return new AdjustBalanceResultDto
            {
                UserId = userId,
                NewXP = user.XP,
                NewAP = user.AP,
                NewHintBalance = user.HintBalance,
            };
        }

        // ============================================================================
        // DELETE & OTHERS
        // ============================================================================

        public async Task<bool> UpdateFcmTokenAsync(int userId, string token, CancellationToken cancellationToken = default)
        {
            var user = await _uow.User.GetUserByIdAsync(userId, cancellationToken);
            if (user == null) return false;

            user.FcmToken = token;
            await _uow.User.UpdateUserAsync(user, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
            
            _logger.LogInformation("FCM Token updated for user {UserId}", userId);
            return true;
        }

        /// <summary>
        /// Xóa mềm hoặc cứng người dùng (tùy implementation trong repo).
        /// </summary>
        public async Task<bool> DeleteUserAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            var user = await _uow.User.GetUserByIdAsync(id, cancellationToken);
            if (user == null)
                return false;

            var result = await _uow.User.DeleteUserAsync(id, cancellationToken);
            if (result)
            {
                await _uow.SaveChangesAsync(cancellationToken);
                _logger.LogWarning("User {UserId} has been deleted", id);
            }

            return result;
        }

        // ============================================================================
        // ADMIN CREATE / BULK CREATE
        // ============================================================================

        public async Task<UserDto> CreateUserByAdminAsync(
            AdminCreateUserDto dto,
            bool callerIsSuperAdmin,
            CancellationToken cancellationToken = default)
        {
            var error = await ValidateAdminCreateUserAsync(
                dto, callerIsSuperAdmin, new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                new HashSet<string>(StringComparer.OrdinalIgnoreCase), 0, cancellationToken);
            if (error is not null)
            {
                if (error.ErrorCode == "FORBIDDEN_ROLE")
                    throw new UnauthorizedAccessException(error.Message);
                throw new ArgumentException(error.Message);
            }

            var entity = BuildUserEntity(dto);
            var created = await _uow.Auth.RegisterUserAsync(entity, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            await _activityLogService.CreateActivityLogAsync(
                created.Id, "AdminUserCreated", $"User {created.Username} ({created.Role}) provisioned by admin.", cancellationToken);

            return MapToUserDto(created);
        }

        public async Task<BulkOperationResultDto<UserDto>> CreateUsersBulkAsync(
            BulkCreateUsersRequestDto request,
            bool callerIsSuperAdmin,
            CancellationToken cancellationToken = default)
        {
            var result = new BulkOperationResultDto<UserDto>
            {
                DryRun = request.DryRun,
                TotalSubmitted = request.Users.Count
            };

            var seenUsernames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var seenEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var validEntities = new List<User>();

            for (var index = 0; index < request.Users.Count; index++)
            {
                var item = request.Users[index];
                var error = await ValidateAdminCreateUserAsync(
                    item, callerIsSuperAdmin, seenUsernames, seenEmails, index, cancellationToken);
                if (error is not null)
                {
                    result.Errors.Add(error);
                    continue;
                }

                seenUsernames.Add(item.Username.Trim());
                seenEmails.Add(item.Email.Trim());
                validEntities.Add(BuildUserEntity(item));
            }

            result.FailedCount = result.Errors.Count;

            if (request.DryRun || result.Errors.Count > 0 || validEntities.Count == 0)
            {
                if (request.DryRun && result.Errors.Count == 0)
                {
                    result.CreatedItems = validEntities.Select(MapToUserDto).ToList();
                    result.SucceededCount = validEntities.Count;
                }
                return result;
            }

            foreach (var entity in validEntities)
            {
                await _uow.Auth.RegisterUserAsync(entity, cancellationToken);
            }
            await _uow.SaveChangesAsync(cancellationToken);

            result.CreatedItems = validEntities.Select(MapToUserDto).ToList();
            result.SucceededCount = validEntities.Count;
            return result;
        }

        private async Task<BulkOperationRowErrorDto?> ValidateAdminCreateUserAsync(
            AdminCreateUserDto dto,
            bool callerIsSuperAdmin,
            ISet<string> seenUsernames,
            ISet<string> seenEmails,
            int rowIndex,
            CancellationToken ct)
        {
            var username = dto.Username?.Trim() ?? string.Empty;
            var email = dto.Email?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(username) || username.Length < 3)
                return new BulkOperationRowErrorDto { RowIndex = rowIndex, Key = username, ErrorCode = "INVALID_USERNAME", Message = "Username must be at least 3 characters." };

            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
                return new BulkOperationRowErrorDto { RowIndex = rowIndex, Key = username, ErrorCode = "INVALID_EMAIL", Message = "A valid email address is required." };

            if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
                return new BulkOperationRowErrorDto { RowIndex = rowIndex, Key = username, ErrorCode = "INVALID_PASSWORD", Message = "Password must be at least 6 characters." };

            if (!callerIsSuperAdmin && dto.Role != UserRole.User)
                return new BulkOperationRowErrorDto { RowIndex = rowIndex, Key = username, ErrorCode = "FORBIDDEN_ROLE", Message = "Only SuperAdmin can provision Admin or SuperAdmin accounts." };

            if (seenUsernames.Contains(username) || await _uow.Auth.UserExistsAsync(username, ct))
                return new BulkOperationRowErrorDto { RowIndex = rowIndex, Key = username, ErrorCode = "DUPLICATE_USERNAME", Message = $"Username '{username}' already exists." };

            if (seenEmails.Contains(email) || await _uow.Auth.EmailExistsAsync(email, ct))
                return new BulkOperationRowErrorDto { RowIndex = rowIndex, Key = email, ErrorCode = "DUPLICATE_EMAIL", Message = $"Email '{email}' already exists." };

            return null;
        }

        private static User BuildUserEntity(AdminCreateUserDto dto)
        {
            var user = new User
            {
                Username = dto.Username.Trim(),
                Email = dto.Email.Trim(),
                Role = dto.Role,
                IsActive = dto.IsActive,
                XP = Math.Max(0, dto.XP),
                AP = Math.Max(0, dto.AP),
                HintBalance = Math.Max(0, dto.HintBalance),
                CreatedAt = DateTime.UtcNow
            };
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, dto.Password);
            return user;
        }

        private static UserDto MapToUserDto(User u) => new()
        {
            Id = u.Id,
            Username = u.Username ?? string.Empty,
            Email = u.Email ?? string.Empty,
            Role = u.Role.ToString(),
            CreatedAt = u.CreatedAt,
            IsActive = u.IsActive
        };

        public async Task<PurchaseStreakFreezeResultDto> PurchaseStreakFreezeAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            if (userId <= 0)
                throw new ArgumentException("UserId must be greater than zero.", nameof(userId));

            var (cost, maxFreezes) = await ResolveStreakFreezeConfigAsync(cancellationToken);
            var user = await _uow.User.GetTrackedUserByIdAsync(userId, cancellationToken)
                ?? throw new KeyNotFoundException($"User with ID {userId} not found.");

            if (user.StreakFreezeCount >= maxFreezes)
                throw new InvalidOperationException($"Maximum streak freeze capacity ({maxFreezes}) reached.");

            var balance = await _uow.UserOwnedPet.GetGrowthMaterialBalanceAsync(userId, cancellationToken);
            var currentBalance = balance?.Quantity ?? 0;
            if (balance is null || currentBalance < cost)
                throw new InvalidOperationException($"Insufficient growth material balance ({currentBalance}/{cost}).");

            var utcNow = _timeProvider?.UtcNow ?? DateTime.UtcNow;
            var tx = await _uow.BeginTransactionAsync(cancellationToken);
            try
            {
                var before = balance.Quantity;
                balance.Quantity -= cost;
                balance.UpdatedAtUtc = utcNow;
                user.StreakFreezeCount++;

                await _uow.UserOwnedPet.AddGrowthMaterialLedgerAsync(new PetGrowthMaterialLedgerEntry
                {
                    UserId = userId,
                    SourceModule = "M06",
                    ReferenceEventId = $"streak-freeze:{userId}:{Guid.NewGuid():N}",
                    ReasonCode = "STREAK_FREEZE_PURCHASE",
                    DeltaAmount = -cost,
                    BalanceBefore = before,
                    BalanceAfter = balance.Quantity,
                    CreatedAtUtc = utcNow
                }, cancellationToken);

                await _uow.SaveChangesAsync(cancellationToken);
                if (tx is not null)
                    await tx.CommitAsync(cancellationToken);
            }
            finally
            {
                if (tx is not null)
                    await tx.DisposeAsync();
            }

            await _activityLogService.CreateActivityLogAsync(
                userId,
                "StreakFreezePurchased",
                $"Exchanged {cost} Growth Material for 1 Streak Freeze ({user.StreakFreezeCount}/{maxFreezes}).",
                cancellationToken);

            return new PurchaseStreakFreezeResultDto(
                user.StreakFreezeCount,
                maxFreezes,
                balance.Quantity,
                cost);
        }

        private async Task<(int CostGrowthMaterial, int MaxFreezes)> ResolveStreakFreezeConfigAsync(
            CancellationToken ct)
        {
            var rawCost = _sysConfig is null
                ? PetEffortCompensationPolicy.DefaultStreakFreezeCostGrowthMaterial
                : await _sysConfig.GetValueAsync(
                    "StreakFreezeCostGrowthMaterial",
                    PetEffortCompensationPolicy.DefaultStreakFreezeCostGrowthMaterial,
                    ct);
            var rawMax = _sysConfig is null
                ? PetEffortCompensationPolicy.DefaultMaxStreakFreezes
                : await _sysConfig.GetValueAsync(
                    "MaxStreakFreezes",
                    PetEffortCompensationPolicy.DefaultMaxStreakFreezes,
                    ct);

            var cost = rawCost > 0 ? rawCost : PetEffortCompensationPolicy.DefaultStreakFreezeCostGrowthMaterial;
            var max = rawMax > 0 ? rawMax : PetEffortCompensationPolicy.DefaultMaxStreakFreezes;
            return (cost, max);
        }

        // ============================================================================
        // PRIVATE HELPERS
        // ============================================================================

        /// <summary>
        /// Tính chuỗi ngày học liên tiếp (streak) theo ngày Việt Nam (UTC+7),
        /// chỉ dựa trên các phiên học đã hoàn thành (EndTime UTC).
        /// </summary>
        internal static (int StreakDays, bool IsStreakAtRiskToday) ComputeStreakStatus(
            IReadOnlyList<DateTime> completionTimestampsUtc,
            DateTime utcNow) =>
            ComputeStreakStatus(completionTimestampsUtc, frozenVietnamDates: null, utcNow);

        internal static (int StreakDays, bool IsStreakAtRiskToday) ComputeStreakStatus(
            IReadOnlyList<DateTime> completionTimestampsUtc,
            IReadOnlyCollection<DateTime>? frozenVietnamDates,
            DateTime utcNow)
        {
            var hasStudyDates = completionTimestampsUtc is { Count: > 0 };
            var hasFrozenDates = frozenVietnamDates is { Count: > 0 };
            if (!hasStudyDates && !hasFrozenDates)
                return (0, false);

            var studyDates = hasStudyDates
                ? completionTimestampsUtc!.Select(VietnamTimeHelper.ToVietnamDate).ToHashSet()
                : [];
            var activeDates = new HashSet<DateTime>(studyDates);
            if (hasFrozenDates)
            {
                foreach (var d in frozenVietnamDates!)
                {
                    activeDates.Add(d.Date);
                }
            }

            var today = VietnamTimeHelper.GetVietnamToday(utcNow);
            var yesterday = today.AddDays(-1);
            var hasToday = studyDates.Contains(today);

            if (!hasToday && !activeDates.Contains(yesterday))
                return (0, false);

            int streak = 0;
            var current = hasToday ? today : yesterday;

            while (activeDates.Contains(current))
            {
                streak++;
                current = current.AddDays(-1);
            }

            return (streak, !hasToday);
        }
    }
}
