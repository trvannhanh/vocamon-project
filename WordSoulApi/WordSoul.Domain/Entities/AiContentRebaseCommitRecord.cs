namespace WordSoul.Domain.Entities;

public sealed class AiContentRebaseCommitRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AiVocabularyContentRecordId { get; set; }
    public Guid ConflictId { get; set; }
    public string BaseVersionDigest { get; set; } = string.Empty;
    public string TargetVersionDigest { get; set; } = string.Empty;
    public int RebasedByUserId { get; set; }
    public string ResolvedFieldsJson { get; set; } = string.Empty;
    public DateTime CommittedAtUtc { get; set; }
}
