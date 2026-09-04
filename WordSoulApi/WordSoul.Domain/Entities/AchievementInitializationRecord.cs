using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities;

public class AchievementInitializationRecord
{
    public Guid Id { get; set; }
    public int UserId { get; set; }
    public int AchievementId { get; set; }
    public AchievementInitializationStatus Status { get; set; }
    public int? VerifiedProgress { get; set; }
    public required string ReasonCode { get; set; }
    public string? SourceVersion { get; set; }
    public DateTime WindowStartedAtUtc { get; set; }
    public DateTime WindowEndedAtUtc { get; set; }
    public DateTime InitializedAtUtc { get; set; }
    public required string PolicyVersion { get; set; }
}
