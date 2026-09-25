using FluentAssertions;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Services;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M12CrossFunctional")]
public sealed class TtsSynthesisServiceTests
{
    private static readonly byte[] Mp3Fixture = [(byte)'I', (byte)'D', (byte)'3', 4, 0, 0, 0, 0, 0, 0];

    [Fact]
    public async Task ValidRequestReturnsVersionedFormatChecksumVoiceAndProviderMetadata()
    {
        var provider = new FakeProvider(Mp3Fixture);
        var store = new MemoryStore();
        var service = new TtsSynthesisService(provider, store, new NoOpSpeechProviderGuard());

        var result = await service.SynthesizeAsync(
            new TtsSynthesisRequestDto("eloquent", "en-US-JennyNeural"));

        result.Status.Should().Be(TtsSynthesisContract.Succeeded);
        result.ContractVersion.Should().Be(TtsSynthesisContract.Version);
        result.AssetUrl.Should().EndWith(".mp3");
        result.RequestChecksum.Should().MatchRegex("^[a-f0-9]{64}$");
        result.AudioChecksum.Should().MatchRegex("^[a-f0-9]{64}$");
        result.Format.Should().Be("MP3");
        result.ContentType.Should().Be("audio/mpeg");
        result.BitrateKbps.Should().Be(48);
        result.SampleRateHz.Should().Be(24_000);
        result.Channels.Should().Be(1);
        result.ProviderCode.Should().Be("FAKE_TTS");
        result.ProviderVersion.Should().Be("fixture-v1");
        result.VoiceName.Should().Be("en-US-JennyNeural");
        result.IsDeduplicated.Should().BeFalse();
    }

    [Fact]
    public async Task SameNormalizedRequestReturnsExistingAssetWithoutSecondProviderCall()
    {
        var provider = new FakeProvider(Mp3Fixture);
        var store = new MemoryStore();
        var service = new TtsSynthesisService(provider, store, new NoOpSpeechProviderGuard());

        var first = await service.SynthesizeAsync(new TtsSynthesisRequestDto("  eloquent  "));
        var second = await service.SynthesizeAsync(new TtsSynthesisRequestDto("eloquent"));

        provider.CallCount.Should().Be(1);
        store.StoreCount.Should().Be(1);
        second.AssetUrl.Should().Be(first.AssetUrl);
        second.RequestChecksum.Should().Be(first.RequestChecksum);
        second.AudioChecksum.Should().Be(first.AudioChecksum);
        second.ProviderCode.Should().Be(first.ProviderCode);
        second.ProviderVersion.Should().Be(first.ProviderVersion);
        second.IsDeduplicated.Should().BeTrue();
    }

