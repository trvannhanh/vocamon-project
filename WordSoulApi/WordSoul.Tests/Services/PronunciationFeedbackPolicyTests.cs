using FluentAssertions;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Services;

namespace WordSoul.Tests.Services;

public sealed class PronunciationFeedbackPolicyTests
{
    [Theory]
    [InlineData(80, "#10B981")]
    [InlineData(50, "#F59E0B")]
    [InlineData(49.9, "#EF4444")]
    public void Phoneme_colors_follow_feedback_thresholds(double score, string expected) =>
        PronunciationFeedbackPolicy.HighlightColor(score).Should().Be(expected);

    [Fact]
    public void Strong_phonemes_produce_no_priority_feedback()
    {
        var result = PronunciationFeedbackPolicy.BuildPriorityFeedback("think",
        [
            new PhonemeAssessmentDetail { Phoneme = "θ", AccuracyScore = 85, CharStartIndex = 0, CharLength = 2 },
            new PhonemeAssessmentDetail { Phoneme = "ɪ", AccuracyScore = 90, CharStartIndex = 2, CharLength = 1 }
        ]);

        result.PriorityWeakPhonemes.Should().BeEmpty();
    }

    [Fact]
    public void Th_phoneme_keeps_exact_span_and_articulation_tip()
    {
        var result = PronunciationFeedbackPolicy.BuildPriorityFeedback("think",
        [
            new PhonemeAssessmentDetail { Phoneme = "θ", AccuracyScore = 40, CharStartIndex = 0, CharLength = 2 }
        ]);

        var phoneme = result.PriorityWeakPhonemes.Should().ContainSingle().Subject;
        phoneme.CharStartIndex.Should().Be(0);
        phoneme.CharLength.Should().Be(2);
        phoneme.ArticulationTipVi.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Multidimensional_policy_does_not_master_high_overall_with_missing_sounds()
    {
        var result = PronunciationFeedbackPolicy.Evaluate(85, 88, 65, 86);

        result.Classification.Should().Be(PronunciationFeedbackPolicy.NeedsPractice);
    }
}
