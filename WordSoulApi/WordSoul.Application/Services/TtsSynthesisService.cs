using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Application.Services;

public static class TtsRequestIdentity
{
    public static string Compute(TtsSynthesisRequestDto request)
    {
        var canonical = string.Join('\n',
            TtsSynthesisContract.Version,
            NormalizeText(request.Text),
            (request.VoiceName ?? string.Empty).Trim(),
            request.Speed.ToString("0.00", CultureInfo.InvariantCulture),
            request.PitchPercent.ToString("0.00", CultureInfo.InvariantCulture),
            $"{TtsSynthesisContract.Format}:{TtsSynthesisContract.BitrateKbps}:{TtsSynthesisContract.SampleRateHz}:{TtsSynthesisContract.Channels}");
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    internal static string NormalizeText(string? text) => string.IsNullOrWhiteSpace(text)
        ? string.Empty
        : string.Join(' ', text.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}

public sealed class TtsSynthesisService(
    ITtsAudioProvider provider,
    ITtsAssetStore assetStore,
    ISpeechProviderGuard speechProviderGuard) : ITtsSynthesisService
{
    private readonly ISpeechProviderGuard _speechProviderGuard = speechProviderGuard;
    private static readonly HashSet<string> AllowedVoices =
        ["en-US-JennyNeural", "en-GB-SoniaNeural"];
    private static readonly SemaphoreSlim[] LockStripes =
        Enumerable.Range(0, 256).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    public async Task<TtsSynthesisResultDto> SynthesizeAsync(
        TtsSynthesisRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var validationFailure = Validate(request);
        if (validationFailure is not null)
            return Failure(request, TtsSynthesisContract.Rejected, validationFailure, false);

        var normalized = request with
        {
            Text = TtsRequestIdentity.NormalizeText(request.Text),
            VoiceName = request.VoiceName.Trim()
        };
        var requestChecksum = TtsRequestIdentity.Compute(normalized);
        var stripeIndex = (int)(Convert.ToUInt32(requestChecksum[..8], 16) % (uint)LockStripes.Length);
        var requestLock = LockStripes[stripeIndex];
        await requestLock.WaitAsync(cancellationToken);
        try
        {
            TtsStoredAsset? existing;
            try
            {
                existing = await assetStore.FindAsync(requestChecksum, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                return Failure(normalized, TtsSynthesisContract.Failed,
                    "TTS_ASSET_STORE_FAILED", true, requestChecksum);
            }
            if (existing is not null)
                return Success(normalized, requestChecksum, existing, true);

            TtsProviderAudio generated;
            var admitted = false;
            try
            {
                var admission = await _speechProviderGuard.TryAcquireAsync(
                    SpeechCapability.Tts, normalized.Text.Length, cancellationToken);
                if (!admission.Allowed)
                    return Failure(normalized, TtsSynthesisContract.Failed,
                        admission.FailureCode!, true, requestChecksum);
                admitted = true;
                generated = await provider.SynthesizeAsync(normalized, cancellationToken);
                if (!LooksLikeMp3(generated.AudioBytes))
                {
                    _speechProviderGuard.ReportFailure(SpeechCapability.Tts);
                    return Failure(normalized, TtsSynthesisContract.Failed,
                        "TTS_AUDIO_FORMAT_INVALID", false, requestChecksum);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                if (admitted)
                    _speechProviderGuard.ReportFailure(SpeechCapability.Tts);
                return Failure(normalized, TtsSynthesisContract.Failed, "TTS_SYNTHESIS_FAILED", true, requestChecksum);
            }

            if (!normalized.Text.Contains(' ') && generated.AudioBytes.Length > 250 * 1024)
            {
                _speechProviderGuard.ReportFailure(SpeechCapability.Tts);
                return Failure(normalized, TtsSynthesisContract.Failed, "TTS_WORD_AUDIO_TOO_LARGE", false, requestChecksum);
            }
            _speechProviderGuard.ReportSuccess(SpeechCapability.Tts);

            var audioChecksum = Convert.ToHexStringLower(SHA256.HashData(generated.AudioBytes));
            TtsStoredAsset stored;
            try
            {
                stored = await assetStore.StoreIfAbsentAsync(
                    requestChecksum, audioChecksum, generated.AudioBytes,
                    generated.ProviderCode, generated.ProviderVersion, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                return Failure(normalized, TtsSynthesisContract.Failed, "TTS_ASSET_STORE_FAILED", true, requestChecksum);
            }

            return Success(normalized, requestChecksum, stored, false);
        }
        finally
        {
            requestLock.Release();
        }
    }

    private static string? Validate(TtsSynthesisRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Text) || request.Text.Length > 500 ||
            request.Text.Any(character => char.IsControl(character) && !char.IsWhiteSpace(character)))
            return "TTS_TEXT_INVALID";
        if (!AllowedVoices.Contains(request.VoiceName?.Trim() ?? string.Empty))
            return "TTS_VOICE_NOT_ALLOWED";
        if (request.Speed is < 0.5m or > 2.0m)
            return "TTS_SPEED_INVALID";
        if (request.PitchPercent is < -50m or > 50m)
            return "TTS_PITCH_INVALID";
        return null;
    }

    private static bool LooksLikeMp3(byte[] audio) =>
        audio.Length >= 3 &&
        ((audio[0] == (byte)'I' && audio[1] == (byte)'D' && audio[2] == (byte)'3') ||
         (audio[0] == 0xFF && (audio[1] & 0xE0) == 0xE0));

    private static TtsSynthesisResultDto Success(
        TtsSynthesisRequestDto request,
        string requestChecksum,
        TtsStoredAsset asset,
        bool deduplicated) => new()
    {
        Status = TtsSynthesisContract.Succeeded,
        AssetUrl = asset.AssetUrl,
        RequestChecksum = requestChecksum,
        AudioChecksum = asset.AudioChecksum,
        ProviderCode = asset.ProviderCode,
        ProviderVersion = asset.ProviderVersion,
        VoiceName = request.VoiceName,
        Speed = request.Speed,
        PitchPercent = request.PitchPercent,
        IsDeduplicated = deduplicated
    };

    private static TtsSynthesisResultDto Failure(
        TtsSynthesisRequestDto request,
        string status,
        string failureCode,
        bool retryable,
        string requestChecksum = "") => new()
    {
        Status = status,
        RequestChecksum = requestChecksum,
        VoiceName = request.VoiceName?.Trim() ?? string.Empty,
        Speed = request.Speed,
        PitchPercent = request.PitchPercent,
        FailureCode = failureCode,
        Retryable = retryable
    };
}
