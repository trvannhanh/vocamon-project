using WordSoul.Application.DTOs.Assets;

namespace WordSoul.Application.Interfaces.Services;

public interface ITtsSynthesisService
{
    Task<TtsSynthesisResultDto> SynthesizeAsync(
        TtsSynthesisRequestDto request,
        CancellationToken cancellationToken = default);
}

public interface ITtsAudioProvider
{
    Task<TtsProviderAudio> SynthesizeAsync(
        TtsSynthesisRequestDto request,
        CancellationToken cancellationToken = default);
}

public interface ITtsAssetStore
{
    Task<TtsStoredAsset?> FindAsync(
        string requestChecksum,
        CancellationToken cancellationToken = default);

    Task<TtsStoredAsset> StoreIfAbsentAsync(
        string requestChecksum,
        string audioChecksum,
        byte[] audioBytes,
        string providerCode,
        string providerVersion,
        CancellationToken cancellationToken = default);
}
