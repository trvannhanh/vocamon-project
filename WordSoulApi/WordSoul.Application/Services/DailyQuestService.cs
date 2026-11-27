
using Microsoft.Extensions.Logging;
using WordSoul.Application.DTOs.Common;
using WordSoul.Application.DTOs.DailyQuest;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services
{
    public class DailyQuestService : IDailyQuestService
    {
        private readonly IUnitOfWork _uow;
        private readonly IUserInventoryService _inventoryService;
        private readonly ILogger<DailyQuestService> _logger;

        public DailyQuestService(IUnitOfWork uow, IUserInventoryService inventoryService,
            ILogger<DailyQuestService> logger)
        {
            _uow = uow;
            _inventoryService = inventoryService;
            _logger = logger;
        }

        public async Task GenerateDailyQuestsForUserAsync(
            int userId,
            CancellationToken ct = default)
        {
            // Sử dụng UtcNow để tránh lỗi timezone, chỉ lấy phần Date để so sánh
            var today = DateTime.UtcNow.Date;

            // Check đã generate chưa
            var existing = await _uow.UserDailyQuest
                .GetUserDailyQuestsByUserAndDateAsync(userId, today, ct);

            // Nếu đã tồn tại, không tạo lại để tránh trùng lặp và reset tiến độ
            if (existing.Count != 0)
                return;

            // Lấy tất cả quest template đang active (có thể có thêm logic lọc theo level, loại quest,...)
            var activeTemplates = await _uow.DailyQuest
                .GetActiveQuestsAsync(ct);

            // Tạo UserDailyQuest cho mỗi template và lưu vào database
            foreach (var template in activeTemplates)
            {
                var userQuest = new UserDailyQuest
                {
                    UserId = userId,
                    DailyQuestId = template.Id,
                    Progress = 0,
                    IsCompleted = false,
                    IsClaimed = false,
                    QuestDate = today
                };

                await _uow.UserDailyQuest
                    .CreateUserDailyQuestAsync(userQuest, ct);
            }

            await _uow.SaveChangesAsync(ct);
        }

        public async Task<List<UserDailyQuest>> GetUserDailyQuestsAsync(
            int userId,
            DateTime date,
            CancellationToken ct = default)
        {
            var quests = await _uow.UserDailyQuest
                .GetUserDailyQuestsByUserAndDateAsync(userId, date.Date, ct);

            if (quests.Count == 0 && date.Date == DateTime.UtcNow.Date)
            {
                await GenerateDailyQuestsForUserAsync(userId, ct);
                quests = await _uow.UserDailyQuest
                    .GetUserDailyQuestsByUserAndDateAsync(userId, date.Date, ct);
            }

            return quests;
        }

        //  Lấy danh sách quest template đang active
        public async Task<List<DailyQuestDto>> GetActiveQuestsAsync(
            CancellationToken ct = default)
        {
            var quests = await _uow.DailyQuest.GetActiveQuestsAsync(ct);

            return quests.Select(MapToQuestDto).ToList();
        }

        // Lấy danh sách toàn bộ quest template (bao gồm quest đang tắt) cho Admin
        public async Task<List<DailyQuestDto>> GetAllQuestsAsync(
            bool? isActive = null,
            CancellationToken ct = default)
        {
            var quests = await _uow.DailyQuest.GetAllQuestsAsync(isActive, ct);

            return quests.Select(MapToQuestDto).ToList();
        }

        private static DailyQuestDto MapToQuestDto(DailyQuest q) => new()
        {
            Id = q.Id,
            Title = q.Title,
            Description = q.Description,
            QuestType = q.QuestType.ToString(),
            TargetValue = q.TargetValue,
            RewardType = q.RewardType.ToString(),
            RewardValue = q.RewardValue,
            RewardReferenceId = q.RewardReferenceId,
            IsActive = q.IsActive,
            CreatedAt = q.CreatedAt
        };

        // Tạo quest template mới
        public async Task<DailyQuestDto> CreateQuestAsync(
            CreateDailyQuestDto dto,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                throw new ArgumentException("Title is required.", nameof(dto.Title));

            if (dto.TargetValue <= 0)
                throw new ArgumentException("TargetValue must be greater than zero.", nameof(dto.TargetValue));

            if (dto.RewardValue <= 0)
                throw new ArgumentException("RewardValue must be greater than zero.", nameof(dto.RewardValue));

            // Validate RewardReferenceId khi RewardType là Item hoặc Pet
            if ((dto.RewardType == RewardType.Item || dto.RewardType == RewardType.Pet)
                && dto.RewardReferenceId == null)
            {
                throw new ArgumentException(
                    "RewardReferenceId is required when RewardType is Item or Pet.",
                    nameof(dto.RewardReferenceId));
            }

            var quest = new DailyQuest
            {
                Title = dto.Title,
                Description = dto.Description,
                QuestType = dto.QuestType,
                TargetValue = dto.TargetValue,
                RewardType = dto.RewardType,
                RewardValue = dto.RewardValue,
                RewardReferenceId = dto.RewardReferenceId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _uow.DailyQuest.CreateQuestAsync(quest, ct);
            await _uow.SaveChangesAsync(ct);

            _logger.LogInformation("Created new DailyQuest: {Title}", quest.Title);

            return MapToQuestDto(quest);
        }

        public async Task<BulkOperationResultDto<DailyQuestDto>> CreateQuestsBulkAsync(
            BulkCreateDailyQuestsRequestDto request,
            CancellationToken ct = default)
        {
            var result = new BulkOperationResultDto<DailyQuestDto>
            {
                DryRun = request.DryRun,
                TotalSubmitted = request.Quests.Count
            };

            var entities = new List<DailyQuest>();
            for (var index = 0; index < request.Quests.Count; index++)
            {
                var dto = request.Quests[index];
                if (string.IsNullOrWhiteSpace(dto.Title))
                {
                    result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, ErrorCode = "TITLE_REQUIRED", Message = "Quest title is required." });
                    continue;
                }
                if (!Enum.IsDefined(dto.QuestType))
                {
                    result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, Key = dto.Title, ErrorCode = "INVALID_QUEST_TYPE", Message = "Invalid QuestType." });
                    continue;
                }
                if (dto.TargetValue <= 0)
                {
                    result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, Key = dto.Title, ErrorCode = "INVALID_TARGET_VALUE", Message = "TargetValue must be greater than zero." });
                    continue;
                }
                if (!Enum.IsDefined(dto.RewardType))
                {
                    result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, Key = dto.Title, ErrorCode = "INVALID_REWARD_TYPE", Message = "Invalid RewardType." });
                    continue;
                }
                if (dto.RewardValue <= 0)
                {
                    result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, Key = dto.Title, ErrorCode = "INVALID_REWARD_VALUE", Message = "RewardValue must be greater than zero." });
                    continue;
                }

                if (dto.RewardType == RewardType.Item)
                {
                    if (dto.RewardReferenceId is null || await _uow.Item.GetItemByIdAsync(dto.RewardReferenceId.Value, ct) is null)
                    {
                        result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, Key = dto.Title, ErrorCode = "REWARD_ITEM_NOT_FOUND", Message = $"Reward Item ID '{dto.RewardReferenceId}' was not found." });
                        continue;
                    }
                }
                else if (dto.RewardType == RewardType.Pet)
                {
                    if (dto.RewardReferenceId is null || await _uow.Pet.GetPetByIdAsync(dto.RewardReferenceId.Value, ct) is null)
                    {
                        result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, Key = dto.Title, ErrorCode = "REWARD_PET_NOT_FOUND", Message = $"Reward Pet ID '{dto.RewardReferenceId}' was not found." });
                        continue;
                    }
                }

                entities.Add(new DailyQuest
                {
                    Title = dto.Title.Trim(),
                    Description = dto.Description?.Trim(),
                    QuestType = dto.QuestType,
                    TargetValue = dto.TargetValue,
                    RewardType = dto.RewardType,
                    RewardValue = dto.RewardValue,
                    RewardReferenceId = dto.RewardReferenceId,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
            }

            result.FailedCount = result.Errors.Count;
            if (request.DryRun || result.Errors.Count > 0 || entities.Count == 0)
            {
                if (request.DryRun && result.Errors.Count == 0)
                {
                    result.CreatedItems = entities.Select(MapToQuestDto).ToList();
                    result.SucceededCount = result.CreatedItems.Count;
                }
                return result;
            }

            foreach (var quest in entities)
                await _uow.DailyQuest.CreateQuestAsync(quest, ct);
            await _uow.SaveChangesAsync(ct);

            result.CreatedItems = entities.Select(MapToQuestDto).ToList();
            result.SucceededCount = result.CreatedItems.Count;
            return result;
        }

        public async Task<DailyQuestDto?> UpdateQuestAsync(
            int id,
            UpdateDailyQuestDto dto,
            CancellationToken ct = default)
        {
            var quest = await _uow.DailyQuest.GetByIdAsync(id, ct);
            if (quest == null) return null;

            quest.Title = dto.Title;
            quest.Description = dto.Description;
            quest.QuestType = dto.QuestType;
            quest.TargetValue = dto.TargetValue;
            quest.RewardType = dto.RewardType;
            quest.RewardValue = dto.RewardValue;
            quest.RewardReferenceId = dto.RewardReferenceId;
            quest.IsActive = dto.IsActive;

            await _uow.DailyQuest.UpdateQuestAsync(quest, ct);
            await _uow.SaveChangesAsync(ct);

            return new DailyQuestDto
            {
                Id = quest.Id,
                Title = quest.Title,
                Description = quest.Description,
                QuestType = quest.QuestType.ToString(),
                TargetValue = quest.TargetValue,
                RewardType = quest.RewardType.ToString(),
                RewardValue = quest.RewardValue,
                RewardReferenceId = quest.RewardReferenceId,
                IsActive = quest.IsActive,
                CreatedAt = quest.CreatedAt
            };
        }

        // 3. Bật/tắt trạng thái active của quest template
        public async Task ToggleQuestActiveAsync(
            int questId,
            CancellationToken ct = default)
        {
            var quest = await _uow.DailyQuest.GetByIdAsync(questId, ct)
                ?? throw new KeyNotFoundException($"DailyQuest with ID {questId} not found.");

            quest.IsActive = !quest.IsActive;

            await _uow.DailyQuest.UpdateQuestAsync(quest, ct);
            await _uow.SaveChangesAsync(ct);

            _logger.LogInformation(
                "DailyQuest {QuestId} is now {Status}",
                questId, quest.IsActive ? "active" : "inactive");
        }

        // 4. Nhận phần thưởng cho quest đã hoàn thành
        public async Task<ClaimQuestRewardResponseDto> ClaimRewardAsync(
            int userId,
            int userDailyQuestId,
            CancellationToken ct = default)
        {
            // Lấy UserDailyQuest và kiểm tra ownership
            var userQuest = await _uow.UserDailyQuest.GetByIdAsync(userDailyQuestId, ct)
                ?? throw new KeyNotFoundException($"UserDailyQuest with ID {userDailyQuestId} not found.");

            if (userQuest.UserId != userId)
                throw new UnauthorizedAccessException("You do not own this quest.");

            if (!userQuest.IsCompleted)
                throw new InvalidOperationException("Quest is not completed yet.");

            if (userQuest.IsClaimed)
                throw new InvalidOperationException("Reward has already been claimed.");

            var quest = userQuest.DailyQuest
                ?? throw new InvalidOperationException("Quest template data is missing.");

            // Xử lý từng loại reward
            await using var transaction = await _uow.BeginTransactionAsync(ct);
            try
            {
                string rewardMessage = await ProcessRewardAsync(userId, quest, ct);

                // Đánh dấu đã claim
                userQuest.IsClaimed = true;
                await _uow.UserDailyQuest.UpdateUserDailyQuestAsync(userQuest, ct);
                await _uow.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);

                _logger.LogInformation(
                    "User {UserId} claimed reward for quest {QuestId}",
                    userId, quest.Id);

                return new ClaimQuestRewardResponseDto
                {
                    RewardType = quest.RewardType.ToString(),
                    RewardValue = quest.RewardValue,
                    RewardReferenceId = quest.RewardReferenceId,
                    Message = rewardMessage
                };
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        }

        // Helper: xử lý phần thưởng theo RewardType
        private async Task<string> ProcessRewardAsync(
            int userId,
            DailyQuest quest,
            CancellationToken ct)
        {
            switch (quest.RewardType)
            {
                case RewardType.XP:
                    await _uow.User.UpdateUserXPAndAPAsync(userId, quest.RewardValue, 0, ct);
                    return $"You earned {quest.RewardValue} XP!";

                case RewardType.AP:
                    await _uow.User.UpdateUserXPAndAPAsync(userId, 0, quest.RewardValue, ct);
                    return $"You earned {quest.RewardValue} AP!";

                case RewardType.Item:
                    if (quest.RewardReferenceId == null)
                        throw new InvalidOperationException("Reward item ID is missing.");

                    await _inventoryService.AddItemToUserAsync(
                        userId, quest.RewardReferenceId.Value, quest.RewardValue, ct);

                    return $"You received {quest.RewardValue} item(s)!";

                default:
                    _logger.LogWarning(
                        "Unknown RewardType {RewardType} for quest {QuestId}",
                        quest.RewardType, quest.Id);
                    throw new InvalidOperationException($"Unsupported reward type: {quest.RewardType}");
            }
        }

        public async Task UpdateQuestProgressAsync(
            int userId,
            QuestType questType,
            int increment = 1,
            double? accuracy = null,
            CancellationToken ct = default)
        {
            await UpdateQuestProgressForDateAsync(userId, questType, DateTime.UtcNow, increment, accuracy, ct);
        }

        public async Task UpdateQuestProgressForDateAsync(int userId, QuestType questType,
            DateTime occurredAtUtc, int increment = 1, double? accuracy = null, CancellationToken ct = default)
        {
            if (occurredAtUtc.Kind != DateTimeKind.Utc || increment <= 0)
                throw new ArgumentException("Quest event requires a UTC occurrence time and positive increment.");
            if (_uow.HasActiveTransaction)
            {
                await UpdateQuestProgressCoreAsync(
                    userId,
                    questType,
                    increment,
                    accuracy,
                    occurredAtUtc.Date,
                    ct);
                return;
            }

            await using var transaction = await _uow.BeginTransactionAsync(ct);
            try
            {
                await UpdateQuestProgressCoreAsync(
                    userId,
                    questType,
                    increment,
                    accuracy,
                    occurredAtUtc.Date,
                    ct);
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        }

        private async Task UpdateQuestProgressCoreAsync(
            int userId,
            QuestType questType,
            int increment,
            double? accuracy,
            DateTime questDate,
            CancellationToken ct)
        {
            var quests = await _uow.UserDailyQuest
                .GetUserDailyQuestsByUserAndDateAsync(userId, questDate, ct);

            var targetQuest = quests
                .FirstOrDefault(q => q.DailyQuest!.QuestType == questType);

            if (targetQuest == null || targetQuest.IsCompleted)
                return;

            switch (questType)
            {
                case QuestType.Learn:
                case QuestType.Review:
                case QuestType.Catch:
                case QuestType.Pronunciation:
                    targetQuest.Progress += increment;
                    break;

                case QuestType.Accuracy:
                    if (accuracy.HasValue && accuracy.Value >= 0.8)
                        targetQuest.Progress += 1;
                    break;
            }

            if (targetQuest.Progress >= targetQuest.DailyQuest!.TargetValue)
            {
                targetQuest.Progress = targetQuest.DailyQuest.TargetValue;
                targetQuest.IsCompleted = true;
            }

            await _uow.SaveChangesAsync(ct);
        }

        public async Task<bool> DeleteQuestAsync(int questId, CancellationToken ct = default)
        {
            var found = await _uow.DailyQuest.DeleteQuestAsync(questId, ct);
            if (!found) return false;
            await _uow.SaveChangesAsync(ct);
            return true;
        }

    }
}
