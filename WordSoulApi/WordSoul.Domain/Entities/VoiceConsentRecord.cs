using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities;

public sealed class VoiceConsentRecord
{
    public long Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public required string PolicyVersion { get; set; }
    public VoiceConsentDecision Decision { get; set; }
    public DateTime DecidedAt { get; set; } = DateTime.UtcNow;
}
