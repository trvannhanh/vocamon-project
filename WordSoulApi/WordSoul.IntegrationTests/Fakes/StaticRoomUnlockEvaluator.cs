using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Policies;

namespace WordSoul.IntegrationTests.Fakes;

public sealed class StaticRoomUnlockEvaluator : IRoomUnlockEvaluator
{
    private readonly RoomUnlockEvaluation _evaluation = new(
        1, "UNLOCKED", true, RoomUnlockPolicy.ContractVersion,
        DateTime.UnixEpoch, 1, 0, null, null, []);

    public Task<RoomUnlockEvaluation?> EvaluateAsync(
        int userId, int roomId, CancellationToken ct = default) =>
        Task.FromResult<RoomUnlockEvaluation?>(_evaluation with { RoomId = roomId });

    public Task<IReadOnlyDictionary<int, RoomUnlockEvaluation>> EvaluateAllAsync(
        int userId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyDictionary<int, RoomUnlockEvaluation>>(
            new Dictionary<int, RoomUnlockEvaluation> { [_evaluation.RoomId] = _evaluation });
}
