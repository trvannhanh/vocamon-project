namespace WordSoul.Application.Exceptions;

/// <summary>
/// Stable, machine-readable error codes exposed by the public API.
/// Clients should branch on these values instead of parsing error messages.
/// </summary>
public static class ErrorCodes
{
    public const string BadRequest = "BAD_REQUEST";
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string ResourceNotFound = "RESOURCE_NOT_FOUND";
    public const string Conflict = "CONFLICT";
    public const string AccessForbidden = "ACCESS_FORBIDDEN";
    public const string AuthenticationRequired = "AUTHENTICATION_REQUIRED";
    public const string ExternalServiceFailed = "EXTERNAL_SERVICE_FAILED";
    public const string AiPreviewBatchSizeExceeded = "BATCH_SIZE_EXCEEDED";
    public const string AiMonthlyBudgetExceeded = "AI_MONTHLY_BUDGET_EXCEEDED";
    public const string UserBudgetExceeded = "USER_BUDGET_EXCEEDED";
    public const string UserDailyQuotaExceeded = "USER_DAILY_QUOTA_EXCEEDED";
    public const string UserAiBlocked = "USER_AI_BLOCKED";
    public const string InvalidGameAction = "INVALID_GAME_ACTION";
    public const string MatchAlreadyFinalized = "MATCH_ALREADY_FINALIZED";
    public const string CombatRulesetUnavailable = "COMBAT_RULESET_UNAVAILABLE";
    public const string RoomLocked = "ROOM_LOCKED";
    public const string ActiveMatchExists = "ACTIVE_MATCH_EXISTS";
    public const string RoomCooldownActive = "ROOM_COOLDOWN_ACTIVE";
    public const string FormationSlotCountInvalid = "FORMATION_SLOT_COUNT_INVALID";
    public const string DuplicatePetInFormation = "DUPLICATE_PET_IN_FORMATION";
    public const string PetNotOwned = "PET_NOT_OWNED";
    public const string PetNotEligible = "PET_NOT_ELIGIBLE";
    public const string FormationSnapshotCorrupted = "SNAPSHOT_CORRUPTED";
    public const string BattleQuestionSetInvalid = "BATTLE_QUESTION_SET_INVALID";
    public const string RateLimitExceeded = "RATE_LIMIT_EXCEEDED";
    public const string VoiceConsentRequired = "VOICE_CONSENT_REQUIRED";
    public const string IdempotencyConflict = "IDEMPOTENCY_CONFLICT";
    public const string PronunciationUnavailable = "PRONUNCIATION_UNAVAILABLE";
    public const string PronunciationQuotaExceeded = "PRONUNCIATION_QUOTA_EXCEEDED";
    public const string PronunciationWordNotEligible = "PRONUNCIATION_WORD_NOT_ELIGIBLE";
    public const string PronunciationAccentVariantNotAvailable = "PRONUNCIATION_ACCENT_VARIANT_NOT_AVAILABLE";
    public const string PetCatalogConflict = "PET_CATALOG_CONFLICT";
    public const string PetImageInvalid = "PET_IMAGE_INVALID";
    public const string PetImageRightsRequired = "PET_IMAGE_RIGHTS_REQUIRED";
    public const string PetImageUploadFailed = "PET_IMAGE_UPLOAD_FAILED";
    public const string PetRewardConfigurationInvalid = "PET_REWARD_CONFIG_INVALID";
    public const string PetAcquisitionIdempotencyConflict = "PET_ACQUISITION_IDEMPOTENCY_CONFLICT";
    public const string PetExperienceIdempotencyConflict = "PET_EXPERIENCE_IDEMPOTENCY_CONFLICT";
    public const string PetEvolutionIdempotencyConflict = "PET_EVOLUTION_IDEMPOTENCY_CONFLICT";
    public const string PetEvolutionNotEligible = "PET_EVOLUTION_NOT_ELIGIBLE";
    public const string PetActiveSelectionIdempotencyConflict = "PET_ACTIVE_SELECTION_IDEMPOTENCY_CONFLICT";
    public const string PetActiveSelectionStateInvalid = "PET_ACTIVE_SELECTION_STATE_INVALID";
    public const string PetCollectionRevisionConflict = "PET_COLLECTION_REVISION_CONFLICT";
    public const string PetCollectionOrderInvalid = "PET_COLLECTION_ORDER_INVALID";
    public const string PetEffectCatalogInvalid = "PET_EFFECT_CATALOG_INVALID";
    public const string PetEffectCompositionInvalid = "PET_EFFECT_COMPOSITION_INVALID";
    public const string PetEffectReleaseInvalid = "PET_EFFECT_RELEASE_INVALID";
    public const string PetEffectPolicyUnavailable = "PET_EFFECT_POLICY_UNAVAILABLE";
}
