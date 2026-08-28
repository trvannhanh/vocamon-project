using System.Diagnostics;
using System.Diagnostics.Metrics;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Application.Services;

public sealed class PronunciationOperationalMetrics : IPronunciationOperationalMetrics, IDisposable
{
    public const string MeterName = "WordSoul.Pronunciation";
    public const string MeterVersion = "1.0";

    private readonly Meter _meter = new(MeterName, MeterVersion);
    private readonly Counter<long> _providerCalls;
    private readonly Histogram<double> _providerLatency;
    private readonly Counter<double> _submittedAudioSeconds;
    private readonly Counter<long> _attemptOutcomes;

    public PronunciationOperationalMetrics()
    {
        _providerCalls = _meter.CreateCounter<long>(
            "wordsoul.pronunciation.provider.calls", unit: "{call}");
        _providerLatency = _meter.CreateHistogram<double>(
            "wordsoul.pronunciation.provider.duration", unit: "ms");
        _submittedAudioSeconds = _meter.CreateCounter<double>(
            "wordsoul.pronunciation.provider.audio", unit: "s");
        _attemptOutcomes = _meter.CreateCounter<long>(
            "wordsoul.pronunciation.attempts", unit: "{attempt}");
    }

    public void RecordProviderCall(string provider, string providerVersion, double elapsedMilliseconds,
        double submittedAudioSeconds, string outcome)
    {
        var tags = Tags(provider, providerVersion, outcome);
        _providerCalls.Add(1, tags);
        _providerLatency.Record(Math.Max(0, elapsedMilliseconds), tags);
        _submittedAudioSeconds.Add(Math.Max(0, submittedAudioSeconds), tags);
    }

    public void RecordAttemptOutcome(string provider, string providerVersion, string policyVersion,
        string outcome, string causeClass)
    {
        _attemptOutcomes.Add(1,
            new KeyValuePair<string, object?>("provider", Normalize(provider)),
            new KeyValuePair<string, object?>("provider.version", Normalize(providerVersion)),
            new KeyValuePair<string, object?>("policy.version", Normalize(policyVersion)),
            new KeyValuePair<string, object?>("outcome", Normalize(outcome)),
            new KeyValuePair<string, object?>("cause.class", Normalize(causeClass)));
    }

    public void Dispose() => _meter.Dispose();

    private static TagList Tags(string provider, string providerVersion, string outcome) => new()
    {
        { "provider", Normalize(provider) },
        { "provider.version", Normalize(providerVersion) },
        { "outcome", Normalize(outcome) }
    };

    private static string Normalize(string value) =>
        string.IsNullOrWhiteSpace(value) ? "unknown" : value.Trim().ToLowerInvariant();
}
