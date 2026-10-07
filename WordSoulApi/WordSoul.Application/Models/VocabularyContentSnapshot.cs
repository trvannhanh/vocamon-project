using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Models;

public sealed record VocabularyContentSnapshot(
    int VocabularyId,
    string? Word,
    string? Meaning,
    string? Pronunciation,
    PartOfSpeech? PartOfSpeech,
    CEFRLevel? CefrLevel,
    string? Description,
    string? ExampleSentence,
    string? ImageUrl,
    string? PronunciationUrl,
    string? ExampleSentenceAudioUrl,
    Guid? ImageAssetId,
    Guid? PronunciationAssetId)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    public static VocabularyContentSnapshot From(Vocabulary vocabulary) => new(
        vocabulary.Id, vocabulary.Word, vocabulary.Meaning, vocabulary.Pronunciation,
        vocabulary.PartOfSpeech, vocabulary.CEFRLevel, vocabulary.Description,
        vocabulary.ExampleSentence, vocabulary.ImageUrl, vocabulary.PronunciationUrl,
        vocabulary.ExampleSentenceAudioUrl, vocabulary.ImageAssetId,
        vocabulary.PronunciationAssetId);

    public string Serialize() => JsonSerializer.Serialize(this, Options);

    public string Digest() => Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(Serialize()))).ToLowerInvariant();

    public void Validate(int vocabularyId, string? expectedDigest = null)
    {
        if (VocabularyId != vocabularyId || string.IsNullOrWhiteSpace(Word) ||
            string.IsNullOrWhiteSpace(Meaning) ||
            (expectedDigest is not null && !string.Equals(Digest(), expectedDigest, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("SESSION_CONTENT_SNAPSHOT_INVALID");
    }

    public static VocabularyContentSnapshot? Deserialize(string? json) =>
        string.IsNullOrWhiteSpace(json)
            ? null
            : JsonSerializer.Deserialize<VocabularyContentSnapshot>(json, Options);

    public Vocabulary ToVocabulary() => new()
    {
        Id = VocabularyId,
        Word = Word,
        Meaning = Meaning,
        Pronunciation = Pronunciation,
        PartOfSpeech = PartOfSpeech,
        CEFRLevel = CefrLevel,
        Description = Description,
        ExampleSentence = ExampleSentence,
        ImageUrl = ImageUrl,
        PronunciationUrl = PronunciationUrl,
        ExampleSentenceAudioUrl = ExampleSentenceAudioUrl,
        ImageAssetId = ImageAssetId,
        PronunciationAssetId = PronunciationAssetId
    };
}