    [Fact]
    public async Task Existing_asset_remains_available_when_provider_budget_is_exhausted()
    {
        var provider = new FakeProvider(Mp3Fixture);
        var store = new MemoryStore();
        var guard = new FakeGuard();
        var service = new TtsSynthesisService(provider, store, guard);
        var first = await service.SynthesizeAsync(new TtsSynthesisRequestDto("eloquent"));
        guard.FailureCode = "SPEECH_MONTHLY_BUDGET_EXHAUSTED";

        var cached = await service.SynthesizeAsync(new TtsSynthesisRequestDto("eloquent"));

        first.Status.Should().Be(TtsSynthesisContract.Succeeded);
        cached.Status.Should().Be(TtsSynthesisContract.Succeeded);
        cached.IsDeduplicated.Should().BeTrue();
        provider.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task Cache_miss_is_retryable_without_provider_call_when_budget_is_exhausted()
    {
        var provider = new FakeProvider(Mp3Fixture);
        var guard = new FakeGuard { FailureCode = "SPEECH_MONTHLY_BUDGET_EXHAUSTED" };
        var service = new TtsSynthesisService(provider, new MemoryStore(), guard);

        var result = await service.SynthesizeAsync(new TtsSynthesisRequestDto("eloquent"));

        result.Status.Should().Be(TtsSynthesisContract.Failed);
        result.FailureCode.Should().Be("SPEECH_MONTHLY_BUDGET_EXHAUSTED");
        result.Retryable.Should().BeTrue();
        provider.CallCount.Should().Be(0);
    }

    [Fact]
    public async Task ConcurrentDuplicateRequestsCreateOneProviderOutputAndOneAsset()
    {
        var provider = new FakeProvider(Mp3Fixture, TimeSpan.FromMilliseconds(20));
        var store = new MemoryStore();
        var service = new TtsSynthesisService(provider, store, new NoOpSpeechProviderGuard());

        var results = await Task.WhenAll(
            service.SynthesizeAsync(new TtsSynthesisRequestDto("eloquent")),
            service.SynthesizeAsync(new TtsSynthesisRequestDto("eloquent")));

        provider.CallCount.Should().Be(1);
        store.StoreCount.Should().Be(1);
        results.Select(result => result.AssetUrl).Distinct().Should().ContainSingle();
    }

    [Theory]
    [InlineData("", "en-US-JennyNeural", 1.0, 0, "TTS_TEXT_INVALID")]
    [InlineData("eloquent", "unapproved-voice", 1.0, 0, "TTS_VOICE_NOT_ALLOWED")]
    [InlineData("eloquent", "en-US-JennyNeural", 2.1, 0, "TTS_SPEED_INVALID")]
    [InlineData("eloquent", "en-US-JennyNeural", 1.0, 51, "TTS_PITCH_INVALID")]
    public async Task InvalidInputIsRejectedBeforeProvider(
        string text,
        string voice,
        double speed,
        double pitch,
        string failureCode)
    {
        var provider = new FakeProvider(Mp3Fixture);
        var store = new MemoryStore();
        var service = new TtsSynthesisService(provider, store, new NoOpSpeechProviderGuard());

        var result = await service.SynthesizeAsync(
            new TtsSynthesisRequestDto(text, voice, (decimal)speed, (decimal)pitch));

        result.Status.Should().Be(TtsSynthesisContract.Rejected);
        result.FailureCode.Should().Be(failureCode);
        result.Retryable.Should().BeFalse();
        provider.CallCount.Should().Be(0);
        store.StoreCount.Should().Be(0);
    }

    [Fact]
    public async Task ProviderFailureIsTechnicalFailureAndDoesNotCreateAsset()
    {
        var provider = new FakeProvider(new HttpRequestException("provider unavailable"));
        var store = new MemoryStore();
        var service = new TtsSynthesisService(provider, store, new NoOpSpeechProviderGuard());

        var result = await service.SynthesizeAsync(new TtsSynthesisRequestDto("eloquent"));

        result.Status.Should().Be(TtsSynthesisContract.Failed);
        result.FailureCode.Should().Be("TTS_SYNTHESIS_FAILED");
        result.Retryable.Should().BeTrue();
        result.AssetUrl.Should().BeNull();
        store.StoreCount.Should().Be(0);
    }

    [Fact]
    public async Task InvalidOrOversizedWordAudioIsNeverStored()
    {
        var invalidStore = new MemoryStore();
        var invalid = await new TtsSynthesisService(
                new FakeProvider([1, 2, 3, 4]), invalidStore, new NoOpSpeechProviderGuard())
            .SynthesizeAsync(new TtsSynthesisRequestDto("eloquent"));
        var oversizedBytes = new byte[250 * 1024 + 1];
        oversizedBytes[0] = (byte)'I';
        oversizedBytes[1] = (byte)'D';
        oversizedBytes[2] = (byte)'3';
        var oversizedStore = new MemoryStore();
        var oversized = await new TtsSynthesisService(
                new FakeProvider(oversizedBytes), oversizedStore, new NoOpSpeechProviderGuard())
            .SynthesizeAsync(new TtsSynthesisRequestDto("eloquent"));

        invalid.FailureCode.Should().Be("TTS_AUDIO_FORMAT_INVALID");
        oversized.FailureCode.Should().Be("TTS_WORD_AUDIO_TOO_LARGE");
        invalidStore.StoreCount.Should().Be(0);
        oversizedStore.StoreCount.Should().Be(0);
    }

    [Fact]
    public async Task AssetStoreFailureIsReturnedAsTechnicalFailure()
    {
        var service = new TtsSynthesisService(
            new FakeProvider(Mp3Fixture),
            new ThrowingStore(),
            new NoOpSpeechProviderGuard());

        var result = await service.SynthesizeAsync(new TtsSynthesisRequestDto("eloquent"));

        result.Status.Should().Be(TtsSynthesisContract.Failed);
        result.FailureCode.Should().Be("TTS_ASSET_STORE_FAILED");
        result.Retryable.Should().BeTrue();
    }

    [Fact]
    public async Task DisabledServiceHasNoAssetAndRetainsSafeContractMetadata()
    {
        var result = await new DisabledTtsSynthesisService()
            .SynthesizeAsync(new TtsSynthesisRequestDto("eloquent"));

        result.Status.Should().Be(TtsSynthesisContract.Disabled);
        result.ProviderCode.Should().Be("DISABLED_LOCAL");
        result.FailureCode.Should().Be("TTS_LIVE_DISABLED");
        result.RequestChecksum.Should().MatchRegex("^[a-f0-9]{64}$");
        result.AssetUrl.Should().BeNull();
    }

    private sealed class FakeProvider : ITtsAudioProvider
    {
        private readonly byte[]? _audio;
        private readonly Exception? _exception;
        private readonly TimeSpan _delay;

        public FakeProvider(byte[] audio, TimeSpan delay = default)
        {
            _audio = audio;
            _delay = delay;
        }

        public FakeProvider(Exception exception) => _exception = exception;

        public int CallCount { get; private set; }

        public async Task<TtsProviderAudio> SynthesizeAsync(
            TtsSynthesisRequestDto request,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            if (_delay > TimeSpan.Zero)
                await Task.Delay(_delay, cancellationToken);
            if (_exception is not null)
                throw _exception;
            return new TtsProviderAudio(_audio!, "FAKE_TTS", "fixture-v1");
        }
    }

    private sealed class FakeGuard : ISpeechProviderGuard
    {
        public string? FailureCode { get; set; }

        public Task<SpeechAdmission> TryAcquireAsync(SpeechCapability capability, long billableUnits,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(FailureCode is null
                ? new SpeechAdmission(true)
                : new SpeechAdmission(false, FailureCode));

        public void ReportSuccess(SpeechCapability capability) { }
        public void ReportFailure(SpeechCapability capability) { }
    }

    private sealed class MemoryStore : ITtsAssetStore
    {
        private readonly Dictionary<string, TtsStoredAsset> _assets = [];
        public int StoreCount { get; private set; }

        public Task<TtsStoredAsset?> FindAsync(
            string requestChecksum,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_assets.GetValueOrDefault(requestChecksum));

        public Task<TtsStoredAsset> StoreIfAbsentAsync(
            string requestChecksum,
            string audioChecksum,
            byte[] audioBytes,
            string providerCode,
            string providerVersion,
            CancellationToken cancellationToken = default)
        {
            if (_assets.TryGetValue(requestChecksum, out var existing))
                return Task.FromResult(existing);
            StoreCount++;
            var asset = new TtsStoredAsset(
                $"https://assets.test/tts/{requestChecksum}.mp3",
                audioChecksum,
                providerCode,
                providerVersion);
            _assets.Add(requestChecksum, asset);
            return Task.FromResult(asset);
        }
    }

    private sealed class ThrowingStore : ITtsAssetStore
    {
        public Task<TtsStoredAsset?> FindAsync(
            string requestChecksum,
            CancellationToken cancellationToken = default) =>
            throw new HttpRequestException("asset store unavailable");

        public Task<TtsStoredAsset> StoreIfAbsentAsync(
            string requestChecksum,
            string audioChecksum,
            byte[] audioBytes,
            string providerCode,
            string providerVersion,
            CancellationToken cancellationToken = default) =>
            throw new HttpRequestException("asset store unavailable");
    }
}
