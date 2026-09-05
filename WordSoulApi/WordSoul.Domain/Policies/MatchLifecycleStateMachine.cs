using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Policies;

public static class MatchLifecycleStateMachine
{
    public const string PolicyVersion = "M08-MATCH-STATE-MACHINE-1.0";
    public static readonly TimeSpan MatchTimeToLive = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan PvePauseTimeToLive = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan PvpPauseTimeToLive = TimeSpan.FromSeconds(30);

    private static readonly IReadOnlyDictionary<BattleStatus, IReadOnlySet<BattleStatus>> AllowedTransitions =
        new Dictionary<BattleStatus, IReadOnlySet<BattleStatus>>
        {
            [BattleStatus.MatchInit] = new HashSet<BattleStatus>
            {
                BattleStatus.InProgress, BattleStatus.Abandoned, BattleStatus.Expired
            },
            [BattleStatus.InProgress] = new HashSet<BattleStatus>
            {
                BattleStatus.Paused, BattleStatus.Victory, BattleStatus.Defeat,
                BattleStatus.Abandoned, BattleStatus.Expired, BattleStatus.Draw
            },
            [BattleStatus.Paused] = new HashSet<BattleStatus>
            {
                BattleStatus.InProgress, BattleStatus.Abandoned, BattleStatus.Expired
            },
            [BattleStatus.Victory] = new HashSet<BattleStatus>(),
            [BattleStatus.Defeat] = new HashSet<BattleStatus>(),
            [BattleStatus.Abandoned] = new HashSet<BattleStatus>(),
            [BattleStatus.Expired] = new HashSet<BattleStatus>(),
            [BattleStatus.Draw] = new HashSet<BattleStatus>()
        };

    public static bool IsTerminal(BattleStatus status) => status is
        BattleStatus.Victory or BattleStatus.Defeat or BattleStatus.Abandoned or BattleStatus.Expired or BattleStatus.Draw;

    public static bool CanTransition(BattleStatus from, BattleStatus to) =>
        AllowedTransitions.TryGetValue(from, out var targets) && targets.Contains(to);

    public static BattleStatus Transition(BattleStatus from, BattleStatus to)
    {
        if (!CanTransition(from, to))
            throw new InvalidOperationException($"Invalid match lifecycle transition: {from} -> {to}.");

        return to;
    }

    public static DateTime GetMatchExpiry(DateTime startedAtUtc) =>
        EnsureUtc(startedAtUtc).Add(MatchTimeToLive);

    public static bool IsExpired(
        BattleType battleType,
        BattleStatus status,
        DateTime expiresAtUtc,
        DateTime stateChangedAtUtc,
        DateTime nowUtc)
    {
        if (IsTerminal(status)) return false;

        var now = EnsureUtc(nowUtc);
        var absoluteExpiry = EnsureUtc(expiresAtUtc);
        var effectiveExpiry = status == BattleStatus.Paused
            ? Min(absoluteExpiry, EnsureUtc(stateChangedAtUtc).Add(GetPauseTimeToLive(battleType)))
            : absoluteExpiry;

        return now >= effectiveExpiry;
    }

    public static TimeSpan GetPauseTimeToLive(BattleType battleType) => battleType switch
    {
        BattleType.GymBattle => PvePauseTimeToLive,
        BattleType.PvP => PvpPauseTimeToLive,
        _ => throw new ArgumentOutOfRangeException(nameof(battleType), battleType, "Unsupported match mode.")
    };

    private static DateTime EnsureUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static DateTime Min(DateTime left, DateTime right) => left <= right ? left : right;
}
