using WordSoul.Domain.Policies;

namespace WordSoul.Application.Exceptions;

public sealed class RoomLockedException(RoomUnlockEvaluation evaluation)
    : WordSoulException("The selected room is locked because one or more prerequisites are missing.")
{
    public override string Code => ErrorCodes.RoomLocked;
    public RoomUnlockEvaluation Evaluation { get; } = evaluation;
}
