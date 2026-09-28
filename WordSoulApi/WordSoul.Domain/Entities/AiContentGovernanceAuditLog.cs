namespace WordSoul.Domain.Entities;

public sealed class AiContentGovernanceAuditLog
{
    public long Id { get; set; }
    public Guid? AiVocabularyContentRecordId { get; set; }
    public string Action { get; set; } = string.Empty;
    public int? ActorUserId { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public int AffectedRecords { get; set; }
    public long StorageBytesReclaimed { get; set; }
    public string PolicyVersion { get; set; } = string.Empty;
    public string? Details { get; set; }
}
