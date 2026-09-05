using WordSoul.Domain.Policies;

namespace WordSoul.Application.DTOs.Admin;

public sealed class PublishCombatRulesetRequestDto
{
    public required CombatRulesetSnapshot Snapshot { get; init; }
}

public sealed class EmergencyDisableCombatRulesetRequestDto
{
    public required string Reason { get; init; }
}

public sealed class CombatRulesetVersionDto
{
    public required string Version { get; init; }
    public required string SnapshotDigest { get; init; }
    public required bool IsActive { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
    public DateTime? ActivatedAtUtc { get; init; }
    public DateTime? DeactivatedAtUtc { get; init; }
    public required CombatRulesetSnapshot Snapshot { get; init; }
}
