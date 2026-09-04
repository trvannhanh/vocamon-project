using Microsoft.Extensions.Logging;
using WordSoul.Application.DTOs.Achievement;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Application.Exceptions;

namespace WordSoul.Application.Services
{
    public class AchievementService : IAchievementService
    {
        private readonly IUnitOfWork _uow;
        private readonly ILogger<AchievementService> _logger;

        public AchievementService(IUnitOfWork uow, ILogger<AchievementService> logger)
        {
            _uow = uow;
            _logger = logger;
        }

        //---------------------CREATE-------------------
        public async Task<AchievementDto> CreateAchievementAsync(
            CreateAchievementDto createAchievementDto,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(createAchievementDto.Name))
            {
                _logger.LogError("Achievement Name is required for creating Achievement");
                throw new ArgumentException("Name is required.", nameof(createAchievementDto.Name));
            }

            try
            {
                _logger.LogInformation("Creating Achievement {AchievementName}", createAchievementDto.Name);

                var achievement = new Achievement
                {
                    Name = createAchievementDto.Name,
                    Description = createAchievementDto.Description,
                    ConditionType = createAchievementDto.ConditionType,
                    ConditionValue = createAchievementDto.ConditionValue,
                    TierGroupCode = NormalizeTierGroupCode(createAchievementDto.TierGroupCode),
                    TierOrder = createAchievementDto.TierOrder,
                    RewardItemId = createAchievementDto.RewardItemId,
                    RewardXp = createAchievementDto.RewardXp
                };

                await _uow.Achievement.CreateAchievementAsync(achievement, ct);

                await _uow.SaveChangesAsync(ct);

                _logger.LogInformation("Successfully created achievement {AchievementName}", achievement.Name);

                return new AchievementDto
                {
                    Id = achievement.Id,
                    Name = achievement.Name,
                    Description = achievement.Description,
                    ConditionType = achievement.ConditionType.ToString(),
                    ConditionValue = achievement.ConditionValue,
                    TierGroupCode = achievement.TierGroupCode,
                    TierOrder = achievement.TierOrder,
                    RewardItemId = achievement.RewardItemId,
                    RewardXp = achievement.RewardXp,
                    ItemImageUrl = achievement?.Item?.ImageUrl,
                    ItemName = achievement?.Item?.Name,
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating achievement");
                throw new Exception($"Error creating achievement : {ex.Message}", ex);
            }
        }

        //------------------------------READ------------------------------
        public async Task<List<AchievementDto>> GetAchievementsAsync(
            ConditionType? conditionType,
            int pageNumber = 1,
            int pageSize = 10,
            CancellationToken ct = default)
        {
            if (pageNumber < 1 || pageSize < 1)
                throw new ArgumentException("pageNumber and pageSize must be greater than 0.");

            var achievements = await _uow.Achievement
                .GetAchievementsAsync(conditionType, pageNumber, pageSize, ct);

            return achievements.Select(a => new AchievementDto
            {
                Id = a.Id,
                Name = a.Name,
                Description = a.Description,
                ConditionType = a.ConditionType.ToString(),
                ConditionValue = a.ConditionValue,
                TierGroupCode = a.TierGroupCode,
                TierOrder = a.TierOrder,
                RewardItemId = a.RewardItemId,
                RewardXp = a.RewardXp,
                ItemName = a.Item?.Name,
                ItemImageUrl = a.Item?.ImageUrl,
            }).ToList();
        }

        public async Task<AchievementDto> GetAchievementByIdAsync(
            int achievementId,
            CancellationToken ct = default)
        {
            var achievement = await _uow.Achievement.GetAchievementByIdAsync(achievementId, ct);

            if (achievement == null)
            {
                _logger.LogWarning("Achievement with ID: {AchievementId} not found", achievementId);
                throw new NotFoundException(nameof(Achievement), achievementId);
            }

            return new AchievementDto
            {
                Id = achievement.Id,
                Name = achievement.Name,
                Description = achievement.Description,
                ConditionType = achievement.ConditionType.ToString(),
                ConditionValue = achievement.ConditionValue,
                TierGroupCode = achievement.TierGroupCode,
                TierOrder = achievement.TierOrder,
                RewardItemId = achievement.RewardItemId,
                RewardXp = achievement.RewardXp,
                ItemName = achievement.Item?.Name,
                ItemImageUrl = achievement.Item?.ImageUrl,
            };
        }

        public async Task<AchievementDto?> UpdateAchievementAsync(
            int id,
            UpdateAchievementDto dto,
            CancellationToken ct = default)
        {
            var achievement = await _uow.Achievement.GetAchievementByIdAsync(id, ct);
            if (achievement == null) return null;

            achievement.Name = dto.Name;
            achievement.Description = dto.Description;
            achievement.ConditionType = dto.ConditionType;
            achievement.ConditionValue = dto.ConditionValue;
            achievement.TierGroupCode = NormalizeTierGroupCode(dto.TierGroupCode);
            achievement.TierOrder = dto.TierOrder;
            achievement.RewardItemId = dto.RewardItemId;
            achievement.RewardXp = dto.RewardXp;

            await _uow.SaveChangesAsync(ct);

            return new AchievementDto
            {
                Id = achievement.Id,
                Name = achievement.Name,
                Description = achievement.Description,
                ConditionType = achievement.ConditionType.ToString(),
                ConditionValue = achievement.ConditionValue,
                TierGroupCode = achievement.TierGroupCode,
                TierOrder = achievement.TierOrder,
                RewardItemId = achievement.RewardItemId,
                RewardXp = achievement.RewardXp,
                ItemName = achievement.Item?.Name,
                ItemImageUrl = achievement.Item?.ImageUrl,
            };
        }

        public async Task InitializeUserAchievementsAsync(
            int userId,
            CancellationToken ct = default)
        {
            var achievements = await _uow.Achievement
                .GetAchievementsAsync(null, 1, int.MaxValue, ct);

            var existing = await _uow.UserAchievement
                .GetUserAchievementByUserAsync(userId, ct);

            var existingIds = existing
                .Select(x => x.AchievementId)
                .ToHashSet();

            var toCreate = achievements
                .Where(a => !existingIds.Contains(a.Id))
                .Select(a => new UserAchievement
                {
                    UserId = userId,
                    AchievementId = a.Id,
                    ProgressValue = 0,
                    IsCompleted = false
                });

            foreach (var ua in toCreate)
                await _uow.UserAchievement.CreateUserAchievementAsync(ua, ct);

            await _uow.SaveChangesAsync(ct);
        }

        public async Task<bool> DeleteAchievementAsync(int achievementId, CancellationToken ct = default)
        {
            var deleted = await _uow.Achievement.DeleteAchievementAsync(achievementId, ct);
            if (!deleted) return false;
            await _uow.SaveChangesAsync(ct);
            return true;
        }

        private static string? NormalizeTierGroupCode(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
    }
}
