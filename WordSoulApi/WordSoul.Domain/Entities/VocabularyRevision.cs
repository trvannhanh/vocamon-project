namespace WordSoul.Domain.Entities;

/// <summary>Append-only snapshot of a published vocabulary revision.</summary>
public sealed class VocabularyRevision
{
    public long Id { get; set; }
    public int VocabularyId { get; set; }
    public Vocabulary? Vocabulary { get; set; }
    public int Version { get; set; }
    public required string Digest { get; set; }
    public required string SnapshotJson { get; set; }
    public Guid? AudioAssetId { get; set; }
    public Guid? ImageAssetId { get; set; }
    public int ActorUserId { get; set; }
    public required string ChangeSummary { get; set; }
    public required string PolicyVersion { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
