// ── Types for Real-time Arena Battle ──────────────────────────────────────────

export interface PetStateDto {
    slotIndex: number;
    displayName: string;
    imageUrl?: string;
    maxHp: number;
    currentHp: number;
    isFainted: boolean;
    petType: string;
    secondaryPetType?: string;
}

export interface OpponentInfoDto {
    name: string;
    avatarUrl?: string;
    isBot: boolean;
}

export interface RoundQuestionDto {
    roundIndex: number;
    vocabularyId: number;
    word?: string;
    pronunciation?: string;
    questionPrompt?: string;      // FillInBlank sentence with ___
    questionType: 'MultipleChoice' | 'FillInBlank';
    options?: string[];            // null for FillInBlank
    timeLimitMs: number;           // 10000
}

export interface BattleStartedDto {
    battleSessionId: number;
    totalRounds: number;
    p1Pets: PetStateDto[];
    p2Pets: PetStateDto[];
    firstQuestion: RoundQuestionDto;
    opponent: OpponentInfoDto;
    rulesetVersion: string;
    rulesetDigest: string;
    questionSetContractVersion: string;
    questionSetContentVersion: string;
    questionGradingPolicyVersion: string;
    challengerFormationDigest: string;
    opponentFormationDigest?: string;
    formationPolicyVersion: string;
    isP1: boolean;  // true = client này là Challenger (P1 trong DB)
}

export interface RoundResultDto {
    roundIndex: number;
    vocabularyId: number;
    correctAnswer: string;
    p1Score: number;
    p2Score: number;
    p1Correct: boolean;
    p2Correct: boolean;
    p1AnswerMs: number;
    p2AnswerMs: number;
    p1Answer?: string;
    p2Answer?: string;
    p1ComboCount: number;
    p2ComboCount: number;
    p1Critical: boolean;
    p2Critical: boolean;
    p1SpeedMultiplier: number;
    p2SpeedMultiplier: number;
    combatRulesVersion: string;
    rulesetVersion: string;
    rulesetDigest: string;
    damageDealt: number;
    damagedPlayer: number;   // 1=P1 damaged, 2=P2 damaged, 0=draw
    typeMultiplier: number;
    typeEffectivenessText?: string;
    p1Pets: PetStateDto[];
    p2Pets: PetStateDto[];
    p1TotalScore: number;
    p2TotalScore: number;
}

export interface PvpEloResultDto {
    oldRating: number;
    newRating: number;
    ratingChange: number;
    oldTier: string;
    newTier: string;
}

export interface BattleEndedDto {
    battleSessionId: number;
    p1Won: boolean;
    isDraw: boolean;
    rulesetVersion: string;
    rulesetDigest: string;
    p1TotalScore: number;
    p2TotalScore: number;
    p1CorrectCount: number;
    p2CorrectCount: number;
    totalRounds: number;
    xpEarned: number;
    badgeEarned: boolean;
    badgeName?: string;
    badgeImageUrl?: string;
    retryOutcomeCode?: 'VICTORY' | 'DEFEAT' | 'ABANDONED' | 'EXPIRED' | 'SYSTEM_FAULT';
    retryAvailableAtUtc?: string;
    retryPolicyVersion?: string;
    isFirstClear: boolean;
    firstClearEventId?: string;
    firstClearedAtUtc?: string;
    highScore?: number;
    bestStarRating?: number;
    totalClearsCount?: number;
    firstClearRewardDisposition?: string;
    roomProgressPolicyVersion?: string;
    unlockedRooms: RoomUnlockSignalDto[];
    eloResult?: PvpEloResultDto;    // ELO của P1 (Challenger)
    p2EloResult?: PvpEloResultDto;  // ELO của P2 (Opponent)
}

export interface RoomUnlockSignalDto {
    roomId: number;
    eventId: string;
    unlockedAtUtc: string;
}

export interface MatchLifecycleDto {
    battleSessionId: number;
    lifecycleState: 'MATCH_INIT' | 'IN_PROGRESS' | 'PAUSED' | 'VICTORY' | 'DEFEAT' | 'DRAW' | 'ABANDONED' | 'EXPIRED';
    stateChangedAtUtc: string;
    expiresAtUtc: string;
}

export interface SubmitAnswerResultWrapper {
    roundResult?: RoundResultDto;
    nextQuestion?: RoundQuestionDto;
    battleEnded?: BattleEndedDto;
}
