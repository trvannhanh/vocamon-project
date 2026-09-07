using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Policies;

namespace WordSoul.IntegrationTests.Fakes;

public sealed class StaticRoomUnlockService : IRoomUnlockService
{
    public Task<RoomUnlockRecordResult> RecordEligibleAsync(
        int userId, int roomId, string triggerSource, CancellationToken ct = default) =>
        Task.FromResult(new RoomUnlockRecordResult(
            userId, roomId, "ALREADY_UNLOCKED", Guid.Empty, DateTime.UnixEpoch,
            triggerSource, RoomUnlockPolicy.ContractVersion, []));

    public Task<IReadOnlyList<RoomUnlockRecordResult>> ReconcileEligibleAsync(
        int userId, string triggerSource, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RoomUnlockRecordResult>>([]);
}
