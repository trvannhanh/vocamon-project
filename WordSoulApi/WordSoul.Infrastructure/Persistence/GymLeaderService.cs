using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WordSoul.Application.DTOs.Common;
using WordSoul.Application.DTOs.Gym;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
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

        public async Task<AdminGymLeaderDto> AdminCreateGymAsync(AdminCreateGymDto dto, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Title) ||
                string.IsNullOrWhiteSpace(dto.Description) || string.IsNullOrWhiteSpace(dto.BadgeName))
                throw new ArgumentException("Name, Title, Description, and BadgeName are required.");

            var existingGyms = await _db.GymLeaders.ToListAsync(ct);
            if (existingGyms.Any(g => g.GymOrder == dto.GymOrder))
                throw new InvalidOperationException($"GymOrder {dto.GymOrder} is already in use.");

            if (dto.PrerequisiteGymLeaderId.HasValue && existingGyms.All(g => g.Id != dto.PrerequisiteGymLeaderId.Value))
                throw new KeyNotFoundException($"Prerequisite GymLeader {dto.PrerequisiteGymLeaderId.Value} not found.");

            if (dto.IsActive && dto.Pets.Count != 3)
                throw new InvalidOperationException("GYM_REQUIRES_THREE_BOSS_PETS_WHEN_ACTIVE");

            var petLookup = await _db.Pets.AsNoTracking().ToListAsync(ct);
            var resolvedSlots = ResolveGymPetSlots(dto.Pets, petLookup);

            var gym = new GymLeader
            {
                GymOrder = dto.GymOrder,
                Name = dto.Name.Trim(),
                Title = dto.Title.Trim(),
                Description = dto.Description.Trim(),
                BadgeName = dto.BadgeName.Trim(),
                AvatarUrl = string.IsNullOrWhiteSpace(dto.AvatarUrl) ? null : dto.AvatarUrl.Trim(),
                BadgeImageUrl = string.IsNullOrWhiteSpace(dto.BadgeImageUrl) ? null : dto.BadgeImageUrl.Trim(),
                Theme = dto.Theme,
                RequiredCefrLevel = dto.RequiredCefrLevel,
                XpThreshold = dto.XpThreshold,
                VocabThreshold = dto.VocabThreshold,
                RequiredLevel = Math.Max(1, dto.RequiredLevel),
                RequiredSrsMasteredWords = Math.Max(0, dto.RequiredSrsMasteredWords),
                PrerequisiteGymLeaderId = dto.PrerequisiteGymLeaderId,
                IsActive = dto.IsActive,
                RequiredMemoryState = string.IsNullOrWhiteSpace(dto.RequiredMemoryState) ? "Learning" : dto.RequiredMemoryState.Trim(),
                XpReward = Math.Max(0, dto.XpReward),
                QuestionCount = Math.Max(1, dto.QuestionCount),
                CooldownHours = Math.Max(0, dto.CooldownHours),
                GymLeaderPets = resolvedSlots
            };

            if (gym.IsActive)
            {
                var syntheticGraph = existingGyms
                    .Select(g => new RoomDependencyNode(g.Id, g.GymOrder, g.IsActive, g.PrerequisiteGymLeaderId))
                    .Append(new RoomDependencyNode(-1, gym.GymOrder, gym.IsActive, gym.PrerequisiteGymLeaderId));
                RoomDependencyGraphPolicy.Analyze(syntheticGraph);
            }

            _db.GymLeaders.Add(gym);
            await _db.SaveChangesAsync(ct);

            var loaded = await _db.GymLeaders
                .Include(g => g.GymLeaderPets)
                .ThenInclude(gp => gp.Pet)
                .FirstAsync(g => g.Id == gym.Id, ct);

            return MapToAdminDto(loaded);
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

            if (!string.IsNullOrWhiteSpace(dto.Title)) gym.Title = dto.Title.Trim();
            if (!string.IsNullOrWhiteSpace(dto.BadgeName)) gym.BadgeName = dto.BadgeName.Trim();
            if (dto.AvatarUrl != null) gym.AvatarUrl = string.IsNullOrWhiteSpace(dto.AvatarUrl) ? null : dto.AvatarUrl.Trim();
            if (dto.BadgeImageUrl != null) gym.BadgeImageUrl = string.IsNullOrWhiteSpace(dto.BadgeImageUrl) ? null : dto.BadgeImageUrl.Trim();
            if (dto.Theme.HasValue) gym.Theme = dto.Theme.Value;
            if (dto.RequiredCefrLevel.HasValue) gym.RequiredCefrLevel = dto.RequiredCefrLevel.Value;
            if (dto.GymOrder.HasValue && dto.GymOrder.Value != gym.GymOrder)
            {
                var orderTaken = await _db.GymLeaders.AnyAsync(g => g.Id != id && g.GymOrder == dto.GymOrder.Value, ct);
                if (orderTaken) throw new InvalidOperationException($"GymOrder {dto.GymOrder.Value} is already in use.");
                gym.GymOrder = dto.GymOrder.Value;
            }
            if (dto.VocabThreshold.HasValue) gym.VocabThreshold = Math.Max(0, dto.VocabThreshold.Value);
            if (dto.RequiredLevel.HasValue) gym.RequiredLevel = Math.Max(1, dto.RequiredLevel.Value);
            if (dto.RequiredSrsMasteredWords.HasValue) gym.RequiredSrsMasteredWords = Math.Max(0, dto.RequiredSrsMasteredWords.Value);
            if (!string.IsNullOrWhiteSpace(dto.RequiredMemoryState)) gym.RequiredMemoryState = dto.RequiredMemoryState.Trim();
            if (dto.XpReward.HasValue) gym.XpReward = Math.Max(0, dto.XpReward.Value);
            if (dto.QuestionCount.HasValue) gym.QuestionCount = Math.Max(1, dto.QuestionCount.Value);
            if (dto.CooldownHours.HasValue) gym.CooldownHours = Math.Max(0, dto.CooldownHours.Value);
            if (dto.IsActive.HasValue)
            {
                if (dto.IsActive.Value && gym.GymLeaderPets.Count != 3)
                    throw new InvalidOperationException("GYM_REQUIRES_THREE_BOSS_PETS_WHEN_ACTIVE");
                gym.IsActive = dto.IsActive.Value;
            }

            foreach (var pet in gym.GymLeaderPets)
            {
                if (dto.AiReactionTimeMs > 0)
                    pet.BotAvgResponseMs = dto.AiReactionTimeMs;
                pet.BotAccuracy = Math.Clamp(dto.BotAccuracy, 0.0, 1.0);
            }

            await _db.SaveChangesAsync(ct);
            return MapToAdminDto(gym);
        }

        public async Task<AdminGymLeaderDto> AdminSetGymPetsAsync(int id, UpdateGymPetsDto dto, CancellationToken ct = default)
        {
            var gym = await _db.GymLeaders
                .Include(g => g.GymLeaderPets)
                .FirstOrDefaultAsync(g => g.Id == id, ct)
                ?? throw new KeyNotFoundException($"Gym Leader {id} not found");

            if (dto.Pets.Count != 3)
                throw new ArgumentException("A Gym Leader battle lineup requires exactly 3 boss pets (slots 0, 1, 2).");

            var petLookup = await _db.Pets.AsNoTracking().ToListAsync(ct);
            var resolved = ResolveGymPetSlots(dto.Pets, petLookup);

            _db.GymLeaderPets.RemoveRange(gym.GymLeaderPets);
            gym.GymLeaderPets.Clear();
            foreach (var slot in resolved)
            {
                slot.GymLeaderId = gym.Id;
                gym.GymLeaderPets.Add(slot);
            }

            if (dto.ActivateIfReady == true)
                gym.IsActive = true;

            await _db.SaveChangesAsync(ct);

            var reloaded = await _db.GymLeaders
                .Include(g => g.GymLeaderPets)
                .ThenInclude(gp => gp.Pet)
                .FirstAsync(g => g.Id == gym.Id, ct);

            return MapToAdminDto(reloaded);
        }

        public async Task<(bool Deleted, bool Deactivated)> AdminDeleteOrDeactivateGymAsync(int id, CancellationToken ct = default)
        {
            var gym = await _db.GymLeaders
                .Include(g => g.GymLeaderPets)
                .FirstOrDefaultAsync(g => g.Id == id, ct)
                ?? throw new KeyNotFoundException($"Gym Leader {id} not found");

            var referencingGyms = await _db.GymLeaders
                .Where(g => g.PrerequisiteGymLeaderId == id)
                .ToListAsync(ct);

            if (referencingGyms.Any(g => g.IsActive))
                throw new InvalidOperationException("Cannot remove or deactivate a Gym Leader referenced by an active dependent Gym.");

            var hasHistory = await _db.BattleSessions.AnyAsync(b => b.GymLeaderId == id, ct) ||
                             await _db.UserGymProgresses.AnyAsync(p => p.GymLeaderId == id, ct);

            if (hasHistory)
            {
                gym.IsActive = false;
                await _db.SaveChangesAsync(ct);
                return (false, true);
            }

            foreach (var inactiveDependent in referencingGyms)
            {
                inactiveDependent.PrerequisiteGymLeaderId = null;
            }

            _db.GymLeaderPets.RemoveRange(gym.GymLeaderPets);
            _db.GymLeaders.Remove(gym);
            await _db.SaveChangesAsync(ct);
            return (true, false);
        }

        public async Task<BulkOperationResultDto<AdminGymLeaderDto>> AdminCreateGymsBulkAsync(
            BulkCreateGymsRequestDto request,
            CancellationToken ct = default)
        {
            var result = new BulkOperationResultDto<AdminGymLeaderDto>
            {
                DryRun = request.DryRun,
                TotalSubmitted = request.Gyms.Count
            };

            if (request.Gyms.Count == 0)
                return result;

            var existingGyms = await _db.GymLeaders.AsNoTracking().ToListAsync(ct);
            var existingOrders = existingGyms.Select(g => g.GymOrder).ToHashSet();
            var existingByName = existingGyms
                .GroupBy(g => g.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            var existingByOrder = existingGyms.ToDictionary(g => g.GymOrder, g => g);

            var petLookup = await _db.Pets.AsNoTracking().ToListAsync(ct);

            var batchOrders = new HashSet<int>();
            var batchNameToTempId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var batchOrderToTempId = new Dictionary<int, int>();
            for (var i = 0; i < request.Gyms.Count; i++)
            {
                var item = request.Gyms[i];
                var tempId = -(i + 1);
                if (!string.IsNullOrWhiteSpace(item.Name))
                    batchNameToTempId.TryAdd(item.Name.Trim(), tempId);
                batchOrderToTempId.TryAdd(item.GymOrder, tempId);
            }

            var prepared = new List<(GymLeader Entity, int TempId, int? PrereqTempId)>();

            for (var i = 0; i < request.Gyms.Count; i++)
            {
                var item = request.Gyms[i];
                var tempId = -(i + 1);

                if (string.IsNullOrWhiteSpace(item.Name) || string.IsNullOrWhiteSpace(item.Title) ||
                    string.IsNullOrWhiteSpace(item.Description) || string.IsNullOrWhiteSpace(item.BadgeName))
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = i,
                        Key = item.Name,
                        ErrorCode = "MISSING_REQUIRED_FIELDS",
                        Message = "Name, Title, Description, and BadgeName are required."
                    });
                    continue;
                }

                if (item.GymOrder < 1 || existingOrders.Contains(item.GymOrder) || !batchOrders.Add(item.GymOrder))
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = i,
                        Key = item.Name,
                        ErrorCode = "DUPLICATE_OR_INVALID_GYM_ORDER",
                        Message = $"GymOrder {item.GymOrder} is invalid or already exists."
                    });
                    continue;
                }

                if (item.IsActive && item.Pets.Count != 3)
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = i,
                        Key = item.Name,
                        ErrorCode = "GYM_REQUIRES_THREE_BOSS_PETS_WHEN_ACTIVE",
                        Message = $"Active gym '{item.Name}' must define exactly 3 boss pets."
                    });
                    continue;
                }

                List<GymLeaderPet> slots;
                try
                {
                    slots = ResolveGymPetSlots(item.Pets, petLookup);
                }
                catch (Exception ex)
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = i,
                        Key = item.Name,
                        ErrorCode = "INVALID_BOSS_PETS",
                        Message = ex.Message
                    });
                    continue;
                }

                int? prereqId = item.PrerequisiteGymLeaderId;
                int? prereqTempId = null;
                if (prereqId is null && item.PrerequisiteGymOrder.HasValue)
                {
                    if (batchOrderToTempId.TryGetValue(item.PrerequisiteGymOrder.Value, out var batchId))
                        prereqTempId = batchId;
                    else if (existingByOrder.TryGetValue(item.PrerequisiteGymOrder.Value, out var existingPrereq))
                        prereqId = existingPrereq.Id;
                    else
                    {
                        result.Errors.Add(new BulkOperationRowErrorDto
                        {
                            RowIndex = i,
                            Key = item.Name,
                            ErrorCode = "PREREQUISITE_GYM_NOT_FOUND",
                            Message = $"PrerequisiteGymOrder {item.PrerequisiteGymOrder.Value} not found."
                        });
                        continue;
                    }
                }
                else if (prereqId is null && !string.IsNullOrWhiteSpace(item.PrerequisiteGymName))
                {
                    var key = item.PrerequisiteGymName.Trim();
                    if (batchNameToTempId.TryGetValue(key, out var batchId))
                        prereqTempId = batchId;
                    else if (existingByName.TryGetValue(key, out var existingPrereq))
                        prereqId = existingPrereq.Id;
                    else
                    {
                        result.Errors.Add(new BulkOperationRowErrorDto
                        {
                            RowIndex = i,
                            Key = item.Name,
                            ErrorCode = "PREREQUISITE_GYM_NOT_FOUND",
                            Message = $"PrerequisiteGymName '{key}' not found."
                        });
                        continue;
                    }
                }
                else if (prereqId.HasValue && existingGyms.All(g => g.Id != prereqId.Value))
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = i,
                        Key = item.Name,
                        ErrorCode = "PREREQUISITE_GYM_NOT_FOUND",
                        Message = $"PrerequisiteGymLeaderId {prereqId.Value} not found."
                    });
                    continue;
                }

                var gym = new GymLeader
                {
                    GymOrder = item.GymOrder,
                    Name = item.Name.Trim(),
                    Title = item.Title.Trim(),
                    Description = item.Description.Trim(),
                    BadgeName = item.BadgeName.Trim(),
                    AvatarUrl = string.IsNullOrWhiteSpace(item.AvatarUrl) ? null : item.AvatarUrl.Trim(),
                    BadgeImageUrl = string.IsNullOrWhiteSpace(item.BadgeImageUrl) ? null : item.BadgeImageUrl.Trim(),
                    Theme = item.Theme,
                    RequiredCefrLevel = item.RequiredCefrLevel,
                    XpThreshold = item.XpThreshold,
                    VocabThreshold = item.VocabThreshold,
                    RequiredLevel = Math.Max(1, item.RequiredLevel),
                    RequiredSrsMasteredWords = Math.Max(0, item.RequiredSrsMasteredWords),
                    PrerequisiteGymLeaderId = prereqId,
                    IsActive = item.IsActive,
                    RequiredMemoryState = string.IsNullOrWhiteSpace(item.RequiredMemoryState) ? "Learning" : item.RequiredMemoryState.Trim(),
                    XpReward = Math.Max(0, item.XpReward),
                    QuestionCount = Math.Max(1, item.QuestionCount),
                    CooldownHours = Math.Max(0, item.CooldownHours),
                    GymLeaderPets = slots
                };
                prepared.Add((gym, tempId, prereqTempId));
            }

            if (result.Errors.Count == 0 && prepared.Count > 0)
            {
                try
                {
                    var nodes = existingGyms
                        .Select(g => new RoomDependencyNode(g.Id, g.GymOrder, g.IsActive, g.PrerequisiteGymLeaderId))
                        .Concat(prepared.Select(p => new RoomDependencyNode(
                            p.TempId,
                            p.Entity.GymOrder,
                            p.Entity.IsActive,
                            p.PrereqTempId ?? p.Entity.PrerequisiteGymLeaderId)));
                    RoomDependencyGraphPolicy.Analyze(nodes);
                }
                catch (RoomDependencyGraphValidationException ex)
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = -1,
                        ErrorCode = ex.Code,
                        Message = ex.Message
                    });
                }
            }

            result.FailedCount = result.Errors.Count;
            if (request.DryRun || result.Errors.Count > 0 || prepared.Count == 0)
            {
                if (request.DryRun && result.Errors.Count == 0)
                {
                    result.CreatedItems = prepared.Select(x => MapToAdminDto(x.Entity)).ToList();
                    result.SucceededCount = result.CreatedItems.Count;
                }
                return result;
            }

            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            foreach (var item in prepared)
                _db.GymLeaders.Add(item.Entity);

            await _db.SaveChangesAsync(ct);

            var tempToReal = prepared.ToDictionary(x => x.TempId, x => x.Entity.Id);
            bool linked = false;
            foreach (var item in prepared)
            {
                if (item.PrereqTempId.HasValue && tempToReal.TryGetValue(item.PrereqTempId.Value, out var realPrereqId))
                {
                    item.Entity.PrerequisiteGymLeaderId = realPrereqId;
                    linked = true;
                }
            }

            if (linked)
                await _db.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);

            var createdIds = prepared.Select(p => p.Entity.Id).ToHashSet();
            var reloaded = await _db.GymLeaders
                .Include(g => g.GymLeaderPets)
                .ThenInclude(gp => gp.Pet)
                .Where(g => createdIds.Contains(g.Id))
                .OrderBy(g => g.GymOrder)
                .ToListAsync(ct);

            result.CreatedItems = reloaded.Select(MapToAdminDto).ToList();
            result.SucceededCount = result.CreatedItems.Count;
            return result;
        }

        private static List<GymLeaderPet> ResolveGymPetSlots(
            IReadOnlyList<GymLeaderPetSlotDto> slots,
            IReadOnlyList<Pet> catalog)
        {
            if (slots.Count == 0)
                return [];

            if (slots.Count != 3)
                throw new ArgumentException("When specifying gym boss pets, exactly 3 slots (0, 1, 2) are required.");

            var distinctSlots = slots.Select(s => s.SlotIndex).Distinct().OrderBy(x => x).ToList();
            if (!distinctSlots.SequenceEqual([0, 1, 2]))
                throw new ArgumentException("Boss pet SlotIndex values must be distinct 0, 1, and 2.");

            var byId = catalog.ToDictionary(p => p.Id);
            var byName = catalog
                .Where(p => !string.IsNullOrWhiteSpace(p.Name))
                .GroupBy(p => p.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            var entities = new List<GymLeaderPet>(3);
            foreach (var slot in slots.OrderBy(s => s.SlotIndex))
            {
                Pet? pet = null;
                if (slot.PetId.HasValue)
                    byId.TryGetValue(slot.PetId.Value, out pet);
                else if (!string.IsNullOrWhiteSpace(slot.PetName))
                    byName.TryGetValue(slot.PetName.Trim(), out pet);

                if (pet is null)
                    throw new KeyNotFoundException($"Pet for slot {slot.SlotIndex} was not found.");
                if (!pet.IsActive)
                    throw new InvalidOperationException($"Pet '{pet.Name}' (ID {pet.Id}) is inactive.");

                entities.Add(new GymLeaderPet
                {
                    SlotIndex = slot.SlotIndex,
                    PetId = pet.Id,
                    Nickname = string.IsNullOrWhiteSpace(slot.Nickname) ? null : slot.Nickname.Trim(),
                    BotAccuracy = Math.Clamp(slot.BotAccuracy, 0.1, 1.0),
                    BotAvgResponseMs = Math.Clamp(slot.BotAvgResponseMs, 500, 30000),
                    Level = Math.Clamp(slot.Level, 1, 100)
                });
            }

            return entities;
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
