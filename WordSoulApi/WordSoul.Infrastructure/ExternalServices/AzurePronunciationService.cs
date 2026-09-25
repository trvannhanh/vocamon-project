using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using Microsoft.CognitiveServices.Speech.PronunciationAssessment;
using Microsoft.Extensions.Configuration;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;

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
        if (contentType != "audio/wav" && contentType != "audio/x-wav")
            throw new PronunciationUnavailableException("The live adapter currently accepts validated WAV audio only.");

        var speechConfig = SpeechConfig.FromSubscription(_subscriptionKey, _region);
        speechConfig.SpeechRecognitionLanguage = targetAccent;
        using var push = AudioInputStream.CreatePushStream();
        push.Write(audio.ToArray());
        push.Close();
        using var audioConfig = AudioConfig.FromStreamInput(push);
        using var recognizer = new SpeechRecognizer(speechConfig, audioConfig);
        var config = new PronunciationAssessmentConfig(referenceText, GradingSystem.HundredMark, Granularity.Phoneme, false);
        config.ApplyTo(recognizer);
        var result = await recognizer.RecognizeOnceAsync().WaitAsync(ct);
        if (result.Reason != ResultReason.RecognizedSpeech)
            throw new PronunciationUnavailableException($"Provider returned technical result {result.Reason}.");
        var score = PronunciationAssessmentResult.FromResult(result);
        return new PronunciationAssessmentOutput
        {
            AccuracyScore = score.AccuracyScore, FluencyScore = score.FluencyScore,
            CompletenessScore = score.CompletenessScore, PronunciationScore = score.PronunciationScore,
            Confidence = 1
        };
    }
}
