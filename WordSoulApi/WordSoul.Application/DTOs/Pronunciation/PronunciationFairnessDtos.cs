namespace WordSoul.Application.DTOs.Pronunciation;

public enum PronunciationFairnessDimension
{
    Pitch,
    Device
}

public enum PronunciationFairnessCohort
{
    LowPitch,
    HighPitch,
    ChildPitch,
    BluetoothSbc,
    IntegratedDevice,
    Opus64Kbps
}

public enum PronunciationFairnessStatus
{
    Pass,
    Fail,
    InsufficientData
}

public enum PronunciationReferenceOutcome
{
    Accepted,
    KnownPronunciationError
}

public sealed record PronunciationFairnessSample(
    string ComparisonId,
    PronunciationFairnessDimension Dimension,
    PronunciationFairnessCohort Cohort,
    PronunciationReferenceOutcome ReferenceOutcome,
    double PronunciationScore);

public sealed class PronunciationFairnessOptions
{
    public string PolicyVersion { get; init; } = "pronunciation-fairness-v1";
    public int MinimumPairedSamples { get; init; } = 100;
    public double PitchTolerancePoints { get; init; } = 5;
    public double DeviceTolerancePoints { get; init; } = 5;
    public double AnomalyThresholdPoints { get; init; } = 8;
}

public sealed class PronunciationFairnessReport
{
    public string PolicyVersion { get; init; } = "";
    public PronunciationFairnessStatus Status { get; init; }
    public bool ScoreAdjustmentAllowed { get; init; }
    public IReadOnlyList<PronunciationFairnessMetric> Metrics { get; init; } = [];
    public IReadOnlyList<PronunciationFairnessAlert> Alerts { get; init; } = [];
}

public sealed class PronunciationFairnessMetric
{
    public PronunciationFairnessDimension Dimension { get; init; }
    public PronunciationFairnessStatus Status { get; init; }
    public int PairedSampleCount { get; init; }
    public double MaximumMeanDeltaPoints { get; init; }
    public double TolerancePoints { get; init; }
    public IReadOnlyDictionary<string, double> CohortMeanScores { get; init; } =
        new Dictionary<string, double>();
}

public sealed record PronunciationFairnessAlert(
    string Code,
    PronunciationFairnessDimension Dimension,
    double DeltaPoints,
    string RequiredAction);
