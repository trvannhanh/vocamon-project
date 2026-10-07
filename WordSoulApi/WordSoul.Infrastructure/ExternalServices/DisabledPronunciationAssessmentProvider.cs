using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.ExternalServices;

public sealed class DisabledPronunciationAssessmentProvider : IPronunciationAssessmentProvider
{
    public string Name => "disabled";
    public string Version => "1";
    public bool RequiresEgressGuard => false;

    public Task<PronunciationAssessmentOutput> AssessAsync(ReadOnlyMemory<byte> audio, string contentType,
        string referenceText, string targetAccent, CancellationToken ct = default) =>
        throw new PronunciationUnavailableException("Pronunciation assessment is disabled.");
}
