using WordSoul.Application.Exceptions;

namespace WordSoul.Api.Errors;

/// <summary>
/// Single source of truth for the public HTTP representation of WordSoul errors.
/// </summary>
public static class ApiErrorCatalog
{
    private const string ProblemTypeBaseUri = "https://wordsoul.app/errors";

    public static readonly ApiErrorDescriptor BadRequest = new(
        StatusCodes.Status400BadRequest,
        ErrorCodes.BadRequest,
        $"{ProblemTypeBaseUri}/bad-request",
        "Bad Request",
        "The request could not be processed.");

    public static readonly ApiErrorDescriptor AuthenticationRequired = new(
        StatusCodes.Status401Unauthorized,
        ErrorCodes.AuthenticationRequired,
        $"{ProblemTypeBaseUri}/unauthorized",
        "Unauthorized",
        "Authentication is required to access this resource.");

    public static readonly ApiErrorDescriptor AccessForbidden = new(
        StatusCodes.Status403Forbidden,
        ErrorCodes.AccessForbidden,
        $"{ProblemTypeBaseUri}/forbidden",
        "Forbidden",
        "You do not have permission to access this resource.");

    public static readonly ApiErrorDescriptor ResourceNotFound = new(
        StatusCodes.Status404NotFound,
        ErrorCodes.ResourceNotFound,
        $"{ProblemTypeBaseUri}/not-found",
        "Resource Not Found",
        "The requested resource was not found.");

    public static readonly ApiErrorDescriptor MethodNotAllowed = new(
        StatusCodes.Status405MethodNotAllowed,
        ApiErrorCodes.MethodNotAllowed,
        $"{ProblemTypeBaseUri}/method-not-allowed",
        "Method Not Allowed",
        "The HTTP method is not supported for this resource.");

    public static readonly ApiErrorDescriptor Conflict = new(
        StatusCodes.Status409Conflict,
        ErrorCodes.Conflict,
        $"{ProblemTypeBaseUri}/conflict",
        "Conflict",
        "The request conflicts with the current resource state.");

    public static readonly ApiErrorDescriptor MatchAlreadyFinalized = new(
        StatusCodes.Status409Conflict,
        ErrorCodes.MatchAlreadyFinalized,
        $"{ProblemTypeBaseUri}/match-already-finalized",
        "Match Already Finalized",
        "The match is already in a terminal lifecycle state.");

    public static readonly ApiErrorDescriptor UnsupportedMediaType = new(
        StatusCodes.Status415UnsupportedMediaType,
        ApiErrorCodes.UnsupportedMediaType,
        $"{ProblemTypeBaseUri}/unsupported-media-type",
        "Unsupported Media Type",
        "The request content type is not supported.");

    public static readonly ApiErrorDescriptor ValidationFailed = new(
        StatusCodes.Status422UnprocessableEntity,
        ErrorCodes.ValidationFailed,
        $"{ProblemTypeBaseUri}/validation",
        "Validation Failed",
        "One or more validation errors occurred.");

    public static readonly ApiErrorDescriptor RateLimitExceeded = new(
        StatusCodes.Status429TooManyRequests,
        ErrorCodes.RateLimitExceeded,
        $"{ProblemTypeBaseUri}/rate-limit",
        "Too Many Requests",
        "You have exceeded the request limit. Please try again later.");

    public static readonly ApiErrorDescriptor ExternalServiceFailed = new(
        StatusCodes.Status502BadGateway,
        ErrorCodes.ExternalServiceFailed,
        $"{ProblemTypeBaseUri}/external-service",
        "External Service Error",
        "An external service could not complete the request.");

    public static readonly ApiErrorDescriptor AiPreviewBatchSizeExceeded = new(
        StatusCodes.Status400BadRequest,
        ErrorCodes.AiPreviewBatchSizeExceeded,
        $"{ProblemTypeBaseUri}/ai-preview-batch-size-exceeded",
        "AI Preview Batch Size Exceeded",
        "The AI preview request contains too many words.");

    public static readonly ApiErrorDescriptor AiMonthlyBudgetExceeded = new(
        StatusCodes.Status429TooManyRequests,
        ErrorCodes.AiMonthlyBudgetExceeded,
        $"{ProblemTypeBaseUri}/ai-monthly-budget-exceeded",
        "AI Monthly Budget Exceeded",
        "AI generation is paused until the next monthly budget period.");

    public static readonly ApiErrorDescriptor UserBudgetExceeded = new(
        StatusCodes.Status429TooManyRequests,
        ErrorCodes.UserBudgetExceeded,
        $"{ProblemTypeBaseUri}/user-budget-exceeded",
        "User Monthly Budget Exceeded",
        "Your monthly AI and speech budget limit has been reached.");

