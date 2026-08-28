using System.Diagnostics.Metrics;
using FluentAssertions;
using WordSoul.Application.Services;

namespace WordSoul.Tests.Services;

public sealed class PronunciationOperationalMetricsTests
{
    [Fact]
    public void Emits_low_cardinality_provider_usage_latency_and_attempt_outcome()
    {
        var measurements = new List<Measurement>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, currentListener) =>
        {
            if (instrument.Meter.Name == PronunciationOperationalMetrics.MeterName)
                currentListener.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) =>
            measurements.Add(new Measurement(instrument.Name, value, Tags(tags))));
        listener.SetMeasurementEventCallback<double>((instrument, value, tags, _) =>
            measurements.Add(new Measurement(instrument.Name, value, Tags(tags))));
        listener.Start();

        using var metrics = new PronunciationOperationalMetrics();
        metrics.RecordProviderCall("fake", "1.0", 125, 1.25, "response");
        metrics.RecordAttemptOutcome("fake", "1.0", "pronunciation-score-v1",
            "completed", "valid");

        measurements.Should().Contain(x =>
            x.Name == "wordsoul.pronunciation.provider.calls" && x.Value == 1 &&
            x.Tags["outcome"] == "response");
        measurements.Should().Contain(x =>
            x.Name == "wordsoul.pronunciation.provider.duration" && x.Value == 125);
        measurements.Should().Contain(x =>
            x.Name == "wordsoul.pronunciation.provider.audio" && x.Value == 1.25);
        measurements.Should().Contain(x =>
            x.Name == "wordsoul.pronunciation.attempts" && x.Value == 1 &&
            x.Tags["cause.class"] == "valid" &&
            x.Tags["policy.version"] == "pronunciation-score-v1");
        measurements.SelectMany(x => x.Tags.Keys).Should().NotContain(
            ["user.id", "audio.attempt.id", "vocabulary.id", "reference.text"]);
    }

    private static Dictionary<string, string> Tags(ReadOnlySpan<KeyValuePair<string, object?>> tags) =>
        tags.ToArray().ToDictionary(x => x.Key, x => x.Value?.ToString() ?? "");

    private sealed record Measurement(string Name, double Value, Dictionary<string, string> Tags);
}
