using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Application.Services;

/// <summary>
/// Offline, read-only evaluator for controlled pronunciation fixtures. It never adjusts learner scores
/// and does not accept user identifiers, demographic profiles, audio, or provider payloads.
/// </summary>
public sealed class PronunciationFairnessEvaluator(PronunciationFairnessOptions? options = null)
    : IPronunciationFairnessEvaluator
{
    public const string BiasAlertCode = "PRONUNCIATION_BIAS_ANOMALY_ALERT";
    private readonly PronunciationFairnessOptions _options = options ?? new PronunciationFairnessOptions();

    public PronunciationFairnessReport Evaluate(IReadOnlyCollection<PronunciationFairnessSample> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        ValidateOptions();
        ValidateSamples(samples);

        var metrics = Enum.GetValues<PronunciationFairnessDimension>()
            .Select(dimension => EvaluateDimension(samples, dimension))
            .ToList();
        var alerts = metrics
            .Where(metric => metric.Status != PronunciationFairnessStatus.InsufficientData &&
                metric.MaximumMeanDeltaPoints > _options.AnomalyThresholdPoints)
            .Select(metric => new PronunciationFairnessAlert(BiasAlertCode, metric.Dimension,
                metric.MaximumMeanDeltaPoints,
                "Hold release and investigate the provider, fixture balance, and audio pipeline; do not adjust learner scores."))
            .ToList();

        var status = metrics.Any(x => x.Status == PronunciationFairnessStatus.Fail)
            ? PronunciationFairnessStatus.Fail
            : metrics.Any(x => x.Status == PronunciationFairnessStatus.InsufficientData)
                ? PronunciationFairnessStatus.InsufficientData
                : PronunciationFairnessStatus.Pass;
        return new PronunciationFairnessReport
        {
            PolicyVersion = _options.PolicyVersion,
            Status = status,
            ScoreAdjustmentAllowed = false,
            Metrics = metrics,
            Alerts = alerts
        };
    }

    private PronunciationFairnessMetric EvaluateDimension(
        IReadOnlyCollection<PronunciationFairnessSample> samples, PronunciationFairnessDimension dimension)
    {
        var dimensionSamples = samples.Where(x => x.Dimension == dimension).ToList();
        var cohorts = dimensionSamples.Select(x => x.Cohort).Distinct().Order().ToList();
        if (cohorts.Count < 2)
            return Insufficient(dimension, 0, Tolerance(dimension));

        var cohortIds = cohorts.ToDictionary(cohort => cohort,
            cohort => dimensionSamples.Where(x => x.Cohort == cohort)
                .Select(x => x.ComparisonId).ToHashSet(StringComparer.Ordinal));
        var pairedIds = new HashSet<string>(cohortIds[cohorts[0]], StringComparer.Ordinal);
        foreach (var cohort in cohorts.Skip(1)) pairedIds.IntersectWith(cohortIds[cohort]);

        var means = pairedIds.Count == 0
            ? new Dictionary<string, double>(StringComparer.Ordinal)
            : cohorts.ToDictionary(cohort => cohort.ToString(),
                cohort => dimensionSamples.Where(x => x.Cohort == cohort && pairedIds.Contains(x.ComparisonId))
                    .Average(x => x.PronunciationScore), StringComparer.Ordinal);
        var delta = means.Count == 0 ? 0 : means.Values.Max() - means.Values.Min();
        var tolerance = Tolerance(dimension);
        var status = pairedIds.Count < _options.MinimumPairedSamples
            ? PronunciationFairnessStatus.InsufficientData
            : delta <= tolerance ? PronunciationFairnessStatus.Pass : PronunciationFairnessStatus.Fail;
        return new PronunciationFairnessMetric
        {
            Dimension = dimension,
            Status = status,
            PairedSampleCount = pairedIds.Count,
            MaximumMeanDeltaPoints = Math.Round(delta, 3),
            TolerancePoints = tolerance,
            CohortMeanScores = means.ToDictionary(x => x.Key, x => Math.Round(x.Value, 3), StringComparer.Ordinal)
        };
    }

    private static PronunciationFairnessMetric Insufficient(PronunciationFairnessDimension dimension,
        int pairCount, double tolerance) => new()
        {
            Dimension = dimension,
            Status = PronunciationFairnessStatus.InsufficientData,
            PairedSampleCount = pairCount,
            TolerancePoints = tolerance
        };

    private double Tolerance(PronunciationFairnessDimension dimension) =>
        dimension == PronunciationFairnessDimension.Pitch
            ? _options.PitchTolerancePoints
            : _options.DeviceTolerancePoints;

    private void ValidateOptions()
    {
        if (string.IsNullOrWhiteSpace(_options.PolicyVersion) || _options.PolicyVersion.Length > 50 ||
            _options.MinimumPairedSamples < 100 || _options.PitchTolerancePoints is < 0 or > 5 ||
            _options.DeviceTolerancePoints is < 0 or > 5 || _options.AnomalyThresholdPoints is < 0 or > 8)
            throw new ArgumentOutOfRangeException(nameof(_options),
                "Fairness policy cannot be weaker than the versioned minimum sample and maximum delta gates.");
    }

    private static void ValidateSamples(IReadOnlyCollection<PronunciationFairnessSample> samples)
    {
        foreach (var sample in samples)
        {
            if (string.IsNullOrWhiteSpace(sample.ComparisonId) ||
                !Enum.IsDefined(sample.Dimension) || !Enum.IsDefined(sample.Cohort) ||
                !Enum.IsDefined(sample.ReferenceOutcome) ||
                !CohortMatchesDimension(sample.Dimension, sample.Cohort) || double.IsNaN(sample.PronunciationScore) ||
                sample.PronunciationScore is < 0 or > 100)
                throw new ArgumentException("Fairness samples must use controlled labels and scores from 0 to 100.", nameof(samples));
        }

        var duplicate = samples.GroupBy(x => new { x.Dimension, x.ComparisonId, x.Cohort })
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
            throw new ArgumentException("Each comparison can contain only one sample per cohort and dimension.", nameof(samples));

        var unmatchedOutcome = samples.GroupBy(x => new { x.Dimension, x.ComparisonId })
            .FirstOrDefault(group => group.Select(x => x.ReferenceOutcome).Distinct().Count() > 1);
        if (unmatchedOutcome is not null)
            throw new ArgumentException("Paired cohorts must share the same controlled reference outcome.", nameof(samples));
    }

    private static bool CohortMatchesDimension(PronunciationFairnessDimension dimension,
        PronunciationFairnessCohort cohort) => dimension switch
        {
            PronunciationFairnessDimension.Pitch => cohort is PronunciationFairnessCohort.LowPitch or
                PronunciationFairnessCohort.HighPitch or PronunciationFairnessCohort.ChildPitch,
            PronunciationFairnessDimension.Device => cohort is PronunciationFairnessCohort.BluetoothSbc or
                PronunciationFairnessCohort.IntegratedDevice or PronunciationFairnessCohort.Opus64Kbps,
            _ => false
        };
}
