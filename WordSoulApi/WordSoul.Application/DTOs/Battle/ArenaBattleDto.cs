namespace WordSoul.Application.DTOs.Battle
{
    // ── Inbound (từ client → hub) ─────────────────────────────────────────────

    public class StartArenaBattleRequestDto
    {
        public int GymLeaderId { get; set; }
        /// <summary>Exactly 3 catalog Pet IDs ordered as MAIN, SUPPORT 1, SUPPORT 2.</summary>
        public List<int> SelectedPetIds { get; set; } = [];
    }

    public class SubmitRoundAnswerDto
    {
        public int BattleSessionId { get; set; }
        public int RoundIndex { get; set; }
        public int VocabularyId { get; set; }
        public string Answer { get; set; } = "";
        public int ElapsedMs { get; set; }
    }

    public sealed class MatchLifecycleDto
    {
        public int BattleSessionId { get; set; }
        public string LifecycleState { get; set; } = "";
        public DateTime StateChangedAtUtc { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
    }

    // ── Outbound (server → client broadcast) ─────────────────────────────────

    public class BattleStartedDto
    {
        public int BattleSessionId { get; set; }
        public int TotalRounds { get; set; }
        public List<PetStateDto> P1Pets { get; set; } = [];  // người chơi
        public List<PetStateDto> P2Pets { get; set; } = [];  // bot/opponent
        public RoundQuestionDto FirstQuestion { get; set; } = null!;
        public OpponentInfoDto Opponent { get; set; } = null!;
        public string RulesetVersion { get; set; } = "";
        public string RulesetDigest { get; set; } = "";
        public string QuestionSetContractVersion { get; set; } = "";
        public string QuestionSetContentVersion { get; set; } = "";
        public string QuestionGradingPolicyVersion { get; set; } = "";
        public string ChallengerFormationDigest { get; set; } = "";
        public string? OpponentFormationDigest { get; set; }
        public string FormationPolicyVersion { get; set; } = "";
        /// <summary>
        /// true = client này là P1 (Challenger). false = client này là P2 (Opponent).
        /// Dùng để frontend biết cách swap P1/P2 data khi hiển thị.
        /// </summary>
        public bool IsP1 { get; set; } = false;

        // ── Internal Hub routing (không serialize ra client) ───────────────
        /// <summary>ConnectionId của P1 (Challenger). Dùng khi P2 là người trigger.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string? P1ConnectionId { get; set; }
        /// <summary>ConnectionId của P2 (Opponent). Dùng khi P1 là người trigger.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string? P2ConnectionId { get; set; }
        /// <summary>
        /// true = người trigger là Challenger (P1 gọi PlayerReadyPvP sau).
        /// Hub dùng để biết gửi BattleStarted cho P2 (ngược lại với P1 trigger).
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool CallerIsChallenger { get; set; } = false;
    }

    public class OpponentInfoDto
    {
        public string Name { get; set; } = "";
        public string? AvatarUrl { get; set; }
        public bool IsBot { get; set; } = true;
    }

    public class PetStateDto
    {
        public int SlotIndex { get; set; }
        public int? PetIdSnapshot { get; set; }
        public int? LevelSnapshot { get; set; }
        public string? RaritySnapshot { get; set; }
        public string? SnapshotPolicyVersion { get; set; }
        public string? PetEffectPolicyVersion { get; set; }
        public string? PetEffectCompositionVersion { get; set; }
        public string? PetEffectBoundaryPolicyVersion { get; set; }
        public bool PetEffectsEmergencyDisabled { get; set; }
        public IReadOnlyList<BattlePetEffectDto> CombatEffects { get; set; } = [];
        public BattleEffectBalanceDto EffectBalance { get; set; } = new();
        public DateTime? SnapshottedAtUtc { get; set; }
        public string DisplayName { get; set; } = "";
        public string? ImageUrl { get; set; }
        public int? ImageAssetVersionSnapshot { get; set; }
        public string PetType { get; set; } = "Normal";
        public string? SecondaryPetType { get; set; }
        public int MaxHp { get; set; } = 100;
        public int CurrentHp { get; set; } = 100;
        public bool IsFainted { get; set; }
    }

    public class RoundQuestionDto
    {
        public int RoundIndex { get; set; }
        public int VocabularyId { get; set; }
        public string? Word { get; set; }
        public string? Pronunciation { get; set; }
        public string? QuestionPrompt { get; set; }     // FillInBlank sentence hoặc null
        public string QuestionType { get; set; } = "";  // "MultipleChoice" | "FillInBlank"
        public List<string>? Options { get; set; }       // null nếu FillInBlank
        public int TimeLimitMs { get; set; } = 10000;   // 10 giây
    }

    public class RoundResultDto
    {
        public int RoundIndex { get; set; }
        public int VocabularyId { get; set; }
        public string CorrectAnswer { get; set; } = "";

        // Kết quả 2 bên
        public int P1Score { get; set; }
        public int P2Score { get; set; }
        public bool P1Correct { get; set; }
        public bool P2Correct { get; set; }
        public int P1AnswerMs { get; set; }
        public int P2AnswerMs { get; set; }
        public string? P1Answer { get; set; }
        public string? P2Answer { get; set; }

        // Damage
        public int DamageDealt { get; set; }
        public int DamagedPlayer { get; set; }  // 1=P1 bị, 2=P2 bị, 0=hòa
        public double TypeMultiplier { get; set; } = 1.0;
        public string? TypeEffectivenessText { get; set; }
        public int P1ComboCount { get; set; }
        public int P2ComboCount { get; set; }
        public bool P1Critical { get; set; }
        public bool P2Critical { get; set; }
        public double P1SpeedMultiplier { get; set; } = 1.0;
        public double P2SpeedMultiplier { get; set; } = 1.0;
        public string CombatRulesVersion { get; set; } = "";
        public string RulesetVersion { get; set; } = "";
        public string RulesetDigest { get; set; } = "";

        // Trạng thái mới
        public List<PetStateDto> P1Pets { get; set; } = [];
        public List<PetStateDto> P2Pets { get; set; } = [];
        public int P1TotalScore { get; set; }
        public int P2TotalScore { get; set; }
    }

    public class BattleEndedDto
    {
        public int BattleSessionId { get; set; }
        public bool P1Won { get; set; }
        public bool IsDraw { get; set; }
        public string RulesetVersion { get; set; } = "";
        public string RulesetDigest { get; set; } = "";
        public int P1TotalScore { get; set; }
        public int P2TotalScore { get; set; }
        public int P1CorrectCount { get; set; }
        public int P2CorrectCount { get; set; }
        public int TotalRounds { get; set; }
        public int XpEarned { get; set; }
        public bool BadgeEarned { get; set; }
        public string? BadgeName { get; set; }
        public string? BadgeImageUrl { get; set; }
        /// <summary>Only populated for PvE results; PvP has no room retry policy.</summary>
        public string? RetryOutcomeCode { get; set; }
        public DateTime? RetryAvailableAtUtc { get; set; }
        public string? RetryPolicyVersion { get; set; }
        public bool IsFirstClear { get; set; }
        public Guid? FirstClearEventId { get; set; }
        public DateTime? FirstClearedAtUtc { get; set; }
        public int? HighScore { get; set; }
        public int? BestStarRating { get; set; }
        public int? TotalClearsCount { get; set; }
        public string? FirstClearRewardDisposition { get; set; }
        public string? RoomProgressPolicyVersion { get; set; }
        public List<RoomUnlockSignalDto> UnlockedRooms { get; set; } = [];
        /// <summary>ELO của P1 (Challenger). Chỉ có giá trị khi trận đấu là PvP.</summary>
        public PvpEloResultDto? EloResult { get; set; }
        /// <summary>ELO của P2 (Opponent). Chỉ có giá trị khi trận đấu là PvP.</summary>
        public PvpEloResultDto? P2EloResult { get; set; }
    }

    public sealed class RoomUnlockSignalDto
    {
        public int RoomId { get; set; }
        public Guid EventId { get; set; }
        public DateTime UnlockedAtUtc { get; set; }
    }

    // ── Wrapper returned by SubmitAnswerAsync ─────────────────────────────────
    public class SubmitAnswerResultWrapper
    {
        public RoundResultDto? RoundResult { get; set; }
        public RoundQuestionDto? NextQuestion { get; set; }
        public BattleEndedDto? BattleEnded { get; set; }
    }
}
