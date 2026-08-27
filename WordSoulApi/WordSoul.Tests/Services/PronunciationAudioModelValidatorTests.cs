using FluentAssertions;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Services;

namespace WordSoul.Tests.Services;

public sealed class PronunciationAudioModelValidatorTests
{
    [Fact]
    public void Complete_sample_passes_contract_validation()
    {
        PronunciationAudioModelValidator.Validate(ValidSample()).Should().BeEmpty();
    }

    [Fact]
    public void Zero_duration_is_rejected_with_stable_reason()
    {
        var sample = ValidSample();
        sample.DurationMs = 0;

        PronunciationAudioModelValidator.Validate(sample)
            .Should().Contain(AudioModelValidationReasonCodes.InvalidDuration);
    }

    [Fact]
    public void Missing_accent_evidence_is_not_inferred()
    {
        var sample = ValidSample();
        sample.Provenance.AccentEvidenceUrl = "";

        PronunciationAudioModelValidator.Validate(sample)
            .Should().Contain(AudioModelValidationReasonCodes.InvalidProvenance);
    }

    [Fact]
    public void Phoneme_timing_must_be_ordered_and_inside_duration()
    {
        var sample = ValidSample();
        sample.Phonemes =
        [
            new PhonemeTimingDto { PhonemeSymbol = "k", StartTimeMs = 100, EndTimeMs = 300 },
            new PhonemeTimingDto { PhonemeSymbol = "æ", StartTimeMs = 250, EndTimeMs = 500 }
        ];

        PronunciationAudioModelValidator.Validate(sample)
            .Should().Contain(AudioModelValidationReasonCodes.InvalidPhonemeTimings);
    }

    [Fact]
    public void Waveform_calculation_is_deterministic_and_has_fifty_normalized_points()
    {
        var samples = Enumerable.Range(0, 500)
            .Select(index => index % 25 / 25f)
            .ToArray();

        var first = PronunciationWaveformPeaks.Calculate(samples);
        var second = PronunciationWaveformPeaks.Calculate(samples);

        first.Should().Equal(second).And.HaveCount(50);
        first.Should().OnlyContain(peak => peak >= 0 && peak <= 100);
        first.Should().Contain(100);
    }

    private static AudioModelSampleDto ValidSample() => new()
    {
        VocabularyId = 1,
        Headword = "cat",
        Meaning = "con mèo",
        AccentCode = "en-US",
        IpaTranscript = "/kæt/",
        PrimaryStressIndex = 1,
        DurationMs = 627,
        AudioUrl = "https://upload.wikimedia.org/example.wav",
        MimeType = "audio/wav",
        WaveformPeaks = Enumerable.Repeat(50, 50).ToList(),
        Phonemes =
        [
            new PhonemeTimingDto { PhonemeSymbol = "k", StartTimeMs = 10, EndTimeMs = 150 },
            new PhonemeTimingDto { PhonemeSymbol = "æ", StartTimeMs = 150, EndTimeMs = 400 },
            new PhonemeTimingDto { PhonemeSymbol = "t", StartTimeMs = 400, EndTimeMs = 600 }
        ],
        Provenance = new AudioModelProvenanceDto
        {
            DataVersion = PronunciationAudioModelValidator.Version,
            SourceUrl = "https://commons.wikimedia.org/wiki/File:cat.wav",
            SourceSha1 = "0269db663f8546b074ccdcb8c652f5c2b35cc261",
            AccentEvidenceUrl = "https://en.wiktionary.org/wiki/User:NaomiAmethyst",
            DerivedDataAlgorithmVersion = PronunciationWaveformPeaks.AlgorithmVersion
        }
    };
}
