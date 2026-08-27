using FluentAssertions;
using WordSoul.Infrastructure.Audio;

namespace WordSoul.Tests.Services;

public sealed class AudioModelWaveformExtractorTests
{
    [Fact]
    public void Wave_extractor_returns_duration_and_fifty_peaks()
    {
        using var stream = BuildPcm16Wave(sampleRate: 16_000, durationMs: 500);

        var result = AudioModelWaveformExtractor.FromWave(stream);

        result.DurationMs.Should().Be(500);
        result.WaveformPeaks.Should().HaveCount(50).And.OnlyContain(peak => peak >= 0 && peak <= 100);
        result.WaveformPeaks.Should().Contain(100);
    }

    private static MemoryStream BuildPcm16Wave(int sampleRate, int durationMs)
    {
        var sampleCount = sampleRate * durationMs / 1000;
        var dataLength = sampleCount * sizeof(short);
        var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write("RIFF"u8);
            writer.Write(36 + dataLength);
            writer.Write("WAVE"u8);
            writer.Write("fmt "u8);
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(sampleRate);
            writer.Write(sampleRate * sizeof(short));
            writer.Write((short)sizeof(short));
            writer.Write((short)16);
            writer.Write("data"u8);
            writer.Write(dataLength);
            for (var index = 0; index < sampleCount; index++)
                writer.Write((short)(Math.Sin(index * 2d * Math.PI * 440d / sampleRate) * short.MaxValue));
        }
        stream.Position = 0;
        return stream;
    }
}
