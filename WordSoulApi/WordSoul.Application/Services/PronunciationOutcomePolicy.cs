using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services;

public static class PronunciationOutcomePolicy
{
    public const string AudioQualityFailureCode = "AUDIO_QUALITY_INSUFFICIENT";
    public const string UnreliableResultFailureCode = "UNRELIABLE_RESULT";

    private static readonly HashSet<string> BlockingAudioQualityFlags = new(
        StringComparer.OrdinalIgnoreCase)
    {
        "SILENCE_DETECTED",
        "AUDIO_TOO_QUIET",
        "AUDIO_CLIPPING",
        "EXCESSIVE_NOISE",
        "LOW_SNR",
        "TRUNCATED_AUDIO"
    };

    public static bool HasBlockingAudioQualityFlag(IEnumerable<string> qualityFlags)
    {
        ArgumentNullException.ThrowIfNull(qualityFlags);
        return qualityFlags.Any(flag => !string.IsNullOrWhiteSpace(flag) &&
            BlockingAudioQualityFlags.Contains(flag.Trim()));
    }

    public static PronunciationOutcomeNature? Classify(
        PronunciationAttemptStatus status,
        string? academicClassification)
    {
        return status switch
        {
            PronunciationAttemptStatus.Processing => null,
            PronunciationAttemptStatus.SubstandardAudio => PronunciationOutcomeNature.SubstandardAudio,
            PronunciationAttemptStatus.TechnicalFailure => PronunciationOutcomeNature.TechnicalFault,
            PronunciationAttemptStatus.Completed => academicClassification switch
            {
                PronunciationFeedbackPolicy.Mastered or PronunciationFeedbackPolicy.Good =>
                    PronunciationOutcomeNature.ScoredPronunciation,
                PronunciationFeedbackPolicy.NeedsPractice or PronunciationFeedbackPolicy.Substandard =>
                    PronunciationOutcomeNature.Mispronunciation,
                _ => null
            },
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown pronunciation status.")
        };
    }
}
