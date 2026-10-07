using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using Microsoft.CognitiveServices.Speech.PronunciationAssessment;
using Microsoft.Extensions.Configuration;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Models;

namespace WordSoul.Infrastructure.ExternalServices;

/// <summary>Opt-in live adapter. It never returns or persists the provider's raw payload.</summary>
public sealed class AzurePronunciationService : IPronunciationAssessmentProvider
{
    private readonly string _subscriptionKey;
    private readonly string _region;
    public string Name => "azure-speech";
    public string Version => "sdk-v1";
    public bool RequiresEgressGuard => true;

    public AzurePronunciationService(IConfiguration configuration)
    {
        _subscriptionKey = configuration["AzureSpeech:SubscriptionKey"] ?? "";
        _region = configuration["AzureSpeech:Region"] ?? "";
        if (string.IsNullOrWhiteSpace(_subscriptionKey) || string.IsNullOrWhiteSpace(_region))
            throw new InvalidOperationException("Live pronunciation requires rotated Azure Speech credentials via User Secrets or environment variables.");
    }

    public async Task<PronunciationAssessmentOutput> AssessAsync(ReadOnlyMemory<byte> audio, string contentType,
        string referenceText, string targetAccent, CancellationToken ct = default)
    {
        var pcm = PronunciationPcmAudio.Parse(audio.Span, contentType);
        var speechConfig = SpeechConfig.FromSubscription(_subscriptionKey, _region);
        speechConfig.SpeechRecognitionLanguage = targetAccent;
        speechConfig.OutputFormat = OutputFormat.Detailed;
        using var format = AudioStreamFormat.GetWaveFormatPCM(16000, 16, 1);
        using var push = AudioInputStream.CreatePushStream(format);
        push.Write(audio.Slice(pcm.DataOffset, pcm.DataLength).ToArray());
        push.Close();
        using var audioConfig = AudioConfig.FromStreamInput(push);
        using var recognizer = new SpeechRecognizer(speechConfig, audioConfig);
        var config = new PronunciationAssessmentConfig(referenceText, GradingSystem.HundredMark, Granularity.Phoneme, false);
        config.ApplyTo(recognizer);
        var result = await recognizer.RecognizeOnceAsync().WaitAsync(ct);
        if (result.Reason != ResultReason.RecognizedSpeech)
            throw new PronunciationUnavailableException($"Provider returned technical result {result.Reason}.");
        return AzurePronunciationResultMapper.Map(
            result.Properties.GetProperty(PropertyId.SpeechServiceResponse_JsonResult), referenceText);
    }
}
