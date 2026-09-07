using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Domain.Entities
{
    /// <summary>
    /// Theo dõi tiến trình của một User đối với một GymLeader cụ thể.
    /// Composite PK: (UserId, GymLeaderId)
    /// </summary>
    public class UserGymProgress
    {
        public int UserId { get; set; }
        public User? User { get; set; }

        public int GymLeaderId { get; set; }
        public GymLeader? GymLeader { get; set; }

        // Trạng thái: Locked → Unlocked → Defeated
        public GymStatus Status { get; set; } = GymStatus.Locked;

        // Số lần thử thách đấu tổng cộng (không giới hạn)
        public int TotalAttempts { get; set; } = 0;

        // Thời điểm thử gần nhất — dùng để tính cooldown
        public DateTime? LastAttemptAt { get; set; }

        // Khi nào đã chinh phục
        public DateTime? DefeatedAt { get; set; }

        // % đúng cao nhất đã đạt được (0–100)
        public int BestScore { get; private set; } = 0;
        public DateTime? FirstClearedAtUtc { get; private set; }
        public Guid? FirstClearEventId { get; private set; }
        public int BestStarRating { get; private set; }
        public int TotalClearsCount { get; private set; }
        public string? ClearPolicyVersion { get; private set; }
        public string? FirstClearRewardDisposition { get; private set; }
        public bool HasCleared => Status == GymStatus.Defeated || FirstClearedAtUtc.HasValue || DefeatedAt.HasValue;
        public DateTime? RetryAvailableAtUtc { get; private set; }
        public DateTime? LastBattleOutcomeAtUtc { get; private set; }
        public string? LastBattleOutcomeCode { get; private set; }
        public string? RetryPolicyVersion { get; private set; }

        // First transition to Unlocked is immutable evidence. Defeated keeps this origin.
        public Guid? UnlockEventId { get; private set; }
        public DateTime? UnlockedAtUtc { get; private set; }
        public string? UnlockTriggerSource { get; private set; }
        public string? UnlockCriteriaVersion { get; private set; }
        public string? UnlockEvidenceJson { get; private set; }

        public void RecordUnlock(
            Guid eventId,
            DateTime unlockedAtUtc,
            string triggerSource,
            string criteriaVersion,
            string evidenceJson)
        {
            if (Status != GymStatus.Locked || UnlockEventId.HasValue)
                throw new InvalidOperationException("Room unlock has already been recorded.");

            UnlockEventId = eventId;
            UnlockedAtUtc = unlockedAtUtc;
            UnlockTriggerSource = triggerSource;
            UnlockCriteriaVersion = criteriaVersion;
            UnlockEvidenceJson = evidenceJson;
            Status = GymStatus.Unlocked;
        }

        public void BackfillUnlockEvidence(
            Guid eventId,
            DateTime unlockedAtUtc,
            string triggerSource,
            string criteriaVersion,
            string evidenceJson)
        {
            if (Status == GymStatus.Locked || UnlockEventId.HasValue)
                throw new InvalidOperationException("Only legacy unlocked progress can be backfilled.");

            UnlockEventId = eventId;
            UnlockedAtUtc = unlockedAtUtc;
            UnlockTriggerSource = triggerSource;
            UnlockCriteriaVersion = criteriaVersion;
            UnlockEvidenceJson = evidenceJson;
        }

        public void RecordBattleOutcome(BattleRetryDecision decision)
        {
            ArgumentNullException.ThrowIfNull(decision);
            if (LastBattleOutcomeAtUtc.HasValue && decision.OccurredAtUtc < LastBattleOutcomeAtUtc.Value)
                throw new InvalidOperationException("A battle outcome cannot move retry state backwards in time.");

            LastAttemptAt = decision.OccurredAtUtc;
            LastBattleOutcomeAtUtc = decision.OccurredAtUtc;
            LastBattleOutcomeCode = decision.OutcomeCode;
            RetryAvailableAtUtc = decision.AvailableAtUtc;
            RetryPolicyVersion = decision.PolicyVersion;
        }

        public bool IsOnCooldown(DateTime nowUtc) =>
            RetryAvailableAtUtc.HasValue && nowUtc < RetryAvailableAtUtc.Value;

        public PveRoomVictoryRecord RecordVictory(
            PveRoomVictoryDecision decision,
            DateTime clearedAtUtc,
            Guid? firstClearEventId)
        {
            ArgumentNullException.ThrowIfNull(decision);
            clearedAtUtc = clearedAtUtc.Kind switch
            {
                DateTimeKind.Utc => clearedAtUtc,
                DateTimeKind.Local => clearedAtUtc.ToUniversalTime(),
                _ => DateTime.SpecifyKind(clearedAtUtc, DateTimeKind.Utc)
            };

            var alreadyCleared = HasCleared;
            if (!alreadyCleared && !firstClearEventId.HasValue)
                throw new ArgumentException("A first-clear event ID is required for a new clear.", nameof(firstClearEventId));
            if (alreadyCleared && firstClearEventId.HasValue)
                throw new InvalidOperationException("A first-clear event cannot be replaced or emitted twice.");

            var isFirstClear = !alreadyCleared;
            if (isFirstClear)
            {
                FirstClearedAtUtc = clearedAtUtc;
                DefeatedAt = clearedAtUtc;
                FirstClearEventId = firstClearEventId;
                FirstClearRewardDisposition = PveRoomProgressPolicy.RewardDispositionPending;
            }
            else if (!FirstClearedAtUtc.HasValue)
            {
                FirstClearedAtUtc = DefeatedAt;
                FirstClearRewardDisposition ??= PveRoomProgressPolicy.RewardDispositionLegacy;
            }

            Status = GymStatus.Defeated;
            TotalClearsCount++;
            var highScoreImproved = decision.ScorePercent > BestScore;
            if (highScoreImproved) BestScore = decision.ScorePercent;
            var bestStarImproved = decision.StarRating > BestStarRating;
            if (bestStarImproved) BestStarRating = decision.StarRating;
            ClearPolicyVersion = decision.PolicyVersion;

            return new(
                isFirstClear,
                highScoreImproved,
                bestStarImproved,
                FirstClearEventId,
                FirstClearedAtUtc,
                BestScore,
                BestStarRating,
                TotalClearsCount,
                FirstClearRewardDisposition ?? PveRoomProgressPolicy.RewardDispositionLegacy,
                ClearPolicyVersion);
        }
    }
}