    public static readonly ApiErrorDescriptor UserDailyQuotaExceeded = new(
        StatusCodes.Status429TooManyRequests,
        ErrorCodes.UserDailyQuotaExceeded,
        $"{ProblemTypeBaseUri}/user-daily-quota-exceeded",
        "User Daily Quota Exceeded",
        "Your daily usage quota for this feature has been reached.");

    public static readonly ApiErrorDescriptor UserAiBlocked = new(
        StatusCodes.Status403Forbidden,
        ErrorCodes.UserAiBlocked,
        $"{ProblemTypeBaseUri}/user-ai-blocked",
        "AI Access Restricted",
        "AI and speech features are temporarily restricted for this account.");

    public static readonly ApiErrorDescriptor InvalidGameAction = new(
        StatusCodes.Status400BadRequest,
        ErrorCodes.InvalidGameAction,
        $"{ProblemTypeBaseUri}/game-logic",
        "Invalid Game Action",
        "The requested game action is not valid.");

    public static readonly ApiErrorDescriptor VoiceConsentRequired = new(
        StatusCodes.Status403Forbidden, ErrorCodes.VoiceConsentRequired,
        $"{ProblemTypeBaseUri}/voice-consent-required", "Voice Consent Required",
        "Active voice consent is required.");
    public static readonly ApiErrorDescriptor IdempotencyConflict = new(
        StatusCodes.Status409Conflict, ErrorCodes.IdempotencyConflict,
        $"{ProblemTypeBaseUri}/idempotency-conflict", "Idempotency Conflict",
        "The idempotency key was reused with different input.");
    public static readonly ApiErrorDescriptor PronunciationUnavailable = new(
        StatusCodes.Status503ServiceUnavailable, ErrorCodes.PronunciationUnavailable,
        $"{ProblemTypeBaseUri}/pronunciation-unavailable", "Pronunciation Unavailable",
        "Pronunciation assessment is temporarily unavailable.");
    public static readonly ApiErrorDescriptor PronunciationQuotaExceeded = new(
        StatusCodes.Status429TooManyRequests, ErrorCodes.PronunciationQuotaExceeded,
        $"{ProblemTypeBaseUri}/pronunciation-quota-exceeded", "Pronunciation Quota Reached",
        "The daily pronunciation assessment quota has been reached.");
    public static readonly ApiErrorDescriptor PronunciationWordNotEligible = new(
        StatusCodes.Status422UnprocessableEntity, ErrorCodes.PronunciationWordNotEligible,
        $"{ProblemTypeBaseUri}/pronunciation-word-not-eligible", "Pronunciation Word Not Eligible",
        "The vocabulary does not meet the pronunciation practice criteria.");
    public static readonly ApiErrorDescriptor PronunciationAccentVariantNotAvailable = new(
        StatusCodes.Status422UnprocessableEntity, ErrorCodes.PronunciationAccentVariantNotAvailable,
        $"{ProblemTypeBaseUri}/pronunciation-accent-variant-not-available",
        "Pronunciation Accent Variant Not Available",
        "The selected pronunciation accent has no verified reference variant for this vocabulary.");
    public static readonly ApiErrorDescriptor PetCatalogConflict = new(
        StatusCodes.Status409Conflict, ErrorCodes.PetCatalogConflict,
        $"{ProblemTypeBaseUri}/pet-catalog-conflict", "Pet Catalog Conflict",
        "The requested change violates pet catalog integrity rules.");
    public static readonly ApiErrorDescriptor PetImageInvalid = new(
        StatusCodes.Status422UnprocessableEntity, ErrorCodes.PetImageInvalid,
        $"{ProblemTypeBaseUri}/pet-image-invalid", "Pet Image Invalid",
        "The pet image does not meet upload requirements.");
    public static readonly ApiErrorDescriptor PetImageRightsRequired = new(
        StatusCodes.Status422UnprocessableEntity, ErrorCodes.PetImageRightsRequired,
        $"{ProblemTypeBaseUri}/pet-image-rights-required", "Pet Image Rights Required",
        "Image source and usage rights must be confirmed before upload.");
    public static readonly ApiErrorDescriptor PetImageUploadFailed = new(
        StatusCodes.Status502BadGateway, ErrorCodes.PetImageUploadFailed,
        $"{ProblemTypeBaseUri}/pet-image-upload-failed", "Pet Image Upload Failed",
        "The image provider could not complete the upload.");
    public static readonly ApiErrorDescriptor PetRewardConfigurationInvalid = new(
        StatusCodes.Status422UnprocessableEntity, ErrorCodes.PetRewardConfigurationInvalid,
        $"{ProblemTypeBaseUri}/pet-reward-config-invalid", "Pet Reward Configuration Invalid",
        "The pet reward configuration cannot be used safely.");
    public static readonly ApiErrorDescriptor PetAcquisitionIdempotencyConflict = new(
        StatusCodes.Status409Conflict, ErrorCodes.PetAcquisitionIdempotencyConflict,
        $"{ProblemTypeBaseUri}/pet-acquisition-idempotency-conflict",
        "Pet Acquisition Idempotency Conflict",
        "The acquisition operation conflicts with an existing request.");
    public static readonly ApiErrorDescriptor PetExperienceIdempotencyConflict = new(
        StatusCodes.Status409Conflict, ErrorCodes.PetExperienceIdempotencyConflict,
        $"{ProblemTypeBaseUri}/pet-experience-idempotency-conflict",
        "Pet Experience Idempotency Conflict",
        "The pet experience operation conflicts with an existing request.");
    public static readonly ApiErrorDescriptor PetEvolutionIdempotencyConflict = new(
        StatusCodes.Status409Conflict, ErrorCodes.PetEvolutionIdempotencyConflict,
        $"{ProblemTypeBaseUri}/pet-evolution-idempotency-conflict",
        "Pet Evolution Idempotency Conflict",
        "The pet evolution operation conflicts with an existing request.");
    public static readonly ApiErrorDescriptor PetEvolutionNotEligible = new(
        StatusCodes.Status409Conflict, ErrorCodes.PetEvolutionNotEligible,
        $"{ProblemTypeBaseUri}/pet-evolution-not-eligible",
        "Pet Evolution Not Eligible",
        "The pet no longer satisfies the evolution requirements.");
    public static readonly ApiErrorDescriptor PetActiveSelectionIdempotencyConflict = new(
        StatusCodes.Status409Conflict, ErrorCodes.PetActiveSelectionIdempotencyConflict,
        $"{ProblemTypeBaseUri}/pet-active-selection-idempotency-conflict",
        "Pet Active Selection Idempotency Conflict",
        "The active-pet selection operation conflicts with an existing request.");
    public static readonly ApiErrorDescriptor PetActiveSelectionStateInvalid = new(
        StatusCodes.Status409Conflict, ErrorCodes.PetActiveSelectionStateInvalid,
        $"{ProblemTypeBaseUri}/pet-active-selection-state-invalid",
        "Pet Active Selection State Invalid",
        "The active-pet state cannot be changed safely.");
    public static readonly ApiErrorDescriptor PetCollectionRevisionConflict = new(
        StatusCodes.Status409Conflict, ErrorCodes.PetCollectionRevisionConflict,
        $"{ProblemTypeBaseUri}/pet-collection-revision-conflict",
        "Pet Collection Revision Conflict",
        "The collection changed on another device. Reload it before retrying.");
    public static readonly ApiErrorDescriptor PetCollectionOrderInvalid = new(
        StatusCodes.Status422UnprocessableEntity, ErrorCodes.PetCollectionOrderInvalid,
        $"{ProblemTypeBaseUri}/pet-collection-order-invalid",
        "Pet Collection Order Invalid",
        "The submitted order must contain every currently owned pet exactly once.");
    public static readonly ApiErrorDescriptor PetEffectCatalogInvalid = new(
        StatusCodes.Status422UnprocessableEntity, ErrorCodes.PetEffectCatalogInvalid,
        $"{ProblemTypeBaseUri}/pet-effect-catalog-invalid",
        "Pet Effect Catalog Invalid",
        "The pet effect catalog violates its contract.");
    public static readonly ApiErrorDescriptor PetEffectCompositionInvalid = new(
        StatusCodes.Status422UnprocessableEntity, ErrorCodes.PetEffectCompositionInvalid,
        $"{ProblemTypeBaseUri}/pet-effect-composition-invalid",
        "Pet Effect Composition Invalid",
        "The pet effect contributions cannot be combined safely.");
    public static readonly ApiErrorDescriptor PetEffectReleaseInvalid = new(
        StatusCodes.Status422UnprocessableEntity, ErrorCodes.PetEffectReleaseInvalid,
        $"{ProblemTypeBaseUri}/pet-effect-release-invalid",
        "Pet Effect Release Invalid",
        "The pet effect release violates scheduling or immutability rules.");
    public static readonly ApiErrorDescriptor PetEffectPolicyUnavailable = new(
        StatusCodes.Status503ServiceUnavailable, ErrorCodes.PetEffectPolicyUnavailable,
        $"{ProblemTypeBaseUri}/pet-effect-policy-unavailable",
        "Pet Effect Policy Unavailable",
        "No pet effect policy release is currently available.");
    public static readonly ApiErrorDescriptor CombatRulesetUnavailable = new(
        StatusCodes.Status503ServiceUnavailable, ErrorCodes.CombatRulesetUnavailable,
        $"{ProblemTypeBaseUri}/combat-ruleset-unavailable",
        "Combat Ruleset Unavailable",
        "New matches are temporarily unavailable because no verified combat ruleset is active.");
    public static readonly ApiErrorDescriptor RoomLocked = new(
        StatusCodes.Status403Forbidden, ErrorCodes.RoomLocked,
        $"{ProblemTypeBaseUri}/room-locked",
        "Room Locked",
        "The selected room cannot be challenged until all prerequisites are met.");
    public static readonly ApiErrorDescriptor ActiveMatchExists = new(
        StatusCodes.Status409Conflict, ErrorCodes.ActiveMatchExists,
        $"{ProblemTypeBaseUri}/active-match-exists",
        "Active Match Exists",
        "Complete or abandon the active PvE match before starting another one.");
    public static readonly ApiErrorDescriptor RoomCooldownActive = new(
        StatusCodes.Status409Conflict, ErrorCodes.RoomCooldownActive,
        $"{ProblemTypeBaseUri}/room-cooldown-active",
        "Room Cooldown Active",
        "The selected room is temporarily unavailable after the previous attempt.");
    public static readonly ApiErrorDescriptor FormationSlotCountInvalid = new(
        StatusCodes.Status422UnprocessableEntity, ErrorCodes.FormationSlotCountInvalid,
        $"{ProblemTypeBaseUri}/formation-slot-count-invalid", "Formation Slot Count Invalid",
        "The battle formation must fill every required slot.");
    public static readonly ApiErrorDescriptor DuplicatePetInFormation = new(
        StatusCodes.Status422UnprocessableEntity, ErrorCodes.DuplicatePetInFormation,
        $"{ProblemTypeBaseUri}/duplicate-pet-in-formation", "Duplicate Pet In Formation",
        "A pet may occupy only one formation slot.");
    public static readonly ApiErrorDescriptor PetNotOwned = new(
        StatusCodes.Status422UnprocessableEntity, ErrorCodes.PetNotOwned,
        $"{ProblemTypeBaseUri}/pet-not-owned", "Pet Not Owned",
        "One or more selected pets are not owned by the player.");
    public static readonly ApiErrorDescriptor PetNotEligible = new(
        StatusCodes.Status422UnprocessableEntity, ErrorCodes.PetNotEligible,
        $"{ProblemTypeBaseUri}/pet-not-eligible", "Pet Not Eligible",
        "One or more selected pets are not eligible for battle.");
    public static readonly ApiErrorDescriptor FormationSnapshotCorrupted = new(
        StatusCodes.Status409Conflict, ErrorCodes.FormationSnapshotCorrupted,
        $"{ProblemTypeBaseUri}/formation-snapshot-corrupted", "Formation Snapshot Corrupted",
        "The battle cannot continue because its immutable formation snapshot failed verification.");
    public static readonly ApiErrorDescriptor BattleQuestionSetInvalid = new(
        StatusCodes.Status422UnprocessableEntity, ErrorCodes.BattleQuestionSetInvalid,
        $"{ProblemTypeBaseUri}/battle-question-set-invalid", "Battle Question Set Invalid",
        "A battle cannot start until its question set satisfies the content and grading contract.");

