using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services;

public static class PronunciationStarterCatalog
{
    public const string Version = "M05-NEWBIE-PRACTICE-LIST-1.1";
    public const int TransitionAttemptCount = 5;
    public const int PackageSize = 20;

    public static readonly IReadOnlyList<string> CanonicalWords =
    [
        "cat", "dog", "sun", "book", "pen", "cup", "fish", "bird", "tree", "milk",
        "hand", "red", "blue", "house", "school", "friend", "happy", "water", "mother", "father"
    ];

    public static IReadOnlyList<Vocabulary> SelectEligible(
        IEnumerable<Vocabulary> curated,
        IEnumerable<Vocabulary> fallback)
    {
        var rank = CanonicalWords.Select((word, index) => (word, index))
            .ToDictionary(x => x.word, x => x.index, StringComparer.OrdinalIgnoreCase);
        return curated.Concat(fallback)
            .Where(v => !v.IsCustom && v.CEFRLevel is CEFRLevel.A1 or CEFRLevel.A2)
            .Select(v => (Vocabulary: v, Eligibility: PronunciationWordEligibilityPolicy.Evaluate(v)))
            .Where(x => x.Eligibility.IsEligible)
            .GroupBy(x => x.Vocabulary.Id)
            .Select(group => group.First().Vocabulary)
            .OrderBy(v => rank.GetValueOrDefault(v.Word?.Trim() ?? string.Empty, int.MaxValue))
            .ThenBy(v => v.CEFRLevel)
            .ThenBy(v => v.Id)
            .Take(PackageSize)
            .ToList();
    }
}
