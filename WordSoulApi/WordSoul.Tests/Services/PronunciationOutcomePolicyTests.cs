using FluentAssertions;
using WordSoul.Application.Services;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services;

public sealed class PronunciationOutcomePolicyTests
{
    [Theory]
    [InlineData(PronunciationAttemptStatus.Completed, "MASTERED", PronunciationOutcomeNature.ScoredPronunciation)]
    [InlineData(PronunciationAttemptStatus.Completed, "GOOD", PronunciationOutcomeNature.ScoredPronunciation)]
    [InlineData(PronunciationAttemptStatus.Completed, "NEEDS_PRACTICE", PronunciationOutcomeNature.Mispronunciation)]
    [InlineData(PronunciationAttemptStatus.Completed, "SUBSTANDARD", PronunciationOutcomeNature.Mispronunciation)]
    [InlineData(PronunciationAttemptStatus.SubstandardAudio, null, PronunciationOutcomeNature.SubstandardAudio)]
    [InlineData(PronunciationAttemptStatus.TechnicalFailure, null, PronunciationOutcomeNature.TechnicalFault)]
    public void Outcome_natures_are_mutually_exclusive(
        PronunciationAttemptStatus status,
        string? classification,
        PronunciationOutcomeNature expected)
    {
        PronunciationOutcomePolicy.Classify(status, classification).Should().Be(expected);
    }

    [Theory]
    [InlineData("SILENCE_DETECTED")]
    [InlineData("audio_too_quiet")]
    [InlineData("AUDIO_CLIPPING")]
    [InlineData("EXCESSIVE_NOISE")]
    [InlineData("LOW_SNR")]
    [InlineData("TRUNCATED_AUDIO")]
    public void Blocking_audio_flags_are_not_mispronunciation(string flag)
    {
        PronunciationOutcomePolicy.HasBlockingAudioQualityFlag([flag]).Should().BeTrue();
    }

    [Fact]
    public void Informational_quality_flag_remains_scorable()
    {
        PronunciationOutcomePolicy.HasBlockingAudioQualityFlag(["fixture"]).Should().BeFalse();
    }

    [Theory]
    [InlineData(PronunciationAttemptStatus.Processing, null)]
    [InlineData(PronunciationAttemptStatus.Completed, null)]
    [InlineData(PronunciationAttemptStatus.Completed, "UNKNOWN")]
    public void Non_final_or_malformed_scored_state_has_no_outcome(
        PronunciationAttemptStatus status, string? classification)
    {
        PronunciationOutcomePolicy.Classify(status, classification).Should().BeNull();
    }
}
