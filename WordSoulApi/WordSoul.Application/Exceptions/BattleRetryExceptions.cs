namespace WordSoul.Application.Exceptions;

public sealed class ActiveMatchExistsException(int activeMatchId, string lifecycleState)
    : WordSoulException($"Active PvE match {activeMatchId} must be completed before starting another match.")
{
    public override string Code => ErrorCodes.ActiveMatchExists;
    public int ActiveMatchId { get; } = activeMatchId;
    public string LifecycleState { get; } = lifecycleState;
}

public sealed class RoomCooldownActiveException(
    int roomId,
    DateTime availableAtUtc,
    string? previousOutcomeCode)
    : WordSoulException($"Room {roomId} is on cooldown until {availableAtUtc:O}.")
{
    public override string Code => ErrorCodes.RoomCooldownActive;
    public int RoomId { get; } = roomId;
    public DateTime AvailableAtUtc { get; } = availableAtUtc;
    public string? PreviousOutcomeCode { get; } = previousOutcomeCode;
}
