namespace WordSoul.Application.Exceptions;

public sealed class MatchAlreadyFinalizedException(int matchId, string lifecycleState)
    : WordSoulException($"Match {matchId} is already finalized with lifecycle state {lifecycleState}.")
{
    public override string Code => ErrorCodes.MatchAlreadyFinalized;
}
