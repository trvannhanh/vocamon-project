using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services;

public static class PronunciationPriorityCalculator
{
    public const string Version = "M05-PRACTICE-PRIORITY-POLICY-1.1";
    public static readonly TimeSpan Cooldown = TimeSpan.FromHours(12);

    private static readonly string[] HardPhonemes = ["θ", "ð", "ʃ", "dʒ", "ts", "kst"];

    public static PronunciationPriorityDecision Calculate(
        double? averagePronunciationScore,
        DateTime? firstLearnedAtUtc,
        string? ipa,
        CEFRLevel? cefrLevel,
        DateTime? lastPronunciationAtUtc,
        DateTime nowUtc)
    {
        var errorScore = averagePronunciationScore is null
            ? 50d
            : Clamp(100d - averagePronunciationScore.Value);
        var recencyScore = CalculateRecency(firstLearnedAtUtc, nowUtc);
        var hardPhonemeScore = CalculateHardPhonemeScore(ipa);
        var cefrScore = cefrLevel switch
        {
            CEFRLevel.A1 => 100d,
            CEFRLevel.A2 => 80d,
            CEFRLevel.B1 => 60d,
            CEFRLevel.B2 => 40d,
            CEFRLevel.C1 => 20d,
            CEFRLevel.C2 => 0d,
            _ => 50d
        };
        var baseScore = .45d * errorScore + .30d * recencyScore +
                        .15d * hardPhonemeScore + .10d * cefrScore;
        var cooldownAge = lastPronunciationAtUtc is null
            ? (TimeSpan?)null
            : NormalizeUtc(nowUtc) - NormalizeUtc(lastPronunciationAtUtc.Value);
        var cooldownApplied = cooldownAge >= TimeSpan.Zero && cooldownAge < Cooldown;
        var finalScore = Clamp(baseScore - (cooldownApplied ? 50d : 0d));

        return new PronunciationPriorityDecision(
            Math.Round(finalScore, 2, MidpointRounding.AwayFromZero),
            Math.Round(errorScore, 2),
            Math.Round(recencyScore, 2),
            Math.Round(hardPhonemeScore, 2),
            cefrScore,
            cooldownApplied);
    }

    private static double CalculateRecency(DateTime? firstLearnedAtUtc, DateTime nowUtc)
    {
        if (firstLearnedAtUtc is null)
            return 50d;
        var ageDays = (NormalizeUtc(nowUtc) - NormalizeUtc(firstLearnedAtUtc.Value)).TotalDays;
        if (ageDays <= 1d)
            return 100d;
        if (ageDays >= 30d)
            return 0d;
        return Clamp(100d * (30d - ageDays) / 29d);
    }

    private static double CalculateHardPhonemeScore(string? ipa)
    {
        if (string.IsNullOrWhiteSpace(ipa))
            return 0d;
        var matches = HardPhonemes.Count(phoneme => ipa.Contains(phoneme, StringComparison.Ordinal));
        return 100d * matches / HardPhonemes.Length;
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static double Clamp(double value) => Math.Clamp(value, 0d, 100d);
}

public sealed record PronunciationPriorityDecision(
    double Score,
    double ErrorScore,
    double SrsRecencyScore,
    double HardPhonemeScore,
    double CefrScore,
    bool CooldownApplied);
