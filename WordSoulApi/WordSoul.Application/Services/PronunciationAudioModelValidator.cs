using WordSoul.Application.DTOs.Pronunciation;

namespace WordSoul.Application.Services;

public static class PronunciationAudioModelValidator
{
    public const string Version = "M05-AUDIO-MODEL-DATA-1.1";
    public const int MinimumDurationMs = 201;
    public const int MaximumDurationMs = 14_999;

    public static IReadOnlyList<string> Validate(AudioModelSampleDto sample)
    {
        ArgumentNullException.ThrowIfNull(sample);
        var reasons = new List<string>();

        if (sample.VocabularyId <= 0 || string.IsNullOrWhiteSpace(sample.Headword) ||
            string.IsNullOrWhiteSpace(sample.Meaning))
            reasons.Add(AudioModelValidationReasonCodes.InvalidContentReference);
        if (sample.AccentCode is not ("en-US" or "en-GB"))
            reasons.Add(AudioModelValidationReasonCodes.InvalidAccentCode);
        if (!IsDelimitedIpa(sample.IpaTranscript))
            reasons.Add(AudioModelValidationReasonCodes.InvalidIpa);
        if (sample.PrimaryStressIndex <= 0)
            reasons.Add(AudioModelValidationReasonCodes.InvalidPrimaryStressIndex);
        if (sample.DurationMs is < MinimumDurationMs or > MaximumDurationMs)
            reasons.Add(AudioModelValidationReasonCodes.InvalidDuration);
        if (!IsHttps(sample.AudioUrl) || string.IsNullOrWhiteSpace(sample.MimeType))
            reasons.Add(AudioModelValidationReasonCodes.InvalidAudioAsset);
        if (sample.WaveformPeaks is null ||
            sample.WaveformPeaks.Count != PronunciationWaveformPeaks.PeakCount ||
            sample.WaveformPeaks.Any(peak => peak is < 0 or > 100))
            reasons.Add(AudioModelValidationReasonCodes.InvalidWaveformPeaks);
        if (sample.Phonemes is null || !HasValidPhonemeTimings(sample.Phonemes, sample.DurationMs))
            reasons.Add(AudioModelValidationReasonCodes.InvalidPhonemeTimings);

        var provenance = sample.Provenance;
        if (provenance is null ||
            !string.Equals(provenance.DataVersion, Version, StringComparison.Ordinal) ||
            !IsHttps(provenance.SourceUrl) || !IsHttps(provenance.AccentEvidenceUrl) ||
            !IsSha1(provenance.SourceSha1) ||
            !string.Equals(provenance.DerivedDataAlgorithmVersion,
                PronunciationWaveformPeaks.AlgorithmVersion, StringComparison.Ordinal))
            reasons.Add(AudioModelValidationReasonCodes.InvalidProvenance);

        return reasons;
    }

    private static bool IsDelimitedIpa(string value) =>
        value.Length >= 3 && (value[0] == '/' && value[^1] == '/' || value[0] == '[' && value[^1] == ']');

    private static bool IsHttps(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);

    private static bool IsSha1(string value) =>
        value.Length == 40 && value.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f');

    private static bool HasValidPhonemeTimings(IReadOnlyList<PhonemeTimingDto> phonemes, int durationMs)
    {
        var previousEnd = 0;
        foreach (var phoneme in phonemes)
        {
            if (string.IsNullOrWhiteSpace(phoneme.PhonemeSymbol) || phoneme.StartTimeMs < previousEnd ||
                phoneme.EndTimeMs <= phoneme.StartTimeMs || phoneme.EndTimeMs > durationMs)
                return false;
            previousEnd = phoneme.EndTimeMs;
        }
        return true;
    }
}

public static class AudioModelValidationReasonCodes
{
    public const string InvalidContentReference = "INVALID_AUDIO_MODEL_CONTENT_REFERENCE";
    public const string InvalidAccentCode = "INVALID_AUDIO_MODEL_ACCENT";
    public const string InvalidIpa = "INVALID_AUDIO_MODEL_IPA";
    public const string InvalidPrimaryStressIndex = "INVALID_AUDIO_MODEL_PRIMARY_STRESS";
    public const string InvalidDuration = "INVALID_AUDIO_SAMPLE_DURATION";
    public const string InvalidAudioAsset = "INVALID_AUDIO_MODEL_ASSET";
    public const string InvalidWaveformPeaks = "INVALID_AUDIO_MODEL_WAVEFORM";
    public const string InvalidPhonemeTimings = "INVALID_AUDIO_MODEL_PHONEME_TIMINGS";
    public const string InvalidProvenance = "INVALID_AUDIO_MODEL_PROVENANCE";
}
