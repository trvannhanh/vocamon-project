using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities;

/// <summary>Append-only audit and idempotency record for an asset replacement.</summary>
public sealed class VocabularyAssetReplacementOperation
{
    public Guid OperationId { get; set; }
    public int VocabularyId { get; set; }
    public int ActorUserId { get; set; }
    public LearningAssetKind AssetKind { get; set; }
    public Guid? OldAssetId { get; set; }
    public Guid NewAssetId { get; set; }
    public required string PayloadFingerprint { get; set; }
    public int ResultingRevisionVersion { get; set; }
    public required string ResultingRevisionDigest { get; set; }
    public decimal PreviousQualityScore { get; set; }
    public decimal ResultingQualityScore { get; set; }
    public required string PolicyVersion { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
