using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Domain.Entities
{
    /// <summary>
    /// Đại diện cho một phiên battle (PvE Gym hoặc PvP tương lai).
    /// Thiết kế 1v1: ChallengerUser vs OpponentUser (null = bot/Gym).
    /// </summary>
    public class BattleSession
    {
        public int Id { get; set; }

        // ── Người thách đấu ──────────────────────────────
        public int ChallengerUserId { get; set; }
        public User? ChallengerUser { get; set; }

        // ── Đối thủ (null = Gym PvE bot) ─────────────────
        public int? OpponentUserId { get; set; }
        public User? OpponentUser { get; set; }

        // ── Gym liên quan (null nếu PvP thuần) ───────────
        public int? GymLeaderId { get; set; }
        public GymLeader? GymLeader { get; set; }

        // ── Loại + Trạng thái ────────────────────────────
        public BattleType Type { get; set; } = BattleType.GymBattle;
        public BattleStatus Status { get; private set; } = BattleStatus.MatchInit;

        // ── Timeline ─────────────────────────────────────
        public DateTime StartedAt { get; set; } = DateTime.UtcNow;
        public DateTime StateChangedAtUtc { get; private set; } = DateTime.UtcNow;
        public DateTime ExpiresAtUtc { get; private set; } = DateTime.UtcNow.Add(MatchLifecycleStateMachine.MatchTimeToLive);
        public DateTime? CompletedAt { get; set; }
        public string? RetryOutcomeCode { get; private set; }
        public DateTime? RetryAvailableAtUtc { get; private set; }
        public string? RetryPolicyVersion { get; private set; }
        public bool StaminaRefundRequired { get; private set; }
        public string? ResourceDisposition { get; private set; }

        // ── Immutable combat ruleset snapshot ─────────────────────────────
        public string RulesetVersion { get; private set; } = string.Empty;
        public string RulesetSnapshotJson { get; private set; } = string.Empty;
        public string RulesetDigest { get; private set; } = string.Empty;

        // Contract metadata supplied by M02/M03 before the match becomes active.
        public string QuestionSetContractVersion { get; private set; } = string.Empty;
        public string QuestionSetContentVersion { get; private set; } = string.Empty;
        public string QuestionGradingPolicyVersion { get; private set; } = string.Empty;

        // ── Kết quả ──────────────────────────────────────
        public int TotalQuestions { get; set; }
        public int CurrentRound { get; set; } = 0;          // Round hiện tại (0-based)
        public int ChallengerCorrect { get; set; } = 0;
        public int OpponentCorrect { get; set; } = 0;
        public int ChallengerTotalScore { get; set; } = 0;  // Tổng điểm real-time
        public int OpponentTotalScore { get; set; } = 0;
        public bool? ChallengerWon { get; set; }            // null = chưa xong / hòa

        // ── Real-time Pet selection (JSON) ────────────────────
        public string? ChallengerPetIds { get; set; }       // e.g. "[5,12,7]"  UserOwnedPet IDs
        public string? OpponentPetIds { get; set; }         // Bot: GymLeaderPet IDs
        public string? ChallengerFormationDigest { get; set; }
        public string? OpponentFormationDigest { get; set; }
        public string? FormationPolicyVersion { get; set; }

        // Immutable, complete two-side formation captured at the IN_PROGRESS boundary.
        public string FormationSnapshotVersion { get; private set; } = string.Empty;
        public string FormationSnapshotJson { get; private set; } = string.Empty;
        public string FormationSnapshotDigest { get; private set; } = string.Empty;
        public DateTime FormationSnapshottedAtUtc { get; private set; }

        // ── PvP-specific ──────────────────────────────────────
        /// <summary>6-char alphanumeric room code (PvP only).</summary>
        [System.ComponentModel.DataAnnotations.MaxLength(10)]
        public string? RoomCode { get; set; }

        /// <summary>true khi P1/P2 đã vào BattleHub và sẵn sàng.</summary>
        public bool P1Ready { get; set; } = false;
        public bool P2Ready { get; set; } = false;

        /// <summary>SignalR ConnectionId để xử lý disconnect.</summary>
        [System.ComponentModel.DataAnnotations.MaxLength(200)]
        public string? P1ConnectionId { get; set; }
        [System.ComponentModel.DataAnnotations.MaxLength(200)]
        public string? P2ConnectionId { get; set; }

        public List<BattleRound> Rounds { get; set; } = [];
        public List<BattlePetState> PetStates { get; set; } = [];

        // ── Computed helpers ─────────────────────────────
        public int ChallengerScorePercent
            => TotalQuestions == 0 ? 0 : (int)Math.Round((double)ChallengerCorrect / TotalQuestions * 100);

        public void InitializeLifecycle(DateTime startedAtUtc, BattleStatus initialState)
        {
            if (initialState is not (BattleStatus.MatchInit or BattleStatus.InProgress))
                throw new ArgumentOutOfRangeException(nameof(initialState), initialState, "A match must start in MATCH_INIT or IN_PROGRESS.");

            StartedAt = AsUtc(startedAtUtc);
            StateChangedAtUtc = StartedAt;
            ExpiresAtUtc = MatchLifecycleStateMachine.GetMatchExpiry(StartedAt);
            Status = initialState;
            CompletedAt = null;
        }

        public void PinRuleset(CombatRulesetSnapshot snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            if (!string.IsNullOrEmpty(RulesetSnapshotJson))
                throw new InvalidOperationException("A battle ruleset snapshot is immutable once pinned.");

            var snapshotJson = snapshot.ToCanonicalJson();
            RulesetVersion = snapshot.Version;
            RulesetSnapshotJson = snapshotJson;
            RulesetDigest = CombatRulesetSnapshot.ComputeDigest(snapshotJson);
        }

        public CombatRulesetSnapshot ReadVerifiedRuleset()
        {
            if (string.IsNullOrWhiteSpace(RulesetSnapshotJson)
                || string.IsNullOrWhiteSpace(RulesetVersion)
                || string.IsNullOrWhiteSpace(RulesetDigest))
            {
                throw new InvalidOperationException("The battle does not have a ruleset snapshot.");
            }

            var actualDigest = CombatRulesetSnapshot.ComputeDigest(RulesetSnapshotJson);
            if (!CryptographicEquals(RulesetDigest, actualDigest))
                throw new InvalidOperationException("The battle ruleset snapshot failed digest verification.");

            var snapshot = CombatRulesetSnapshot.FromJson(RulesetSnapshotJson);
            if (!string.Equals(snapshot.Version, RulesetVersion, StringComparison.Ordinal))
                throw new InvalidOperationException("The battle ruleset version does not match its snapshot.");
            return snapshot;
        }

        public void PinQuestionSetContract(
            string contractVersion,
            string contentVersion,
            string gradingPolicyVersion)
        {
            if (!string.IsNullOrWhiteSpace(QuestionSetContractVersion))
                throw new InvalidOperationException("A battle question-set contract is immutable once pinned.");
            if (string.IsNullOrWhiteSpace(contractVersion) || string.IsNullOrWhiteSpace(contentVersion) ||
                string.IsNullOrWhiteSpace(gradingPolicyVersion))
                throw new ArgumentException("Question-set contract metadata is required.");

            QuestionSetContractVersion = contractVersion;
            QuestionSetContentVersion = contentVersion;
            QuestionGradingPolicyVersion = gradingPolicyVersion;
        }

        public void PinFormationSnapshot(BattleFormationSnapshot snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            if (!string.IsNullOrEmpty(FormationSnapshotJson))
                throw new InvalidOperationException("A battle formation snapshot is immutable once pinned.");

            var snapshotJson = snapshot.ToCanonicalJson();
            FormationSnapshotVersion = snapshot.SnapshotVersion;
            FormationSnapshotJson = snapshotJson;
            FormationSnapshotDigest = BattleFormationSnapshot.ComputeDigest(snapshotJson);
            FormationSnapshottedAtUtc = snapshot.CapturedAtUtc;
        }

        public BattleFormationSnapshot ReadVerifiedFormationSnapshot()
        {
            if (string.IsNullOrWhiteSpace(FormationSnapshotJson) ||
                string.IsNullOrWhiteSpace(FormationSnapshotVersion) ||
                string.IsNullOrWhiteSpace(FormationSnapshotDigest))
                throw new InvalidOperationException("The battle does not have a complete formation snapshot.");

            var actualDigest = BattleFormationSnapshot.ComputeDigest(FormationSnapshotJson);
            if (!CryptographicEquals(FormationSnapshotDigest, actualDigest))
                throw new InvalidOperationException("The battle formation snapshot failed digest verification.");

            var snapshot = BattleFormationSnapshot.FromJson(FormationSnapshotJson);
            if (!string.Equals(snapshot.SnapshotVersion, FormationSnapshotVersion, StringComparison.Ordinal) ||
                snapshot.CapturedAtUtc != FormationSnapshottedAtUtc)
                throw new InvalidOperationException("The battle formation snapshot metadata is inconsistent.");
            return snapshot;
        }

        public void TransitionTo(BattleStatus nextState, DateTime occurredAtUtc)
        {
            var previousStatus = Status;
            Status = MatchLifecycleStateMachine.Transition(Status, nextState);
            StateChangedAtUtc = AsUtc(occurredAtUtc);
            if (MatchLifecycleStateMachine.IsTerminal(Status))
            {
                CompletedAt = StateChangedAtUtc;
                if (previousStatus == BattleStatus.MatchInit)
                {
                    if (string.IsNullOrEmpty(FormationSnapshotVersion))
                    {
                        FormationSnapshotVersion = "UNINITIALIZED";
                        FormationSnapshotDigest = new string('0', 64);
                        FormationSnapshotJson = "{}";
                        FormationSnapshottedAtUtc = StateChangedAtUtc;
                    }
                    if (string.IsNullOrEmpty(QuestionSetContractVersion))
                    {
                        QuestionSetContractVersion = "UNINITIALIZED";
                        QuestionSetContentVersion = new string('0', 64);
                        QuestionGradingPolicyVersion = "UNINITIALIZED";
                    }
                }
            }
        }

        public bool ExpireIfDue(DateTime nowUtc)
        {
            if (!MatchLifecycleStateMachine.IsExpired(Type, Status, ExpiresAtUtc, StateChangedAtUtc, nowUtc))
                return false;

            TransitionTo(BattleStatus.Expired, nowUtc);
            RecordRetryOutcome(BattleRetryOutcomes.Expired, nowUtc);
            return true;
        }

        public BattleRetryDecision RecordRetryOutcome(string outcomeCode, DateTime occurredAtUtc)
        {
            if (!MatchLifecycleStateMachine.IsTerminal(Status))
                throw new InvalidOperationException("Retry outcome can only be recorded for a terminal match.");
            if (RetryOutcomeCode is not null)
                throw new InvalidOperationException("Retry outcome has already been recorded.");

            var decision = BattleRetryPolicy.Decide(outcomeCode, occurredAtUtc);
            RetryOutcomeCode = decision.OutcomeCode;
            RetryAvailableAtUtc = decision.AvailableAtUtc;
            RetryPolicyVersion = decision.PolicyVersion;
            StaminaRefundRequired = decision.RequiresStaminaRefund;
            ResourceDisposition = decision.ResourceDisposition;
            return decision;
        }

        public BattleRetryDecision CancelForSystemFault(DateTime occurredAtUtc)
        {
            TransitionTo(BattleStatus.Expired, occurredAtUtc);
            return RecordRetryOutcome(BattleRetryOutcomes.SystemFault, occurredAtUtc);
        }

        private static DateTime AsUtc(DateTime value) => value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        private static bool CryptographicEquals(string expected, string actual)
        {
            if (expected.Length != actual.Length) return false;
            return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.ASCII.GetBytes(expected),
                System.Text.Encoding.ASCII.GetBytes(actual));
        }
    }
}
