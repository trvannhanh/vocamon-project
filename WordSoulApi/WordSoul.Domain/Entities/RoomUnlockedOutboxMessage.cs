namespace WordSoul.Domain.Entities;

public sealed class RoomUnlockedOutboxMessage
{
    public long Id { get; private set; }
    public Guid EventId { get; private set; }
    public int UserId { get; private set; }
    public int RoomId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public string TriggerSource { get; private set; } = string.Empty;
    public string CriteriaVersion { get; private set; } = string.Empty;
    public string PayloadJson { get; private set; } = string.Empty;
    public DateTime? DispatchedAtUtc { get; private set; }

    private RoomUnlockedOutboxMessage() { }

    public static RoomUnlockedOutboxMessage Create(
        Guid eventId,
        int userId,
        int roomId,
        DateTime occurredAtUtc,
        string triggerSource,
        string criteriaVersion,
        string payloadJson) => new()
    {
        EventId = eventId,
        UserId = userId,
        RoomId = roomId,
        OccurredAtUtc = occurredAtUtc,
        TriggerSource = triggerSource,
        CriteriaVersion = criteriaVersion,
        PayloadJson = payloadJson
    };

    public void MarkDispatched(DateTime dispatchedAtUtc)
    {
        DispatchedAtUtc ??= dispatchedAtUtc;
    }
}
