using FluentAssertions;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services;

public sealed class PronunciationWordEligibilityPolicyTests
{
    [Fact]
    public void Published_complete_item_is_ready()
    {
        var decision = PronunciationWordEligibilityPolicy.Evaluate(EligibleVocabulary());

        decision.IsEligible.Should().BeTrue();
        decision.CanonicalWord.Should().Be("ice-cream");
        decision.ReasonCodes.Should().BeEmpty();
    }

    [Theory]
    [InlineData(VocabularyPublicationStatus.Draft)]
    [InlineData(VocabularyPublicationStatus.Recalled)]
    public void Non_published_item_is_excluded(VocabularyPublicationStatus status)
    {
        var vocabulary = EligibleVocabulary();
        vocabulary.PublicationStatus = status;

        PronunciationWordEligibilityPolicy.Evaluate(vocabulary).ReasonCodes
            .Should().ContainSingle(PronunciationEligibilityReasonCodes.ContentNotPublished);
    }

    [Theory]
    [InlineData("ice_cream")]
    [InlineData("ice  cream")]
    [InlineData("-ice")]
    [InlineData("café")]
    public void Invalid_canonical_text_is_excluded(string word)
    {
        var vocabulary = EligibleVocabulary();
        vocabulary.Word = word;

        PronunciationWordEligibilityPolicy.Evaluate(vocabulary).ReasonCodes
            .Should().Contain(PronunciationEligibilityReasonCodes.InvalidCanonicalText);
    }

    [Theory]
    [InlineData(null, "MISSING_IPA")]
    [InlineData("aɪs kriːm", "INVALID_IPA")]
    [InlineData("/<>/", "INVALID_IPA")]
    public void Missing_or_invalid_ipa_is_excluded(string? ipa, string expectedReason)
    {
        var vocabulary = EligibleVocabulary();
        vocabulary.Pronunciation = ipa;

        PronunciationWordEligibilityPolicy.Evaluate(vocabulary).ReasonCodes
            .Should().Contain(expectedReason);
    }

    [Theory]
    [InlineData(null, "MISSING_AUDIO_SAMPLE")]
    [InlineData("http://cdn.wordsoul.local/ice-cream.mp3", "INVALID_AUDIO_SAMPLE_URL")]
    [InlineData("not-a-url", "INVALID_AUDIO_SAMPLE_URL")]
    public void Missing_or_invalid_audio_is_excluded(string? url, string expectedReason)
    {
        var vocabulary = EligibleVocabulary();
        vocabulary.PronunciationUrl = url;

        PronunciationWordEligibilityPolicy.Evaluate(vocabulary).ReasonCodes
            .Should().Contain(expectedReason);
    }

    [Fact]
    public void Rights_revocation_is_fail_closed_and_deterministic()
    {
        var vocabulary = EligibleVocabulary();
        vocabulary.PronunciationAudioRightsCleared = false;

        var first = PronunciationWordEligibilityPolicy.Evaluate(vocabulary);
        var second = PronunciationWordEligibilityPolicy.Evaluate(vocabulary);

        first.Should().BeEquivalentTo(second);
        first.IsEligible.Should().BeFalse();
        first.ReasonCodes.Should().ContainSingle(PronunciationEligibilityReasonCodes.AudioRightsNotCleared);
    }

    private static Vocabulary EligibleVocabulary() => new()
    {
        Word = " ice-cream ",
        Pronunciation = "/aɪs kriːm/",
        PronunciationUrl = "https://cdn.wordsoul.local/ice-cream.mp3",
        PublicationStatus = VocabularyPublicationStatus.Published,
        PronunciationAudioRightsCleared = true
    };
}
