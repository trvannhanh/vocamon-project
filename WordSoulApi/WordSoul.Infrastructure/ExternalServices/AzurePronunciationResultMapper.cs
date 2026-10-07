using System.Text.Json;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.ExternalServices;

/// <summary>Extract only normalized scores/phonemes; raw response remains transient.</summary>
public static class AzurePronunciationResultMapper
{
    public static PronunciationAssessmentOutput Map(string json, string referenceText)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var best = document.RootElement.GetProperty("NBest")[0];
            var confidence = best.GetProperty("Confidence").GetDouble();
            if (!double.IsFinite(confidence) || confidence < 0 || confidence > 1) throw Malformed();
            var lexical = best.GetProperty("Lexical").GetString();
            if (string.IsNullOrWhiteSpace(lexical)) throw Malformed();
            var scores = best.GetProperty("PronunciationAssessment");
            var phonemes = new List<PhonemeAssessmentDetail>();
            foreach (var word in best.GetProperty("Words").EnumerateArray())
            {
                if (!word.TryGetProperty("Phonemes", out var wordPhonemes)) continue;
                foreach (var phoneme in wordPhonemes.EnumerateArray())
                {
                    var symbol = phoneme.GetProperty("Phoneme").GetString();
                    if (string.IsNullOrWhiteSpace(symbol)) throw Malformed();
                    phonemes.Add(new()
                    {
                        Phoneme = symbol,
                        AccuracyScore = Score(phoneme.GetProperty("PronunciationAssessment"), "AccuracyScore")
                    });
                }
            }
            return new()
            {
                AccuracyScore = Score(scores, "AccuracyScore"), FluencyScore = Score(scores, "FluencyScore"),
                CompletenessScore = Score(scores, "CompletenessScore"), PronunciationScore = Score(scores, "PronScore"),
                Confidence = confidence, Phonemes = phonemes,
                QualityFlags = Normalize(lexical) == Normalize(referenceText) ? [] : ["RECOGNIZED_TEXT_MISMATCH"]
            };
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or
            ArgumentOutOfRangeException or IndexOutOfRangeException or FormatException)
        {
            throw Malformed();
        }
    }

    private static string Normalize(string text) => string.Join(' ', text.ToLowerInvariant()
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        .Select(word => new string(word.Where(c => char.IsLetterOrDigit(c) || c == '\'').ToArray()))
        .Where(word => word.Length > 0));

    private static double Score(JsonElement element, string key)
    {
        var value = element.GetProperty(key).GetDouble();
        if (!double.IsFinite(value) || value < 0 || value > 100) throw Malformed();
        return value;
    }
    private static PronunciationUnavailableException Malformed() => new("Provider result is malformed.");
}
