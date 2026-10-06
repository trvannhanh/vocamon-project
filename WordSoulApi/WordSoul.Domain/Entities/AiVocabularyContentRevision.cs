namespace WordSoul.Domain.Entities;

public class AiVocabularyContentRevision
{
    public long Id { get; set; }
    public Guid AiVocabularyContentRecordId { get; set; }
    public AiVocabularyContentRecord Record { get; set; } = null!;
    public int RevisionNumber { get; set; }
    public string Action { get; set; } = string.Empty;
    public int ActorUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string ContentSnapshotJson { get; set; } = string.Empty;
    public string ContentSha256 { get; set; } = string.Empty;
    public bool RightsCleared { get; set; }
    public string? Reason { get; set; }
    public string DecisionCategory { get; set; } = "OTHER";
}
