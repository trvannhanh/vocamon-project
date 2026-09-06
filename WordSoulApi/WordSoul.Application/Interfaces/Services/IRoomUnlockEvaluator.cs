using WordSoul.Domain.Policies;

namespace WordSoul.Application.Interfaces.Services;

public interface IRoomUnlockEvaluator
{
    Task<RoomUnlockEvaluation?> EvaluateAsync(int userId, int roomId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<int, RoomUnlockEvaluation>> EvaluateAllAsync(
        int userId, CancellationToken ct = default);
}
