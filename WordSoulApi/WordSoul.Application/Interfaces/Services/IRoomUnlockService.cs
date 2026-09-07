using WordSoul.Domain.Policies;

namespace WordSoul.Application.Interfaces.Services;

public interface IRoomUnlockService
{
    Task<RoomUnlockRecordResult> RecordEligibleAsync(
        int userId,
        int roomId,
        string triggerSource,
        CancellationToken ct = default);

    Task<IReadOnlyList<RoomUnlockRecordResult>> ReconcileEligibleAsync(
        int userId,
        string triggerSource,
        CancellationToken ct = default);
}

public sealed record RoomUnlockRecordResult(
    int UserId,
    int RoomId,
    string Status,
    Guid? EventId,
    DateTime? UnlockedAtUtc,
    string? TriggerSource,
    string CriteriaVersion,
    IReadOnlyList<RoomUnlockRequirement> MissingPrerequisites);
