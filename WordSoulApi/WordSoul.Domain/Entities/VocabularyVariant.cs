namespace WordSoul.Domain.Entities;

public sealed class VocabularyVariant
{
    public long Id { get; set; }
    public int VocabularyId { get; set; }
    public Vocabulary? Vocabulary { get; set; }
    public int? SourceVocabularyId { get; set; }
    public required string Value { get; set; }
    public required string NormalizedValue { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public required string PolicyVersion { get; set; }
}
