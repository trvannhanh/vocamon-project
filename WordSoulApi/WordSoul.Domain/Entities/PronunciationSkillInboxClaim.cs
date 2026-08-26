namespace WordSoul.Domain.Entities;

public sealed class PronunciationSkillInboxClaim
{
    public long Id { get; set; }
    public string ConsumerId { get; set; } = "";
    public Guid EventId { get; set; }
    public string Source { get; set; } = "";
    public Guid AudioAttemptId { get; set; }
    public string EventType { get; set; } = "";
    public string DeduplicationKey { get; set; } = "";
    public string PayloadDigest { get; set; } = "";
    public DateTime ClaimedAtUtc { get; set; }
    public DateTime LastSeenAtUtc { get; set; }
    public int DeliveryCount { get; set; }
}
