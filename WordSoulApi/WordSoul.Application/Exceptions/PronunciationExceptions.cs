namespace WordSoul.Application.Exceptions;

public sealed class VoiceConsentRequiredException() : WordSoulException("Active voice consent is required.")
{ public override string Code => ErrorCodes.VoiceConsentRequired; }

public sealed class IdempotencyConflictException() : WordSoulException("AudioAttemptId was already used with a different payload.")
{ public override string Code => ErrorCodes.IdempotencyConflict; }

public sealed class PronunciationUnavailableException(string message, Exception? inner = null)
    : WordSoulException(message, inner ?? new InvalidOperationException(message))
{ public override string Code => ErrorCodes.PronunciationUnavailable; }

public sealed class PronunciationQuotaExceededException(DateTime retryAtUtc, string scope, int limit)
    : RateLimitException(
        "Pronunciation assessment quota reached. Listening and self-practice remain available.",
        Math.Max(1, (int)Math.Ceiling((retryAtUtc - DateTime.UtcNow).TotalSeconds)),
        retryAtUtc,
        scope,
        limit)
{
    public override string Code => ErrorCodes.PronunciationQuotaExceeded;
}

public sealed class PronunciationWordNotEligibleException(IReadOnlyList<string> reasonCodes)
    : WordSoulException($"Vocabulary is not eligible for pronunciation practice: {string.Join(", ", reasonCodes)}.")
{
    public override string Code => ErrorCodes.PronunciationWordNotEligible;
    public IReadOnlyList<string> ReasonCodes { get; } = reasonCodes;
}

public sealed class PronunciationAccentVariantNotAvailableException(string targetAccent)
    : WordSoulException($"Pronunciation reference variant is not available for accent {targetAccent}.")
{
    public override string Code => ErrorCodes.PronunciationAccentVariantNotAvailable;
    public string TargetAccent { get; } = targetAccent;
}
