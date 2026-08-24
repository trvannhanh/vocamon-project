namespace WordSoul.Application.Exceptions;

public sealed class VoiceConsentRequiredException() : WordSoulException("Active voice consent is required.")
{ public override string Code => ErrorCodes.VoiceConsentRequired; }

public sealed class IdempotencyConflictException() : WordSoulException("AudioAttemptId was already used with a different payload.")
{ public override string Code => ErrorCodes.IdempotencyConflict; }

public sealed class PronunciationUnavailableException(string message, Exception? inner = null)
    : WordSoulException(message, inner ?? new InvalidOperationException(message))
{ public override string Code => ErrorCodes.PronunciationUnavailable; }
