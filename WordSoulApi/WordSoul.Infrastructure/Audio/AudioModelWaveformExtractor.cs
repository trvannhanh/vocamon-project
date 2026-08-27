using NAudio.Wave;
using WordSoul.Application.Services;

namespace WordSoul.Infrastructure.Audio;

public static class AudioModelWaveformExtractor
{
    public static AudioModelWaveformMetadata FromMp3(Stream stream) =>
        Extract(new Mp3FileReader(stream));

    public static AudioModelWaveformMetadata FromWave(Stream stream) =>
        Extract(new WaveFileReader(stream));

    private static AudioModelWaveformMetadata Extract(WaveStream reader)
    {
        using (reader)
        {
            var provider = reader.ToSampleProvider();
            var buffer = new float[Math.Max(provider.WaveFormat.SampleRate * provider.WaveFormat.Channels, 4096)];
            var decodedSamples = new List<float>();
            int read;
            while ((read = provider.Read(buffer, 0, buffer.Length)) > 0)
                decodedSamples.AddRange(buffer.AsSpan(0, read).ToArray());

            return new AudioModelWaveformMetadata(
                checked((int)Math.Round(reader.TotalTime.TotalMilliseconds, MidpointRounding.AwayFromZero)),
                PronunciationWaveformPeaks.Calculate(decodedSamples));
        }
    }
}

public sealed record AudioModelWaveformMetadata(int DurationMs, IReadOnlyList<int> WaveformPeaks);
