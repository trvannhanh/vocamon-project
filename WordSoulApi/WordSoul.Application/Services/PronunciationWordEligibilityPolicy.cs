using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services;

public static class PronunciationWordEligibilityPolicy
{
    public const string Version = "M05-ELIGIBLE-WORD-CRITERIA-1.1";
    public const string ReadyStatus = "PRONUNCIATION_READY";

    public static PronunciationWordEligibilityDecision Evaluate(Vocabulary vocabulary)
    {
        ArgumentNullException.ThrowIfNull(vocabulary);
        var reasons = new List<string>();

        if (vocabulary.PublicationStatus != VocabularyPublicationStatus.Published)
            reasons.Add(PronunciationEligibilityReasonCodes.ContentNotPublished);

        var canonical = vocabulary.Word?.Trim() ?? string.Empty;
        if (!IsValidCanonical(canonical))
            reasons.Add(PronunciationEligibilityReasonCodes.InvalidCanonicalText);

        var ipa = vocabulary.Pronunciation?.Trim() ?? string.Empty;
        if (ipa.Length == 0)
            reasons.Add(PronunciationEligibilityReasonCodes.MissingIpa);
        else if (!IsValidIpa(ipa))
            reasons.Add(PronunciationEligibilityReasonCodes.InvalidIpa);

        var audioUrl = vocabulary.PronunciationUrl?.Trim() ?? string.Empty;
        if (audioUrl.Length == 0)
            reasons.Add(PronunciationEligibilityReasonCodes.MissingAudioSample);
        else if (!Uri.TryCreate(audioUrl, UriKind.Absolute, out var audioUri) ||
                 !string.Equals(audioUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            reasons.Add(PronunciationEligibilityReasonCodes.InvalidAudioSampleUrl);

        if (!vocabulary.PronunciationAudioRightsCleared)
            reasons.Add(PronunciationEligibilityReasonCodes.AudioRightsNotCleared);

        return new PronunciationWordEligibilityDecision(reasons.Count == 0, canonical, reasons);
    }

    private static bool IsValidCanonical(string value)
    {
        if (value.Length is < 1 or > 100 || value[0] is ' ' or '-' || value[^1] is ' ' or '-')
            return false;

        var previousWasSeparator = false;
        foreach (var character in value)
        {
            var isAsciiLetter = character is >= 'A' and <= 'Z' or >= 'a' and <= 'z';
            var isSeparator = character is ' ' or '-';
            if (!isAsciiLetter && !isSeparator || isSeparator && previousWasSeparator)
                return false;
            previousWasSeparator = isSeparator;
        }
        return true;
    }

    private static bool IsValidIpa(string value)
    {
        if (value.Length is < 3 or > 200)
            return false;
        var delimited = value[0] == '/' && value[^1] == '/' || value[0] == '[' && value[^1] == ']';
        if (!delimited)
            return false;

        var hasLetter = false;
        for (var index = 1; index < value.Length - 1; index++)
        {
            var character = value[index];
            if (char.IsControl(character) || character is '<' or '>' or '{' or '}')
                return false;
            hasLetter |= char.IsLetter(character);
        }
        return hasLetter && !string.IsNullOrWhiteSpace(value[1..^1]);
    }
}

public sealed record PronunciationWordEligibilityDecision(
    bool IsEligible,
    string CanonicalWord,
    IReadOnlyList<string> ReasonCodes);

public static class PronunciationEligibilityReasonCodes
{
    public const string ContentNotPublished = "CONTENT_NOT_PUBLISHED";
    public const string InvalidCanonicalText = "INVALID_CANONICAL_TEXT";
    public const string MissingIpa = "MISSING_IPA";
    public const string InvalidIpa = "INVALID_IPA";
    public const string MissingAudioSample = "MISSING_AUDIO_SAMPLE";
    public const string InvalidAudioSampleUrl = "INVALID_AUDIO_SAMPLE_URL";
    public const string AudioRightsNotCleared = "AUDIO_RIGHTS_NOT_CLEARED";
}
