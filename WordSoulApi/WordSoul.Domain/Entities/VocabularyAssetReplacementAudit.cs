using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities;

/// <summary>Append-only M11 evidence for accepted and rejected asset replacement attempts.</summary>
public sealed class VocabularyAssetReplacementAudit
{
    public long Id { get; set; }
    public Guid OperationId { get; set; }
    public int VocabularyId { get; set; }
    public int ActorUserId { get; set; }
    public LearningAssetKind AssetKind { get; set; }
    public Guid? OldAssetId { get; set; }
    public Guid NewAssetId { get; set; }
    public required string EventCode { get; set; }
    public required string ReasonCode { get; set; }
    public required string PayloadFingerprint { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
