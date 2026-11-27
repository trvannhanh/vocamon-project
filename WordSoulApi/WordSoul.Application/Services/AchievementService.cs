using Microsoft.Extensions.Logging;
using WordSoul.Application.DTOs.Achievement;
using WordSoul.Application.DTOs.Common;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Policies;
using WordSoul.Application.Common;
using System.Data;

namespace WordSoul.Application.Services
{
    public class AchievementService : IAchievementService
    {
        private readonly IUnitOfWork _uow;
        private readonly ILogger<AchievementService> _logger;
        private readonly ITimeProvider _timeProvider;
        public const string InitializationPolicyVersion = "M07-ACHIEVEMENT-INITIALIZATION-1.0";

        public AchievementService(IUnitOfWork uow, ILogger<AchievementService> logger, ITimeProvider timeProvider)
        {
            _uow = uow;
            _logger = logger;
            _timeProvider = timeProvider;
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
                    LearningValue = NormalizeRequired(createAchievementDto.LearningValue),
                    SourceEventType = NormalizeRequired(createAchievementDto.SourceEventType),
                    ProgressUnit = createAchievementDto.ProgressUnit,
                    EffectiveFromUtc = createAchievementDto.EffectiveFromUtc,
                    EffectiveUntilUtc = createAchievementDto.EffectiveUntilUtc,
                    Visibility = createAchievementDto.Visibility,
                    HiddenHint = NormalizeOptional(createAchievementDto.HiddenHint),
                    SeasonCode = NormalizeCodeOptional(createAchievementDto.SeasonCode),
                    RewardClaimUntilUtc = createAchievementDto.RewardClaimUntilUtc,
                    RewardPackageCode = NormalizeCode(createAchievementDto.RewardPackageCode),
                    DefinitionVersion = NormalizeRequired(createAchievementDto.DefinitionVersion),
                    RewardItemId = createAchievementDto.RewardItemId,
                    RewardXp = createAchievementDto.RewardXp
                };

                LongTermAchievementDefinitionPolicy.Validate(achievement);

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
                    LearningValue = achievement.LearningValue,
                    SourceEventType = achievement.SourceEventType,
                    ProgressUnit = achievement.ProgressUnit,
                    EffectiveFromUtc = achievement.EffectiveFromUtc,
                    EffectiveUntilUtc = achievement.EffectiveUntilUtc,
                    Visibility = achievement.Visibility,
                    HiddenHint = achievement.HiddenHint,
                    SeasonCode = achievement.SeasonCode,
                    RewardClaimUntilUtc = achievement.RewardClaimUntilUtc,
                    RetiredAtUtc = achievement.RetiredAtUtc,
                    RetirementReason = achievement.RetirementReason,
                    RewardPackageCode = achievement.RewardPackageCode,
                    DefinitionVersion = achievement.DefinitionVersion,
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

        public async Task<BulkOperationResultDto<AchievementDto>> CreateAchievementsBulkAsync(
            BulkCreateAchievementsRequestDto request,
            CancellationToken ct = default)
        {
            var result = new BulkOperationResultDto<AchievementDto>
            {
                DryRun = request.DryRun,
                TotalSubmitted = request.Achievements.Count
            };

            var nowUtc = _timeProvider.UtcNow;
            var entities = new List<Achievement>();

            for (var index = 0; index < request.Achievements.Count; index++)
            {
                var item = request.Achievements[index];
                if (string.IsNullOrWhiteSpace(item.Name))
                {
                    result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, ErrorCode = "NAME_REQUIRED", Message = "Achievement name is required." });
                    continue;
                }

                var progressUnit = item.ProgressUnit;
                var sourceEventType = item.SourceEventType;
                if (item.AutoMapProgressRule && LongTermAchievementDefinitionPolicy.TryGetRule(item.ConditionType, out var mappedUnit, out var mappedSource))
                {
                    progressUnit ??= mappedUnit;
                    sourceEventType ??= mappedSource;
                }

                var effectiveFrom = item.EffectiveFromUtc.HasValue ? AsUtc(item.EffectiveFromUtc.Value) : nowUtc;
                var effectiveUntil = item.EffectiveUntilUtc.HasValue ? AsUtc(item.EffectiveUntilUtc.Value) : (DateTime?)null;
                var rewardClaimUntil = item.RewardClaimUntilUtc.HasValue ? AsUtc(item.RewardClaimUntilUtc.Value) : (DateTime?)null;

