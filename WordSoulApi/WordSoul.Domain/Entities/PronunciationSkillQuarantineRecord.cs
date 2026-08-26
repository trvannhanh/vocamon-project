namespace WordSoul.Domain.Entities;

public sealed class PronunciationSkillQuarantineRecord
{
    public long Id { get; set; }
    public string ConsumerId { get; set; } = "";
    public Guid EventId { get; set; }
    public string Source { get; set; } = "";
    public Guid AudioAttemptId { get; set; }
    public string EventType { get; set; } = "";
    public string DeduplicationKey { get; set; } = "";
    public string PayloadDigest { get; set; } = "";
    public string ReasonCode { get; set; } = "";
    public string Status { get; set; } = "OPEN";
    public DateTime FirstSeenAtUtc { get; set; }
    public DateTime LastSeenAtUtc { get; set; }
    public int DeliveryCount { get; set; }
    public DateTime? LastReconciledAtUtc { get; set; }
    public string? ReconcileOutcome { get; set; }
}
