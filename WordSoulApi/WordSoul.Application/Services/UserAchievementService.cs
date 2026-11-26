using WordSoul.Application.Common;
using WordSoul.Application.DTOs.Achievement;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services
{
    public class UserAchievementService : IUserAchievementService
    {
        public const string UnlockPolicyVersion = "M07-ACHIEVEMENT-TIER-UNLOCK-1.0";

        private readonly IUnitOfWork _uow;
        private readonly IUserInventoryService _inventoryService;
        private readonly ITimeProvider _timeProvider;

        public UserAchievementService(
            IUnitOfWork uow,
            IUserInventoryService userInventoryService,
            ITimeProvider timeProvider)
        {
            _uow = uow;
            _inventoryService = userInventoryService;
            _timeProvider = timeProvider;
        }

        public async Task<List<UserAchievementDto>> GetUserAchievementsAsync(int userId, CancellationToken ct = default)
        {
            var states = await _uow.UserAchievement.GetUserAchievementByUserAsync(userId, ct);
            var now = _timeProvider.UtcNow;
            return states
                .OrderBy(x => x.Achievement!.TierGroupCode)
                .ThenBy(x => x.Achievement!.TierOrder)
                .ThenBy(x => x.AchievementId)
                .Select(x =>
                {
                    var achievement = x.Achievement!;
                    var revealed = SeasonalAchievementPolicy.IsRevealed(achievement, x);
                    var target = revealed ? achievement.ConditionValue : 0;
                    return new UserAchievementDto
                    {
                        AchievementId = x.AchievementId,
                        Name = revealed ? achievement.Name : SeasonalAchievementPolicy.SecretName,
                        Description = revealed
                            ? achievement.Description
                            : achievement.Visibility == AchievementVisibility.TeaserUntilUnlocked
                                ? achievement.HiddenHint
                                : null,
                        ProgressValue = revealed ? x.ProgressValue : 0,
                        TargetValue = target,
                        TierGroupCode = revealed ? achievement.TierGroupCode : null,
                        TierOrder = revealed ? achievement.TierOrder : 0,
                        ProgressPercent = revealed
                            ? Math.Clamp(x.GetProgressPercent(target), 0, 100)
                            : 0,
                        Remaining = revealed ? x.GetRemaining(target) : 0,
                        IsCompleted = x.IsCompleted,
                        CompletedAt = x.CompletedAt,
                        Visibility = achievement.Visibility,
                        IsRevealed = revealed,
                        SeasonCode = achievement.SeasonCode,
                        LifecycleStatus = SeasonalAchievementPolicy.LifecycleStatus(achievement, x, now),
                        RewardStatus = SeasonalAchievementPolicy.RewardStatus(achievement, x, now),
                        ProgressStatus = SeasonalAchievementPolicy.ProgressStatus(x, revealed),
                        PolicyVersion = SeasonalAchievementPolicy.Version,
                        RewardClaimUntilUtc = achievement.RewardClaimUntilUtc,
                        RetiredAtUtc = achievement.RetiredAtUtc
                    };
                }).ToList();
        }

        public async Task UpdateAchievementProgressAsync(
            int userId, ConditionType conditionType, int increment, CancellationToken ct = default)
        {
            if (increment <= 0)
                throw new ArgumentOutOfRangeException(nameof(increment), "Progress increment must be positive.");

            if (_uow.HasActiveTransaction)
            {
                await UpdateAchievementProgressCoreAsync(userId, conditionType, increment, ct);
                return;
            }

            await using var transaction = await _uow.BeginTransactionAsync(ct);
            try
            {
                await UpdateAchievementProgressCoreAsync(userId, conditionType, increment, ct);
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        }

        private async Task UpdateAchievementProgressCoreAsync(
            int userId, ConditionType conditionType, int increment, CancellationToken ct)
        {
            var achievements = await _uow.Achievement
                .GetAchievementsAsync(conditionType, 1, int.MaxValue, ct);
            achievements = achievements
                .Where(achievement => IsEffectiveAt(achievement, _timeProvider.UtcNow))
                .ToList();
            ValidateTierConfiguration(achievements);

            var states = new Dictionary<int, UserAchievement>();
            foreach (var achievement in achievements)
            {
                var state = await _uow.UserAchievement.GetUserAchievementAsync(userId, achievement.Id, ct);
                if (state is not null)
                    states[achievement.Id] = state;
            }

            var now = _timeProvider.UtcNow;
            foreach (var series in achievements.GroupBy(GetSeriesKey))
            {
                var seriesStates = series
                    .Where(a => states.ContainsKey(a.Id))
                    .Select(a => states[a.Id])
                    .ToList();
                if (seriesStates.Count == 0)
                    continue;
                if (seriesStates.Count != series.Count())
                    throw new InvalidOperationException(
                        $"Achievement series '{series.Key}' is missing one or more user tier states.");

                var currentProgress = seriesStates.Max(x => x.ProgressValue);
                var newProgress = (int)Math.Min(int.MaxValue, (long)currentProgress + increment);

                foreach (var achievement in series.OrderBy(a => a.TierOrder).ThenBy(a => a.ConditionValue))
                {
                    if (!states.TryGetValue(achievement.Id, out var state))
                        continue;
                    if (!state.IsCompleted)
                        state.ProgressValue = Math.Min(newProgress, achievement.ConditionValue);

                    UnlockOnceWhenEligible(state, achievement, now);
                    await _uow.UserAchievement.UpdateUserAchievementAsync(state, ct);
                }
            }

            await _uow.SaveChangesAsync(ct);
        }

        public async Task CheckAndUnlockAchievementsAsync(int userId, CancellationToken ct = default)
        {
            await using var transaction = await _uow.BeginTransactionAsync(ct);
            try
            {
                var states = await _uow.UserAchievement.GetUserAchievementByUserAsync(userId, ct);
                ValidateTierConfiguration(states.Select(x => x.Achievement!).ToList());
                var now = _timeProvider.UtcNow;

                foreach (var state in states
                    .OrderBy(x => x.Achievement!.TierGroupCode)
                    .ThenBy(x => x.Achievement!.TierOrder)
                    .ThenBy(x => x.AchievementId))
                {
                    UnlockOnceWhenEligible(state, state.Achievement!, now);
                    await _uow.UserAchievement.UpdateUserAchievementAsync(state, ct);
                }

                await _uow.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        }

        public async Task ClaimAchievementRewardAsync(int userId, int achievementId, CancellationToken ct = default)
        {
            var state = await _uow.UserAchievement.GetUserAchievementAsync(userId, achievementId, ct);
            if (state is null)
                throw new NotFoundException(nameof(UserAchievement), achievementId);
            if (!state.IsCompleted)
                throw new InvalidOperationException("Achievement not completed.");
            if (state.IsClaimed)
                throw new InvalidOperationException("Reward already claimed.");
            if (!string.IsNullOrWhiteSpace(state.Achievement!.RewardPackageCode))
                throw new InvalidOperationException("Reward fulfillment is pending through the M06 reward ledger.");

            var rewardItemId = state.Achievement.RewardItemId;
            if (rewardItemId.HasValue)
                await _inventoryService.AddItemToUserAsync(userId, rewardItemId.Value, 1, ct);

            state.IsClaimed = true;
            state.ClaimedAt = _timeProvider.UtcNow;
            await _uow.UserAchievement.UpdateUserAchievementAsync(state, ct);
            await _uow.SaveChangesAsync(ct);
        }

        private static string GetSeriesKey(Achievement achievement) =>
            achievement.TierGroupCode is null
                ? $"LEGACY:{achievement.Id}"
                : $"GROUP:{achievement.TierGroupCode.Trim().ToUpperInvariant()}";

        private static bool IsEffectiveAt(Achievement achievement, DateTime now) =>
            (achievement.RetiredAtUtc is null || achievement.RetiredAtUtc > now) &&
            (achievement.EffectiveFromUtc is null ||
             (achievement.EffectiveFromUtc <= now &&
              (achievement.EffectiveUntilUtc is null || achievement.EffectiveUntilUtc > now)));

        private static void ValidateTierConfiguration(IReadOnlyCollection<Achievement> achievements)
        {
            foreach (var achievement in achievements)
            {
                if (achievement.TierOrder < 1)
                    throw new InvalidOperationException("Achievement tier order must be at least 1.");
                if (achievement.TierGroupCode is not null && string.IsNullOrWhiteSpace(achievement.TierGroupCode))
                    throw new InvalidOperationException("Achievement tier group code cannot be blank.");
                if (achievement.TierGroupCode is null && achievement.TierOrder != 1)
                    throw new InvalidOperationException("A multi-tier achievement must have a tier group code.");
            }

            foreach (var group in achievements
                .Where(a => a.TierGroupCode is not null)
                .GroupBy(a => a.TierGroupCode!.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                var ordered = group.OrderBy(a => a.TierOrder).ToList();
                for (var index = 0; index < ordered.Count; index++)
                {
                    if (ordered[index].TierOrder != index + 1)
                        throw new InvalidOperationException($"Achievement tier group '{group.Key}' must be contiguous from tier 1.");
                    if (index > 0 && ordered[index].ConditionValue <= ordered[index - 1].ConditionValue)
                        throw new InvalidOperationException($"Achievement tier group '{group.Key}' thresholds must strictly increase.");
                }
            }
        }

        private static void UnlockOnceWhenEligible(UserAchievement state, Achievement achievement, DateTime now)
        {
            // Legacy completed rows are intentionally left for M07-T028 retrospective processing;
            // this path must not fabricate historical evidence.
            if (state.IsCompleted || state.ProgressValue < achievement.ConditionValue)
                return;
            if (!IsEffectiveAt(achievement, now))
                return;

            state.IsCompleted = true;
            state.CompletedAt = now;

            state.UnlockRecords.Add(new AchievementUnlockRecord
            {
                UserAchievementId = state.Id,
                UserId = state.UserId,
                AchievementId = state.AchievementId,
                ProgressValueAtUnlock = Math.Max(state.ProgressValue, achievement.ConditionValue),
                UnlockedAtUtc = state.CompletedAt ?? now,
                PolicyVersion = UnlockPolicyVersion
            });
        }
    }
}
