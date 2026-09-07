using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WordSoul.Application.DTOs.Gym;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Infrastructure.Persistence
{
    /// <summary>
    /// Quản lý tiến trình Gym Leader: kiểm tra điều kiện mở khóa và trả về thông tin Gym kèm trạng thái user.
    /// </summary>
    public class GymLeaderService : IGymLeaderService
    {
        private readonly WordSoulDbContext _db;
        private readonly ILogger<GymLeaderService> _logger;
        private readonly IRoomUnlockEvaluator _roomUnlockEvaluator;
        private readonly IRoomUnlockService _roomUnlockService;

        public GymLeaderService(
            WordSoulDbContext db,
            ILogger<GymLeaderService> logger,
            IRoomUnlockEvaluator roomUnlockEvaluator,
            IRoomUnlockService roomUnlockService)
        {
            _db = db;
            _logger = logger;
            _roomUnlockEvaluator = roomUnlockEvaluator;
            _roomUnlockService = roomUnlockService;
        }

        /// <inheritdoc />
        public async Task<List<GymLeaderDto>> GetAllGymsForUserAsync(int userId, CancellationToken ct = default)
        {
            await _roomUnlockService.ReconcileEligibleAsync(
                userId, RoomUnlockTriggerSources.ProgressionReconciliation, ct);
            var user = await _db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId, ct)
                ?? throw new KeyNotFoundException($"User {userId} not found");

            var gymLeaders = await _db.GymLeaders
                .AsNoTracking()
                .OrderBy(gl => gl.GymOrder)
                .ToListAsync(ct);

            var userProgresses = await _db.UserGymProgresses
                .AsNoTracking()
                .Where(ugp => ugp.UserId == userId)
                .ToListAsync(ct);
            var evaluations = await _roomUnlockEvaluator.EvaluateAllAsync(userId, ct);

            var result = new List<GymLeaderDto>();

            foreach (var gym in gymLeaders)
            {
                var progress = userProgresses.FirstOrDefault(ugp => ugp.GymLeaderId == gym.Id);
                result.Add(MapToDto(gym, progress, user.XP, evaluations[gym.Id]));
            }

            return result;
        }

        /// <inheritdoc />
        public async Task<GymLeaderDto?> GetGymDetailAsync(int userId, int gymId, CancellationToken ct = default)
        {
            var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
            if (user == null) return null;

            var gym = await _db.GymLeaders.AsNoTracking().FirstOrDefaultAsync(gl => gl.Id == gymId, ct);
            if (gym == null) return null;

            await _roomUnlockService.RecordEligibleAsync(
                userId, gymId, RoomUnlockTriggerSources.ProgressionReconciliation, ct);

            var progress = await _db.UserGymProgresses
                .AsNoTracking()
                .FirstOrDefaultAsync(ugp => ugp.UserId == userId && ugp.GymLeaderId == gymId, ct);

            var evaluation = await _roomUnlockEvaluator.EvaluateAsync(userId, gymId, ct);
            return MapToDto(gym, progress, user.XP, evaluation!);
        }

        /// <inheritdoc />
        public async Task CheckAndUnlockGymsAsync(int userId, CancellationToken ct = default)
        {
            await _roomUnlockService.ReconcileEligibleAsync(
                userId, RoomUnlockTriggerSources.ProgressionReconciliation, ct);
        }

        public async Task<List<AdminGymLeaderDto>> AdminGetAllGymsAsync(CancellationToken ct = default)
        {
            var gyms = await _db.GymLeaders
                .Include(g => g.GymLeaderPets)
                    .ThenInclude(gp => gp.Pet)
                .OrderBy(g => g.GymOrder)
                .ToListAsync(ct);

            return gyms.Select(MapToAdminDto).ToList();
        }

        public async Task<AdminGymLeaderDto> AdminUpdateGymAsync(int id, GymUpdateDto dto, CancellationToken ct = default)
        {
            var gym = await _db.GymLeaders
                .Include(g => g.GymLeaderPets)
                    .ThenInclude(gp => gp.Pet)
                .FirstOrDefaultAsync(g => g.Id == id, ct);

            if (gym == null) throw new KeyNotFoundException($"Gym Leader {id} not found");

            gym.Name = dto.Name;
            gym.Description = dto.Description;
            gym.XpThreshold = dto.XpThreshold;

            foreach (var pet in gym.GymLeaderPets)
            {
                pet.BotAvgResponseMs = dto.AiReactionTimeMs;
                pet.BotAccuracy = Math.Clamp(dto.BotAccuracy, 0.0, 1.0);
            }

            await _db.SaveChangesAsync(ct);
            return MapToAdminDto(gym);
        }

        public async Task<AdminGymLeaderDto> AdminUpdateRoomDependencyAsync(
            int id,
            RoomDependencyUpdateDto dto,
            CancellationToken ct = default)
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var gyms = await _db.GymLeaders
                .Include(gym => gym.GymLeaderPets)
                    .ThenInclude(link => link.Pet)
                .OrderBy(gym => gym.GymOrder)
                .ToListAsync(ct);
            var target = gyms.SingleOrDefault(gym => gym.Id == id)
                ?? throw new KeyNotFoundException($"Gym Leader {id} not found");

            target.PrerequisiteGymLeaderId = dto.PrerequisiteRoomId;
            target.IsActive = dto.IsActive;
            RoomDependencyGraphPolicy.Analyze(gyms.Select(gym => new RoomDependencyNode(
                gym.Id,
                gym.GymOrder,
                gym.IsActive,
                gym.PrerequisiteGymLeaderId)));

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return MapToAdminDto(target);
        }


        // ── Private Helpers ───────────────────────────────────────────────────

        private static GymLeaderDto MapToDto(
            Domain.Entities.GymLeader gym,
            Domain.Entities.UserGymProgress? progress,
            int userXp,
            RoomUnlockEvaluation evaluation)
        {
            bool isOnCooldown = progress?.IsOnCooldown(evaluation.EvaluatedAtUtc) ?? false;
            DateTime? cooldownEndsAt = progress?.RetryAvailableAtUtc;

            return new GymLeaderDto
            {
                Id = gym.Id,
                GymOrder = gym.GymOrder,
                Name = gym.Name,
                Title = gym.Title,
                Description = gym.Description,
                AvatarUrl = gym.AvatarUrl,
                BadgeName = gym.BadgeName,
                BadgeImageUrl = gym.BadgeImageUrl,
                Theme = gym.Theme.ToString(),
                RequiredCefrLevel = gym.RequiredCefrLevel.ToString(),
                XpThreshold = gym.XpThreshold,
                VocabThreshold = gym.VocabThreshold,
                RequiredMemoryState = gym.RequiredMemoryState,
                RequiredLevel = gym.RequiredLevel,
                RequiredSrsMasteredWords = gym.RequiredSrsMasteredWords,
                PrerequisiteRoomId = gym.PrerequisiteGymLeaderId,
                EffectivePrerequisiteRoomId = evaluation.EffectivePrerequisiteRoomId,
                IsActive = gym.IsActive,
                DependencyGraphVersion = RoomDependencyGraphPolicy.ContractVersion,
                UnlockCriteriaVersion = gym.UnlockCriteriaVersion,
                QuestionCount = gym.QuestionCount,
                XpReward = gym.XpReward,
                Status = evaluation.Status == "COMPLETED"
                    ? GymStatus.Defeated
                    : evaluation.IsUnlocked ? GymStatus.Unlocked : GymStatus.Locked,
                TotalAttempts = progress?.TotalAttempts ?? 0,
                BestScore = progress?.BestScore ?? 0,
                DefeatedAt = progress?.DefeatedAt,
                FirstClearedAtUtc = progress?.FirstClearedAtUtc ?? progress?.DefeatedAt,
                HighScore = progress?.BestScore ?? 0,
                BestStarRating = progress?.BestStarRating ?? 0,
                TotalClearsCount = progress?.TotalClearsCount ?? 0,
                ClearPolicyVersion = progress?.ClearPolicyVersion,
                FirstClearRewardDisposition = progress?.FirstClearRewardDisposition,
                IsOnCooldown = isOnCooldown,
                CooldownEndsAt = isOnCooldown ? cooldownEndsAt : null,
                CurrentXp = userXp,
                CurrentVocabCount = evaluation.CurrentSrsMasteredWords,
                CurrentLevel = evaluation.CurrentLevel,
                CurrentSrsMasteredWords = evaluation.CurrentSrsMasteredWords,
                IsUnlocked = evaluation.IsUnlocked,
                UnlockEvaluatedAtUtc = evaluation.EvaluatedAtUtc,
                MissingPrerequisites = evaluation.MissingPrerequisites.Select(item => new RoomUnlockRequirementDto
                {
                    Code = item.Code,
                    Source = item.Source,
                    SourceVersion = item.SourceVersion,
                    Required = item.Required,
                    Current = item.Current,
                    Message = item.Message
                }).ToList(),
            };
        }

        private static AdminGymLeaderDto MapToAdminDto(Domain.Entities.GymLeader gym)
        {
            return new AdminGymLeaderDto
            {
                Id = gym.Id,
                GymOrder = gym.GymOrder,
                Name = gym.Name,
                Title = gym.Title,
                Description = gym.Description,
                AvatarUrl = gym.AvatarUrl,
                BadgeName = gym.BadgeName,
                BadgeImageUrl = gym.BadgeImageUrl,
                Theme = gym.Theme.ToString(),
                RequiredCefrLevel = gym.RequiredCefrLevel.ToString(),
                XpThreshold = gym.XpThreshold,
                VocabThreshold = gym.VocabThreshold,
                RequiredLevel = gym.RequiredLevel,
                RequiredSrsMasteredWords = gym.RequiredSrsMasteredWords,
                PrerequisiteRoomId = gym.PrerequisiteGymLeaderId,
                IsActive = gym.IsActive,
                DependencyGraphVersion = RoomDependencyGraphPolicy.ContractVersion,
                UnlockCriteriaVersion = gym.UnlockCriteriaVersion,
                QuestionCount = gym.QuestionCount,
                XpReward = gym.XpReward,
                GymLeaderPets = gym.GymLeaderPets.Select(gp => new AdminGymLeaderPetDto
                {
                    Id = gp.Id,
                    SlotIndex = gp.SlotIndex,
                    Nickname = gp.Nickname,
                    BotAccuracy = gp.BotAccuracy,
                    BotAvgResponseMs = gp.BotAvgResponseMs,
                    Level = gp.Level,
                    Pet = gp.Pet == null ? null : new AdminPetDto
                    {
                        Id = gp.Pet.Id,
                        Name = gp.Pet.Name,
                        ImageUrl = gp.Pet.ImageUrl
                    }
                }).ToList()
            };
        }
    }
}
