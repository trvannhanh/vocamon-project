using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities;

/// <summary>Metadata and normalized result only. Raw audio/provider payloads are never persisted.</summary>
public class PronunciationAttempt
{
    public int Id { get; set; }
    public Guid AudioAttemptId { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int VocabularyId { get; set; }
    public Vocabulary? Vocabulary { get; set; }
    public DateTime AttemptTime { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public required string Fingerprint { get; set; }
    public PronunciationAttemptStatus Status { get; set; }
    public required string TargetAccent { get; set; }
    public required string ReferenceTextSnapshot { get; set; }
    public required string PolicyVersion { get; set; }
    public required string QuotaPolicyVersion { get; set; }
    public required string Provider { get; set; }
    public required string ProviderVersion { get; set; }
    public string? FailureCode { get; set; }
    public string? Classification { get; set; }
    public string? ScoreCapReason { get; set; }
    public string? StreakDisposition { get; set; }
    public string? QualityFlagsJson { get; set; }
    public string? PhonemeFeedbackJson { get; set; }
    public double? AccuracyScore { get; set; }
    public double? FluencyScore { get; set; }
    public double? CompletenessScore { get; set; }
    public double? PronunciationScore { get; set; }
    public PronunciationResult? Result { get; set; }
    public int ConsecutivePerfectCount { get; set; }
    public int XpAwarded { get; set; }
}
