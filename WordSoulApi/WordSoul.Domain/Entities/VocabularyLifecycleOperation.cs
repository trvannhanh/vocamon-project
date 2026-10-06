namespace WordSoul.Domain.Entities;

/// <summary>Append-only audit and idempotency record for vocabulary lifecycle mutations.</summary>
public sealed class VocabularyLifecycleOperation
{
    public Guid OperationId { get; set; }
    public required string Action { get; set; }
    public int SourceVocabularyId { get; set; }
    public int? TargetVocabularyId { get; set; }
    public int? VocabularySetId { get; set; }
    public int ActorUserId { get; set; }
    public required string PayloadFingerprint { get; set; }
    public required string ImpactClassification { get; set; }
    public int VocabularySetCount { get; set; }
    public int ActiveLearningSessionCount { get; set; }
    public int SrsProgressCount { get; set; }
    public int ActiveBattleCount { get; set; }
    public int ActiveLeaderboardCount { get; set; }
    public int ResultingSourceVersion { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public required string PolicyVersion { get; set; }
}
