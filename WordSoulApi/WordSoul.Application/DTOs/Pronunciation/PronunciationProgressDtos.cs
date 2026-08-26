namespace WordSoul.Application.DTOs.Pronunciation;

public sealed class PronunciationResultReleasedV1
{
    public Guid EventId { get; init; }
    public string EventType { get; init; } = "PronunciationResultReleasedV1";
    public string SchemaVersion { get; init; } = "1.0";
    public DateTime OccurredAtUtc { get; init; }
    public string Source { get; init; } = "M05";
    public Guid AudioAttemptId { get; init; }
    public string DeduplicationKey { get; init; } = "";
    public int UserId { get; init; }
    public int VocabularyId { get; init; }
    public string TargetAccent { get; init; } = "";
    public double AccuracyScore { get; init; }
    public double FluencyScore { get; init; }
    public double CompletenessScore { get; init; }
    public double PronunciationScore { get; init; }
    public string Classification { get; init; } = "";
    public string ResultCode { get; init; } = "";
    public string? ScoreCapReason { get; init; }
    public string AssessmentPolicyVersion { get; init; } = "";
    public string PublicationPolicyVersion { get; init; } = "";
    public string Provider { get; init; } = "";
    public string ProviderVersion { get; init; } = "";
    public string EligibilityReasonCode { get; init; } = "ELIGIBLE_NORMALIZED_RESULT";
}

public sealed class PronunciationSkillConsumeResult
{
    public string Status { get; init; } = "";
    public bool Acknowledge { get; init; }
    public string ReasonCode { get; init; } = "";
    public PronunciationSkillProfileDto? Profile { get; init; }
    public long? QuarantineId { get; init; }
}

public sealed class PronunciationSkillReconcileResult
{
    public string Outcome { get; init; } = "";
    public bool Acknowledge { get; init; }
    public long? ProfileId { get; init; }
    public long? QuarantineId { get; init; }
}

public sealed class PronunciationSkillProfileDto
{
    public long ProfileId { get; init; }
    public Guid EventId { get; init; }
    public Guid AudioAttemptId { get; init; }
    public bool Replayed { get; init; }
    public int UserId { get; init; }
    public int VocabularyId { get; init; }
    public string TargetAccent { get; init; } = "";
    public string AssessmentPolicyVersion { get; init; } = "";
    public string Provider { get; init; } = "";
    public string ProviderVersion { get; init; } = "";
    public string ImpactDisposition { get; init; } = "PROFILE_ONLY";
    public string ImpactReasonCode { get; init; } = "PRONUNCIATION_EVIDENCE_RECORDED";
    public string ImpactPolicyVersion { get; init; } = "m04-pronunciation-memory-impact-v1";
    public int TotalEvidenceCount { get; init; }
    public int MasteredCount { get; init; }
    public int GoodCount { get; init; }
    public int NeedsPracticeCount { get; init; }
    public int SubstandardCount { get; init; }
    public int CurrentMasteredStreak { get; init; }
    public double? LastPronunciationScore { get; init; }
    public string? LastClassification { get; init; }
    public DateTime? LastEvidenceAtUtc { get; init; }
    public bool MemoryMutationAllowed { get; init; }
    public int MaxIntervalDeltaDays { get; init; }
    public double MaxEasinessFactorDelta { get; init; }
    public string MemoryImpactReasonCode { get; init; } = "PRONUNCIATION_SEPARATE_SKILL";
}

public sealed class PronunciationMemoryImpactDecision
{
    public string PolicyVersion { get; init; } = "";
    public string ImpactDisposition { get; init; } = "";
    public string ImpactReasonCode { get; init; } = "";
    public string MemoryImpactReasonCode { get; init; } = "";
    public bool MemoryMutationAllowed { get; init; }
    public int MaxIntervalDeltaDays { get; init; }
    public double MaxEasinessFactorDelta { get; init; }
}