    public static readonly ApiErrorDescriptor InternalServerError = new(
        StatusCodes.Status500InternalServerError,
        ApiErrorCodes.InternalServerError,
        $"{ProblemTypeBaseUri}/internal-server-error",
        "Internal Server Error",
        "An unexpected error occurred. Please try again later.");

    public static readonly ApiErrorDescriptor RequestFailed = new(
        StatusCodes.Status400BadRequest,
        ApiErrorCodes.RequestFailed,
        $"{ProblemTypeBaseUri}/request-failed",
        "Request Failed",
        "The request could not be completed.");

    private static readonly IReadOnlyDictionary<string, ApiErrorDescriptor> ByCode =
        new Dictionary<string, ApiErrorDescriptor>(StringComparer.Ordinal)
        {
            [BadRequest.Code] = BadRequest,
            [AuthenticationRequired.Code] = AuthenticationRequired,
            [AccessForbidden.Code] = AccessForbidden,
            [ResourceNotFound.Code] = ResourceNotFound,
            [Conflict.Code] = Conflict,
            [MatchAlreadyFinalized.Code] = MatchAlreadyFinalized,
            [ValidationFailed.Code] = ValidationFailed,
            [RateLimitExceeded.Code] = RateLimitExceeded,
            [ExternalServiceFailed.Code] = ExternalServiceFailed,
            [AiPreviewBatchSizeExceeded.Code] = AiPreviewBatchSizeExceeded,
            [AiMonthlyBudgetExceeded.Code] = AiMonthlyBudgetExceeded,
            [UserBudgetExceeded.Code] = UserBudgetExceeded,
            [UserDailyQuotaExceeded.Code] = UserDailyQuotaExceeded,
            [UserAiBlocked.Code] = UserAiBlocked,
            [InvalidGameAction.Code] = InvalidGameAction
            ,[VoiceConsentRequired.Code] = VoiceConsentRequired
            ,[IdempotencyConflict.Code] = IdempotencyConflict
            ,[PronunciationUnavailable.Code] = PronunciationUnavailable
            ,[PronunciationQuotaExceeded.Code] = PronunciationQuotaExceeded
            ,[PronunciationWordNotEligible.Code] = PronunciationWordNotEligible
            ,[PronunciationAccentVariantNotAvailable.Code] = PronunciationAccentVariantNotAvailable
            ,[PetCatalogConflict.Code] = PetCatalogConflict
            ,[PetImageInvalid.Code] = PetImageInvalid
            ,[PetImageRightsRequired.Code] = PetImageRightsRequired
            ,[PetImageUploadFailed.Code] = PetImageUploadFailed
            ,[PetRewardConfigurationInvalid.Code] = PetRewardConfigurationInvalid
            ,[PetAcquisitionIdempotencyConflict.Code] = PetAcquisitionIdempotencyConflict
            ,[PetExperienceIdempotencyConflict.Code] = PetExperienceIdempotencyConflict
            ,[PetEvolutionIdempotencyConflict.Code] = PetEvolutionIdempotencyConflict
            ,[PetEvolutionNotEligible.Code] = PetEvolutionNotEligible
            ,[PetActiveSelectionIdempotencyConflict.Code] = PetActiveSelectionIdempotencyConflict
            ,[PetActiveSelectionStateInvalid.Code] = PetActiveSelectionStateInvalid
            ,[PetCollectionRevisionConflict.Code] = PetCollectionRevisionConflict
            ,[PetCollectionOrderInvalid.Code] = PetCollectionOrderInvalid
            ,[PetEffectCatalogInvalid.Code] = PetEffectCatalogInvalid
            ,[PetEffectCompositionInvalid.Code] = PetEffectCompositionInvalid
            ,[PetEffectReleaseInvalid.Code] = PetEffectReleaseInvalid
            ,[PetEffectPolicyUnavailable.Code] = PetEffectPolicyUnavailable
            ,[CombatRulesetUnavailable.Code] = CombatRulesetUnavailable
            ,[RoomLocked.Code] = RoomLocked
            ,[ActiveMatchExists.Code] = ActiveMatchExists
            ,[RoomCooldownActive.Code] = RoomCooldownActive
            ,[FormationSlotCountInvalid.Code] = FormationSlotCountInvalid
            ,[DuplicatePetInFormation.Code] = DuplicatePetInFormation
            ,[PetNotOwned.Code] = PetNotOwned
            ,[PetNotEligible.Code] = PetNotEligible
            ,[FormationSnapshotCorrupted.Code] = FormationSnapshotCorrupted
            ,[BattleQuestionSetInvalid.Code] = BattleQuestionSetInvalid
        };

    public static ApiErrorDescriptor ForApplicationCode(string code) =>
        ByCode.GetValueOrDefault(code, InternalServerError);

    public static ApiErrorDescriptor ForStatus(int status) => status switch
    {
        StatusCodes.Status400BadRequest => BadRequest,
        StatusCodes.Status401Unauthorized => AuthenticationRequired,
        StatusCodes.Status403Forbidden => AccessForbidden,
        StatusCodes.Status404NotFound => ResourceNotFound,
        StatusCodes.Status405MethodNotAllowed => MethodNotAllowed,
        StatusCodes.Status409Conflict => Conflict,
        StatusCodes.Status415UnsupportedMediaType => UnsupportedMediaType,
        StatusCodes.Status422UnprocessableEntity => ValidationFailed,
        StatusCodes.Status429TooManyRequests => RateLimitExceeded,
        StatusCodes.Status502BadGateway => ExternalServiceFailed,
        _ when status >= StatusCodes.Status500InternalServerError =>
            InternalServerError with { Status = status },
        _ => RequestFailed with { Status = status }
    };
}
