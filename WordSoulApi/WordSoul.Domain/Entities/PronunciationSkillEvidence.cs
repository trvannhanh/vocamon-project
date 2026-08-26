namespace WordSoul.Domain.Entities;

public sealed class PronunciationSkillEvidence
{
    public long Id { get; set; }
    public Guid EventId { get; set; }
    public Guid AudioAttemptId { get; set; }
    public int UserId { get; set; }
    public int VocabularyId { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public required string TargetAccent { get; set; }
    public double AccuracyScore { get; set; }
    public double FluencyScore { get; set; }
    public double CompletenessScore { get; set; }
    public double PronunciationScore { get; set; }
    public required string Classification { get; set; }
    public required string ResultCode { get; set; }
    public string? ScoreCapReason { get; set; }
    public required string AssessmentPolicyVersion { get; set; }
    public required string PublicationPolicyVersion { get; set; }
    public required string Provider { get; set; }
    public required string ProviderVersion { get; set; }
    public required string EligibilityReasonCode { get; set; }
    public required string ImpactDisposition { get; set; }
    public required string ImpactReasonCode { get; set; }
    public required string ImpactPolicyVersion { get; set; }
    public required string PayloadDigest { get; set; }
    public DateTime ProcessedAtUtc { get; set; }
}
