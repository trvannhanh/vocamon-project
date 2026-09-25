namespace WordSoul.Application.Interfaces.Services;

public interface IPronunciationAssessmentProvider
{
    string Name { get; }
    string Version { get; }
    bool RequiresEgressGuard { get; }
    Task<PronunciationAssessmentOutput> AssessAsync(ReadOnlyMemory<byte> audio, string contentType,
        string referenceText, string targetAccent, CancellationToken ct = default);
}

public sealed class PronunciationAssessmentOutput
{
    public double AccuracyScore { get; init; }
    public double FluencyScore { get; init; }
    public double CompletenessScore { get; init; }
    public double PronunciationScore { get; init; }
    public double Confidence { get; init; } = 1;
    public IReadOnlyList<string> QualityFlags { get; init; } = [];
    public IReadOnlyList<PhonemeAssessmentDetail> Phonemes { get; init; } = [];
}

public sealed class PhonemeAssessmentDetail
{
    public required string Phoneme { get; init; }
    public double AccuracyScore { get; init; }
    public int? CharStartIndex { get; init; }
    public int? CharLength { get; init; }
}
