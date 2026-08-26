namespace WordSoul.Domain.Entities;

public sealed class PronunciationSkillProfile
{
    public long Id { get; set; }
    public int UserId { get; set; }
    public int VocabularyId { get; set; }
    public required string TargetAccent { get; set; }
    public required string AssessmentPolicyVersion { get; set; }
    public required string Provider { get; set; }
    public required string ProviderVersion { get; set; }
    public required string ImpactPolicyVersion { get; set; }
    public int TotalEvidenceCount { get; set; }
    public int MasteredCount { get; set; }
    public int GoodCount { get; set; }
    public int NeedsPracticeCount { get; set; }
    public int SubstandardCount { get; set; }
    public int CurrentMasteredStreak { get; set; }
    public double? LastPronunciationScore { get; set; }
    public string? LastClassification { get; set; }
    public DateTime? LastEvidenceAtUtc { get; set; }
    public Guid? LastEventId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
