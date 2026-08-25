using FluentAssertions;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Services;

namespace WordSoul.Tests.Services;

public sealed class PronunciationFairnessEvaluatorTests
{
    [Fact]
    public void Balanced_pitch_and_device_fixtures_pass_default_gate()
    {
        var samples = Fixtures(100, pitchLow: 90, pitchHigh: 88, deviceBluetooth: 86, deviceOpus: 90);

        var report = new PronunciationFairnessEvaluator().Evaluate(samples);

        report.Status.Should().Be(PronunciationFairnessStatus.Pass);
        report.PolicyVersion.Should().Be("pronunciation-fairness-v1");
        report.Metrics.Should().OnlyContain(x => x.Status == PronunciationFairnessStatus.Pass);
        report.Metrics.Single(x => x.Dimension == PronunciationFairnessDimension.Pitch)
            .MaximumMeanDeltaPoints.Should().Be(2);
        report.Metrics.Single(x => x.Dimension == PronunciationFairnessDimension.Device)
            .MaximumMeanDeltaPoints.Should().Be(4);
        report.Alerts.Should().BeEmpty();
    }

    [Fact]
    public void Bias_delta_above_eight_points_emits_release_hold_alert()
    {
        var samples = Fixtures(100, pitchLow: 90, pitchHigh: 80.5, deviceBluetooth: 88, deviceOpus: 88);

        var report = new PronunciationFairnessEvaluator().Evaluate(samples);

        report.Status.Should().Be(PronunciationFairnessStatus.Fail);
        var alert = report.Alerts.Should().ContainSingle().Subject;
        alert.Code.Should().Be(PronunciationFairnessEvaluator.BiasAlertCode);
        alert.DeltaPoints.Should().Be(9.5);
        alert.RequiredAction.Should().Contain("do not adjust learner scores");
    }

    [Fact]
    public void Fewer_than_one_hundred_pairs_is_insufficient_not_a_pass()
    {
        var report = new PronunciationFairnessEvaluator().Evaluate(Fixtures(
            99, pitchLow: 90, pitchHigh: 90, deviceBluetooth: 90, deviceOpus: 90));

        report.Status.Should().Be(PronunciationFairnessStatus.InsufficientData);
        report.Metrics.Should().OnlyContain(x => x.PairedSampleCount == 99 &&
            x.Status == PronunciationFairnessStatus.InsufficientData);
    }

    [Fact]
    public void Evaluation_is_read_only_and_does_not_hide_known_pronunciation_errors()
    {
        var samples = Fixtures(100, pitchLow: 31, pitchHigh: 30, deviceBluetooth: 29,
            deviceOpus: 30, referenceOutcome: PronunciationReferenceOutcome.KnownPronunciationError);
        var originalScores = samples.Select(x => x.PronunciationScore).ToArray();

        var report = new PronunciationFairnessEvaluator().Evaluate(samples);

        report.ScoreAdjustmentAllowed.Should().BeFalse();
        samples.Select(x => x.PronunciationScore).Should().Equal(originalScores);
        report.Metrics.SelectMany(x => x.CohortMeanScores.Values).Should().OnlyContain(x => x < 40);
    }

    [Fact]
    public void Pair_with_different_reference_outcomes_is_rejected()
    {
        PronunciationFairnessSample[] samples =
        [
            new("pair-1", PronunciationFairnessDimension.Pitch, PronunciationFairnessCohort.LowPitch, PronunciationReferenceOutcome.Accepted, 90),
            new("pair-1", PronunciationFairnessDimension.Pitch, PronunciationFairnessCohort.HighPitch, PronunciationReferenceOutcome.KnownPronunciationError, 70)
        ];

        var action = () => new PronunciationFairnessEvaluator().Evaluate(samples);

        action.Should().Throw<ArgumentException>().WithMessage("*same controlled reference outcome*");
    }

    [Fact]
    public void Policy_cannot_weaken_minimum_sample_or_delta_gates()
    {
        var evaluator = new PronunciationFairnessEvaluator(new PronunciationFairnessOptions
        {
            MinimumPairedSamples = 99,
            AnomalyThresholdPoints = 9
        });

        var action = () => evaluator.Evaluate([]);

        action.Should().Throw<ArgumentOutOfRangeException>().WithMessage("*cannot be weaker*");
    }

    private static List<PronunciationFairnessSample> Fixtures(int count, double pitchLow,
        double pitchHigh, double deviceBluetooth, double deviceOpus,
        PronunciationReferenceOutcome referenceOutcome = PronunciationReferenceOutcome.Accepted)
    {
        var samples = new List<PronunciationFairnessSample>(count * 5);
        for (var index = 0; index < count; index++)
        {
            var comparisonId = $"fixture-{index:D3}";
            samples.Add(new(comparisonId, PronunciationFairnessDimension.Pitch,
                PronunciationFairnessCohort.LowPitch, referenceOutcome, pitchLow));
            samples.Add(new(comparisonId, PronunciationFairnessDimension.Pitch,
                PronunciationFairnessCohort.HighPitch, referenceOutcome, pitchHigh));
            samples.Add(new(comparisonId, PronunciationFairnessDimension.Pitch,
                PronunciationFairnessCohort.ChildPitch, referenceOutcome, (pitchLow + pitchHigh) / 2));
            samples.Add(new(comparisonId, PronunciationFairnessDimension.Device,
                PronunciationFairnessCohort.BluetoothSbc, referenceOutcome, deviceBluetooth));
            samples.Add(new(comparisonId, PronunciationFairnessDimension.Device,
                PronunciationFairnessCohort.Opus64Kbps, referenceOutcome, deviceOpus));
        }
        return samples;
    }
}
