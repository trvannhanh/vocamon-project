namespace WordSoul.Domain.Entities;

public sealed class PveRoomFirstClearedOutboxMessage
{
    public long Id { get; private set; }
    public Guid EventId { get; private set; }
    public int UserId { get; private set; }
    public int GymLeaderId { get; private set; }
    public int BattleSessionId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public int ScorePercent { get; private set; }
    public int StarRating { get; private set; }
    public string PolicyVersion { get; private set; } = string.Empty;
    public string RewardDisposition { get; private set; } = string.Empty;
    public string PayloadJson { get; private set; } = string.Empty;
    public DateTime? DispatchedAtUtc { get; private set; }

    private PveRoomFirstClearedOutboxMessage() { }

    public static PveRoomFirstClearedOutboxMessage Create(
        Guid eventId,
        int userId,
        int gymLeaderId,
        int battleSessionId,
        DateTime occurredAtUtc,
        int scorePercent,
        int starRating,
        string policyVersion,
        string rewardDisposition,
        string payloadJson) => new()
    {
        EventId = eventId,
        UserId = userId,
        GymLeaderId = gymLeaderId,
        BattleSessionId = battleSessionId,
        OccurredAtUtc = occurredAtUtc,
        ScorePercent = scorePercent,
        StarRating = starRating,
        PolicyVersion = policyVersion,
        RewardDisposition = rewardDisposition,
        PayloadJson = payloadJson
    };

    public void MarkDispatched(DateTime dispatchedAtUtc) =>
        DispatchedAtUtc ??= dispatchedAtUtc;
}
