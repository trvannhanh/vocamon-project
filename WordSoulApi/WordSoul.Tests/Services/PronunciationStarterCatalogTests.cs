using FluentAssertions;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services;

public sealed class PronunciationStarterCatalogTests
{
    [Fact]
    public void Catalog_has_twenty_unique_canonical_words()
    {
        PronunciationStarterCatalog.CanonicalWords.Should().HaveCount(20).And.OnlyHaveUniqueItems();
    }

    [Fact]
    public void Selection_prefers_curated_order_and_filters_ineligible_or_custom_items()
    {
        var dog = Eligible(2, "dog", CEFRLevel.A1);
        var cat = Eligible(1, "cat", CEFRLevel.A1);
        var custom = Eligible(3, "sun", CEFRLevel.A1); custom.IsCustom = true;
        var recalled = Eligible(4, "book", CEFRLevel.A1); recalled.PublicationStatus = VocabularyPublicationStatus.Recalled;
        var b1 = Eligible(5, "pen", CEFRLevel.B1);

        var result = PronunciationStarterCatalog.SelectEligible([dog, custom], [b1, recalled, cat]);

        result.Select(x => x.Id).Should().Equal(1, 2);
    }

    private static Vocabulary Eligible(int id, string word, CEFRLevel level) => new()
    {
        Id = id,
        Word = word,
        CEFRLevel = level,
        Pronunciation = "/test/",
        PronunciationUrl = $"https://cdn.wordsoul.local/{word}.mp3",
        PublicationStatus = VocabularyPublicationStatus.Published,
        PronunciationAudioRightsCleared = true
    };
}
