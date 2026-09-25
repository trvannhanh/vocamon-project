using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.ExternalServices;

public sealed class FakePronunciationAssessmentProvider : IPronunciationAssessmentProvider
{
    public string Name => "fake";
    public string Version => "1.0";
    public bool RequiresEgressGuard => false;

    public Task<PronunciationAssessmentOutput> AssessAsync(ReadOnlyMemory<byte> audio, string contentType,
        string referenceText, string targetAccent, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var score = 82d + (audio.Length + referenceText.Length + targetAccent.Length) % 12;
        return Task.FromResult(new PronunciationAssessmentOutput
        {
            AccuracyScore = score, FluencyScore = score - 2, CompletenessScore = 100,
            PronunciationScore = score, Confidence = .95, QualityFlags = ["fixture"],
            Phonemes = referenceText.Take(4).Select((c, index) => new PhonemeAssessmentDetail
                { Phoneme = c.ToString().ToLowerInvariant(), AccuracyScore = score,
                    CharStartIndex = index, CharLength = 1 }).ToArray()
        });
    }
}
