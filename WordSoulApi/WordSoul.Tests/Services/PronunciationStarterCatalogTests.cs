using FluentAssertions;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M02CrossFunctional")]
public sealed class PronunciationStarterCatalogTests
{
    [Fact]
    public void Catalog_has_twenty_unique_canonical_words()
    {
        PronunciationStarterCatalog.CanonicalWords.Should().HaveCount(20).And.OnlyHaveUniqueItems();
    }

    [Fact]
    public void Catalog_assets_have_complete_https_attribution_and_integrity_metadata()
    {
        PronunciationStarterCatalog.Assets.Should().HaveCount(20);
        foreach (var asset in PronunciationStarterCatalog.Assets)
        {
            Uri.TryCreate(asset.MediaUrl, UriKind.Absolute, out var mediaUri).Should().BeTrue();
            mediaUri!.Scheme.Should().Be(Uri.UriSchemeHttps);
            mediaUri.Host.Should().Be("upload.wikimedia.org");
            asset.MediaUrl.Should().MatchRegex($"-{asset.Word}\\.(wav|ogg)$");

            Uri.TryCreate(asset.SourceUrl, UriKind.Absolute, out var sourceUri).Should().BeTrue();
            sourceUri!.Scheme.Should().Be(Uri.UriSchemeHttps);
            sourceUri.Host.Should().Be("commons.wikimedia.org");
            asset.License.Should().BeOneOf("CC BY-SA 4.0", "CC BY-SA 3.0");
            Uri.TryCreate(asset.LicenseUrl, UriKind.Absolute, out _).Should().BeTrue();
            asset.Attribution.Should().NotBeNullOrWhiteSpace();
            asset.SourceSha1.Should().HaveLength(40).And.MatchRegex("^[0-9a-f]{40}$");
            asset.AccentCode.Should().Be("en-US");
            Uri.TryCreate(asset.AccentEvidenceUrl, UriKind.Absolute, out _).Should().BeTrue();
            asset.DurationMs.Should().BeInRange(201, 14_999);
            asset.PrimaryStressIndex.Should().BePositive();
            asset.WaveformPeaks.Should().HaveCount(50).And.OnlyContain(peak => peak >= 0 && peak <= 100);
        }
    }

    [Fact]
    public void Every_complete_matching_vocabulary_maps_to_valid_audio_model_sample()
    {
        foreach (var (asset, index) in PronunciationStarterCatalog.Assets.Select((asset, index) => (asset, index)))
        {
            var sample = PronunciationStarterCatalog.TryCreateAudioModelSample(FromAsset(index + 1, asset));

            sample.Should().NotBeNull();
            sample!.VocabularyId.Should().Be(index + 1);
            sample.AccentCode.Should().Be("en-US");
            sample.WaveformPeaks.Should().HaveCount(50);
            PronunciationAudioModelValidator.Validate(sample).Should().BeEmpty();
        }
    }

    [Fact]
    public void Metadata_mismatch_returns_no_model_instead_of_inference()
    {
        var asset = PronunciationStarterCatalog.Assets.Single(x => x.Word == "cat");
        var vocabulary = FromAsset(17, asset);
        vocabulary.PronunciationAudioSourceSha1 = new string('0', 40);

        PronunciationStarterCatalog.TryCreateAudioModelSample(vocabulary).Should().BeNull();
    }

    [Fact]
    public void Water_exposes_verified_us_and_gb_variants_in_default_first_order()
    {
        var asset = PronunciationStarterCatalog.Assets.Single(x => x.Word == "water");

        var variants = PronunciationStarterCatalog.GetAccentVariants(FromAsset(18, asset));

        variants.Select(x => x.AccentCode).Should().Equal("en-US", "en-GB");
        variants.Should().OnlyContain(x => x.WaveformPeaks.Count == 50);
        var british = variants.Single(x => x.AccentCode == "en-GB");
        british.IpaTranscript.Should().Be("/ˈwɔː.tə/");
        british.DurationMs.Should().Be(1250);
        british.MimeType.Should().Be("application/ogg");
        british.AudioUrl.Should().EndWith("/En-uk-water.ogg");
        british.Provenance.SourceSha1.Should().Be("138388c677dc2f838e9935cfbda64c6cb457bd32");
        PronunciationAudioModelValidator.Validate(british).Should().BeEmpty();
    }

    [Fact]
    public void Word_without_an_additional_variant_exposes_only_its_verified_default()
    {
        var asset = PronunciationStarterCatalog.Assets.Single(x => x.Word == "cat");

        var variants = PronunciationStarterCatalog.GetAccentVariants(FromAsset(1, asset));

        variants.Should().ContainSingle().Which.AccentCode.Should().Be("en-US");
        PronunciationStarterCatalog.ResolveAccentVariant(FromAsset(1, asset), "en-GB")
            .Should().BeNull();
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

    private static Vocabulary FromAsset(int id, PronunciationStarterAsset asset) => new()
    {
        Id = id,
        Word = asset.Word,
        Meaning = asset.Meaning,
        Pronunciation = asset.Ipa,
        PronunciationUrl = asset.MediaUrl,
        CEFRLevel = CEFRLevel.A1,
        PublicationStatus = VocabularyPublicationStatus.Published,
        PronunciationAudioRightsCleared = true,
        PronunciationAudioSourceUrl = asset.SourceUrl,
        PronunciationAudioLicense = asset.License,
        PronunciationAudioLicenseUrl = asset.LicenseUrl,
        PronunciationAudioAttribution = asset.Attribution,
        PronunciationAudioSourceSha1 = asset.SourceSha1
    };
}
