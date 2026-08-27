namespace WordSoul.Application.Services;

public static class PronunciationWaveformPeaks
{
    public const string AlgorithmVersion = "M05-WAVEFORM-PEAKS-PCM-1.0";
    public const int PeakCount = 50;

    public static IReadOnlyList<int> Calculate(IReadOnlyList<float> decodedSamples)
    {
        ArgumentNullException.ThrowIfNull(decodedSamples);
        if (decodedSamples.Count == 0)
            throw new ArgumentException("Decoded audio must contain at least one sample.", nameof(decodedSamples));

        var rawPeaks = new double[PeakCount];
        for (var bucket = 0; bucket < PeakCount; bucket++)
        {
            var start = (int)((long)bucket * decodedSamples.Count / PeakCount);
            var end = (int)((long)(bucket + 1) * decodedSamples.Count / PeakCount);
            if (end <= start)
                end = Math.Min(start + 1, decodedSamples.Count);

            for (var index = start; index < end; index++)
                rawPeaks[bucket] = Math.Max(rawPeaks[bucket], Math.Abs((double)decodedSamples[index]));
        }

        var maximum = rawPeaks.Max();
        if (maximum <= double.Epsilon)
            return Enumerable.Repeat(0, PeakCount).ToArray();

        return rawPeaks
            .Select(value => (int)Math.Round(value / maximum * 100d, MidpointRounding.AwayFromZero))
            .ToArray();
    }
}
