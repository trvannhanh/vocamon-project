using System.Globalization;
using System.Security;
using Microsoft.CognitiveServices.Speech;
using Microsoft.Extensions.Configuration;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.ExternalServices;

public sealed class AzureTtsAudioProvider : ITtsAudioProvider
{
    private readonly string _subscriptionKey;
    private readonly string _region;

    public AzureTtsAudioProvider(IConfiguration configuration)
    {
        _subscriptionKey = configuration["AzureSpeech:SubscriptionKey"]
            ?? throw new InvalidOperationException("AzureSpeech:SubscriptionKey is not configured.");
        _region = configuration["AzureSpeech:Region"]
            ?? throw new InvalidOperationException("AzureSpeech:Region is not configured.");
        if (string.IsNullOrWhiteSpace(_subscriptionKey) || string.IsNullOrWhiteSpace(_region))
            throw new InvalidOperationException("Azure Speech credentials are not configured.");
    }

    public async Task<TtsProviderAudio> SynthesizeAsync(
        TtsSynthesisRequestDto request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var config = SpeechConfig.FromSubscription(_subscriptionKey, _region);
        config.SpeechSynthesisVoiceName = request.VoiceName;
        config.SetSpeechSynthesisOutputFormat(SpeechSynthesisOutputFormat.Audio24Khz48KBitRateMonoMp3);

        using var synthesizer = new SpeechSynthesizer(config, null);
        using var registration = cancellationToken.Register(() => synthesizer.StopSpeakingAsync());
        using var result = await synthesizer.SpeakSsmlAsync(BuildSsml(request));
        if (result.Reason != ResultReason.SynthesizingAudioCompleted || result.AudioData.Length == 0)
            throw new HttpRequestException($"Azure TTS failed with reason {result.Reason}.");

        return new TtsProviderAudio(
            result.AudioData,
            "AZURE_SPEECH",
            typeof(SpeechSynthesizer).Assembly.GetName().Version?.ToString() ?? "unknown");
    }

    private static string BuildSsml(TtsSynthesisRequestDto request)
    {
        var locale = request.VoiceName.StartsWith("en-GB-", StringComparison.Ordinal)
            ? "en-GB"
            : "en-US";
        var ratePercent = (request.Speed - 1m) * 100m;
        var rate = ratePercent.ToString("+0.##;-0.##;0", CultureInfo.InvariantCulture) + "%";
        var pitch = request.PitchPercent.ToString("+0.##;-0.##;0", CultureInfo.InvariantCulture) + "%";
        var text = SecurityElement.Escape(request.Text) ?? string.Empty;
        return $"<speak version='1.0' xml:lang='{locale}'><voice name='{request.VoiceName}'><prosody rate='{rate}' pitch='{pitch}'>{text}</prosody></voice></speak>";
    }
}
