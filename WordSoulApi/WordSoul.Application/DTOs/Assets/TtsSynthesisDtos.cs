namespace WordSoul.Application.DTOs.Assets;

public static class TtsSynthesisContract
{
    public const string Version = "M12-TTS-INTEGRATION-CONTRACT-1.1";
    public const string Succeeded = "SUCCEEDED";
    public const string Failed = "FAILED";
    public const string Rejected = "REJECTED";
    public const string Disabled = "DISABLED";
    public const string ContentType = "audio/mpeg";
    public const string Format = "MP3";
    public const int BitrateKbps = 48;
    public const int SampleRateHz = 24_000;
    public const int Channels = 1;
}

public sealed record TtsSynthesisRequestDto(
    string Text,
    string VoiceName = "en-US-JennyNeural",
    decimal Speed = 1.0m,
    decimal PitchPercent = 0m);

public sealed class TtsSynthesisResultDto
{
    public string ContractVersion { get; init; } = TtsSynthesisContract.Version;
    public string Status { get; init; } = TtsSynthesisContract.Failed;
    public string? AssetUrl { get; init; }
    public string RequestChecksum { get; init; } = string.Empty;
    public string? AudioChecksum { get; init; }
    public string ContentType { get; init; } = TtsSynthesisContract.ContentType;
    public string Format { get; init; } = TtsSynthesisContract.Format;
    public int BitrateKbps { get; init; } = TtsSynthesisContract.BitrateKbps;
    public int SampleRateHz { get; init; } = TtsSynthesisContract.SampleRateHz;
    public int Channels { get; init; } = TtsSynthesisContract.Channels;
    public string ProviderCode { get; init; } = string.Empty;
    public string ProviderVersion { get; init; } = string.Empty;
    public string VoiceName { get; init; } = string.Empty;
    public decimal Speed { get; init; }
    public decimal PitchPercent { get; init; }
    public bool IsDeduplicated { get; init; }
    public string? FailureCode { get; init; }
    public bool Retryable { get; init; }
}

public sealed record TtsProviderAudio(
    byte[] AudioBytes,
    string ProviderCode,
    string ProviderVersion);

public sealed record TtsStoredAsset(
    string AssetUrl,
    string AudioChecksum,
    string ProviderCode,
    string ProviderVersion);