                var achievement = new Achievement
                {
                    Name = item.Name.Trim(),
                    Description = item.Description?.Trim(),
                    ConditionType = item.ConditionType,
                    ConditionValue = item.ConditionValue,
                    TierGroupCode = NormalizeTierGroupCode(item.TierGroupCode),
                    TierOrder = item.TierOrder,
                    LearningValue = NormalizeRequired(item.LearningValue),
                    SourceEventType = NormalizeRequired(sourceEventType),
                    ProgressUnit = progressUnit ?? AchievementProgressUnit.LearnedVocabularySense,
                    EffectiveFromUtc = effectiveFrom,
                    EffectiveUntilUtc = effectiveUntil,
                    Visibility = item.Visibility,
                    HiddenHint = NormalizeOptional(item.HiddenHint),
                    SeasonCode = NormalizeCodeOptional(item.SeasonCode),
                    RewardClaimUntilUtc = rewardClaimUntil,
                    RewardPackageCode = NormalizeCode(item.RewardPackageCode),
                    DefinitionVersion = NormalizeRequired(item.DefinitionVersion),
                    RewardItemId = null,
                    RewardXp = 0
                };

                try
                {
                    LongTermAchievementDefinitionPolicy.Validate(achievement);
                    entities.Add(achievement);
                }
                catch (Exception ex)
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = index,
                        Key = item.Name,
                        ErrorCode = "POLICY_VALIDATION_FAILED",
                        Message = ex.Message
                    });
                }
            }

            result.FailedCount = result.Errors.Count;
            if (request.DryRun || result.Errors.Count > 0 || entities.Count == 0)
            {
                if (request.DryRun && result.Errors.Count == 0)
                {
                    result.CreatedItems = entities.Select(MapToAchievementDto).ToList();
                    result.SucceededCount = result.CreatedItems.Count;
                }
                return result;
            }

            foreach (var achievement in entities)
                await _uow.Achievement.CreateAchievementAsync(achievement, ct);
            await _uow.SaveChangesAsync(ct);

            result.CreatedItems = entities.Select(MapToAchievementDto).ToList();
            result.SucceededCount = result.CreatedItems.Count;
            return result;
        }

        private static AchievementDto MapToAchievementDto(Achievement a) => new()
        {
            Id = a.Id,
            Name = a.Name,
            Description = a.Description,
            ConditionType = a.ConditionType.ToString(),
            ConditionValue = a.ConditionValue,
            TierGroupCode = a.TierGroupCode,
            TierOrder = a.TierOrder,
            LearningValue = a.LearningValue,
            SourceEventType = a.SourceEventType,
            ProgressUnit = a.ProgressUnit,
            EffectiveFromUtc = a.EffectiveFromUtc,
            EffectiveUntilUtc = a.EffectiveUntilUtc,
            Visibility = a.Visibility,
            HiddenHint = a.HiddenHint,
            SeasonCode = a.SeasonCode,
            RewardClaimUntilUtc = a.RewardClaimUntilUtc,
            RetiredAtUtc = a.RetiredAtUtc,
            RetirementReason = a.RetirementReason,
            RewardPackageCode = a.RewardPackageCode,
            DefinitionVersion = a.DefinitionVersion,
            RewardItemId = a.RewardItemId,
            RewardXp = a.RewardXp,
            ItemImageUrl = a.Item?.ImageUrl,
            ItemName = a.Item?.Name
        };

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
                LearningValue = a.LearningValue,
                SourceEventType = a.SourceEventType,
                ProgressUnit = a.ProgressUnit,
                EffectiveFromUtc = a.EffectiveFromUtc,
                EffectiveUntilUtc = a.EffectiveUntilUtc,
                Visibility = a.Visibility,
                HiddenHint = a.HiddenHint,
                SeasonCode = a.SeasonCode,
                RewardClaimUntilUtc = a.RewardClaimUntilUtc,
                RetiredAtUtc = a.RetiredAtUtc,
                RetirementReason = a.RetirementReason,
                RewardPackageCode = a.RewardPackageCode,
                DefinitionVersion = a.DefinitionVersion,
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
                LearningValue = achievement.LearningValue,
                SourceEventType = achievement.SourceEventType,
                ProgressUnit = achievement.ProgressUnit,
                EffectiveFromUtc = achievement.EffectiveFromUtc,
                EffectiveUntilUtc = achievement.EffectiveUntilUtc,
                Visibility = achievement.Visibility,
                HiddenHint = achievement.HiddenHint,
                SeasonCode = achievement.SeasonCode,
                RewardClaimUntilUtc = achievement.RewardClaimUntilUtc,
                RetiredAtUtc = achievement.RetiredAtUtc,
                RetirementReason = achievement.RetirementReason,
                RewardPackageCode = achievement.RewardPackageCode,
                DefinitionVersion = achievement.DefinitionVersion,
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
            achievement.LearningValue = NormalizeRequired(dto.LearningValue);
            achievement.SourceEventType = NormalizeRequired(dto.SourceEventType);
            achievement.ProgressUnit = dto.ProgressUnit;
            achievement.EffectiveFromUtc = dto.EffectiveFromUtc;
            achievement.EffectiveUntilUtc = dto.EffectiveUntilUtc;
            achievement.Visibility = dto.Visibility;
            achievement.HiddenHint = NormalizeOptional(dto.HiddenHint);
            achievement.SeasonCode = NormalizeCodeOptional(dto.SeasonCode);
            achievement.RewardClaimUntilUtc = dto.RewardClaimUntilUtc;
            achievement.RewardPackageCode = NormalizeCode(dto.RewardPackageCode);
            achievement.DefinitionVersion = NormalizeRequired(dto.DefinitionVersion);
            achievement.RewardItemId = dto.RewardItemId;
            achievement.RewardXp = dto.RewardXp;

            LongTermAchievementDefinitionPolicy.Validate(achievement);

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
                LearningValue = achievement.LearningValue,
                SourceEventType = achievement.SourceEventType,
                ProgressUnit = achievement.ProgressUnit,
                EffectiveFromUtc = achievement.EffectiveFromUtc,
                EffectiveUntilUtc = achievement.EffectiveUntilUtc,
                Visibility = achievement.Visibility,
                HiddenHint = achievement.HiddenHint,
                SeasonCode = achievement.SeasonCode,
                RewardClaimUntilUtc = achievement.RewardClaimUntilUtc,
                RetiredAtUtc = achievement.RetiredAtUtc,
                RetirementReason = achievement.RetirementReason,
                RewardPackageCode = achievement.RewardPackageCode,
                DefinitionVersion = achievement.DefinitionVersion,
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
            if (_uow.HasActiveTransaction)
            {
                await InitializeUserAchievementsCoreAsync(userId, ct);
                await _uow.SaveChangesAsync(ct);
                return;
            }

            await using var transaction = await _uow.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            try
            {
                await InitializeUserAchievementsCoreAsync(userId, ct);
                await _uow.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        }

        public async Task<int> InitializeAllUsersAchievementsAsync(CancellationToken ct = default)
        {
            const int pageSize = 200;
            var page = 1;
            var initializedUsers = 0;
            while (true)
            {
                var users = (await _uow.User.GetAllUsersAsync(
                    null, null, UserRole.User, null, null, page, pageSize, ct)).ToList();
                foreach (var user in users)
                {
                    await InitializeUserAchievementsAsync(user.Id, ct);
                    initializedUsers++;
                }

                if (users.Count < pageSize)
                    return initializedUsers;
                page++;
            }
        }

        public async Task<bool> DeleteAchievementAsync(int achievementId, CancellationToken ct = default)
        {
            var achievement = await _uow.Achievement.GetAchievementByIdAsync(achievementId, ct);
            if (achievement is null) return false;
            if (achievement.RetiredAtUtc is not null) return true;

            achievement.RetiredAtUtc = _timeProvider.UtcNow;
            achievement.RetirementReason = "ADMIN_RETIRED";
            await _uow.Achievement.UpdateAchievementAsync(achievement, ct);
            await _uow.SaveChangesAsync(ct);
            return true;
        }

        private static string? NormalizeTierGroupCode(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

        private static string NormalizeCode(string? value) => NormalizeRequired(value).ToUpperInvariant();

        private static string? NormalizeCodeOptional(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

        private static string? NormalizeOptional(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static string NormalizeRequired(string? value) => value?.Trim() ?? string.Empty;

        private async Task InitializeUserAchievementsCoreAsync(int userId, CancellationToken ct)
        {
            var user = await _uow.User.GetUserByIdAsync(userId, ct)
                ?? throw new NotFoundException(nameof(User), userId);
            var achievements = await _uow.Achievement.GetAchievementsAsync(null, 1, int.MaxValue, ct);
            var existing = await _uow.UserAchievement.GetUserAchievementByUserAsync(userId, ct);
            var existingByAchievement = existing.ToDictionary(state => state.AchievementId);
            var now = _timeProvider.UtcNow;
            var accountCreatedAt = AsUtc(user.CreatedAt);

            foreach (var achievement in achievements)
            {
                if (!WasEverEligibleBy(achievement, accountCreatedAt, now))
                    continue;
                if (await _uow.UserAchievement.GetInitializationRecordAsync(userId, achievement.Id, ct) is not null)
                    continue;

                if (!existingByAchievement.TryGetValue(achievement.Id, out var state))
                {
                    state = new UserAchievement
                    {
                        UserId = userId,
                        AchievementId = achievement.Id,
                        ProgressValue = 0,
                        IsCompleted = false
                    };
                    await _uow.UserAchievement.CreateUserAchievementAsync(state, ct);
                }

                DateTime? effectiveFrom = achievement.EffectiveFromUtc is null
                    ? null
                    : AsUtc(achievement.EffectiveFromUtc.Value);
                var isNewUserBaseline = effectiveFrom is not null && accountCreatedAt >= effectiveFrom;
                var cutoff = achievement.EffectiveUntilUtc is null
                    ? now
                    : new[] { now, AsUtc(achievement.EffectiveUntilUtc.Value) }.Min();

                var status = existingByAchievement.ContainsKey(achievement.Id)
                    ? AchievementInitializationStatus.ExistingStatePreserved
                    : isNewUserBaseline
                        ? AchievementInitializationStatus.NewUserBaseline
                        : AchievementInitializationStatus.RetrospectiveIndeterminate;
                var reasonCode = status switch
                {
                    AchievementInitializationStatus.ExistingStatePreserved => "EXISTING_STATE_PRESERVED",
                    AchievementInitializationStatus.NewUserBaseline => "NEW_USER_BASELINE",
                    _ => EvaluateUnavailableHistory(achievement, accountCreatedAt, cutoff).ReasonCode
                };

                await _uow.UserAchievement.CreateInitializationRecordAsync(new AchievementInitializationRecord
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    AchievementId = achievement.Id,
                    Status = status,
                    VerifiedProgress = status switch
                    {
                        AchievementInitializationStatus.NewUserBaseline => 0,
                        AchievementInitializationStatus.ExistingStatePreserved => state.ProgressValue,
                        _ => null
                    },
                    ReasonCode = reasonCode,
                    SourceVersion = status == AchievementInitializationStatus.RetrospectiveIndeterminate
                        ? null
                        : achievement.DefinitionVersion,
                    WindowStartedAtUtc = accountCreatedAt,
                    WindowEndedAtUtc = cutoff,
                    InitializedAtUtc = now,
                    PolicyVersion = InitializationPolicyVersion
                }, ct);
            }
        }

        private static AchievementRetrospectiveResult EvaluateUnavailableHistory(
            Achievement achievement, DateTime accountCreatedAt, DateTime cutoff) =>
            AchievementRetrospectivePolicy.Evaluate(new AchievementRetrospectiveInput(
                achievement.ConditionType,
                AchievementRetrospectivePolicy.GetTrustedSource(achievement.ConditionType),
                0,
                achievement.ConditionValue,
                accountCreatedAt,
                accountCreatedAt,
                cutoff,
                cutoff,
                SourceAvailable: false,
                SourceVersion: null));

        private static bool WasEverEligibleBy(Achievement achievement, DateTime accountCreatedAt, DateTime now)
        {
            if (achievement.EffectiveFromUtc is not null && AsUtc(achievement.EffectiveFromUtc.Value) > now)
                return false;
            if (achievement.RetiredAtUtc is not null && accountCreatedAt >= AsUtc(achievement.RetiredAtUtc.Value))
                return false;
            return achievement.EffectiveUntilUtc is null || accountCreatedAt < AsUtc(achievement.EffectiveUntilUtc.Value);
        }

        private static DateTime AsUtc(DateTime value) =>
            value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }
}
