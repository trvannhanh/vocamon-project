using System.Globalization;

namespace WordSoul.Application.Learning.QuestionFlow;

internal sealed record SpeakingScoreSnapshot(
    double PronunciationScore,
    double AccuracyScore,
    double FluencyScore,
    double CompletenessScore)
{
    public string Format() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"speaking:p={PronunciationScore:0.#};a={AccuracyScore:0.#};f={FluencyScore:0.#};c={CompletenessScore:0.#}");

    public static SpeakingScoreSnapshot? TryParse(string? answer)
    {
        if (string.IsNullOrWhiteSpace(answer) ||
            !answer.StartsWith("speaking:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        double? p = null, a = null, f = null, c = null;
        foreach (var part in answer["speaking:".Length..].Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=', 2);
            if (kv.Length != 2 ||
                !double.TryParse(kv[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
            {
                continue;
            }

            switch (kv[0])
            {
                case "p": p = parsed; break;
                case "a": a = parsed; break;
                case "f": f = parsed; break;
                case "c": c = parsed; break;
            }
        }

        return p.HasValue && a.HasValue && f.HasValue && c.HasValue
            ? new SpeakingScoreSnapshot(p.Value, a.Value, f.Value, c.Value)
            : null;
    }
}
