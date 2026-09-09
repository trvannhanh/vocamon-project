using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Application.Services;

public sealed class DisabledTtsSynthesisService : ITtsSynthesisService
{
    public Task<TtsSynthesisResultDto> SynthesizeAsync(
        TtsSynthesisRequestDto request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new TtsSynthesisResultDto
        {
            Status = TtsSynthesisContract.Disabled,
            RequestChecksum = string.IsNullOrWhiteSpace(request.Text)
                ? string.Empty
                : TtsRequestIdentity.Compute(request),
            ProviderCode = "DISABLED_LOCAL",
            ProviderVersion = "none",
            VoiceName = request.VoiceName,
            Speed = request.Speed,
            PitchPercent = request.PitchPercent,
            FailureCode = "TTS_LIVE_DISABLED",
            Retryable = false
        });
    }
}
