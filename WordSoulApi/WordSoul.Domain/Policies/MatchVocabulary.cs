using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Policies;

/// <summary>
/// Single code-level source for the M08 match vocabulary exposed at API boundaries.
/// </summary>
public static class MatchVocabulary
{
    public const string ContractId = "M08-MATCH-DICT-1.0";

    public static MatchMode ToMatchMode(BattleType battleType) => battleType switch
    {
        BattleType.GymBattle => MatchMode.PvESolo,
        BattleType.PvP => MatchMode.PvPRealtime,
        _ => throw new ArgumentOutOfRangeException(nameof(battleType), battleType, "Unsupported persisted battle type.")
    };

    public static string ToModeCode(BattleType battleType) => ToModeCode(ToMatchMode(battleType));

    public static string ToModeCode(MatchMode matchMode) => matchMode switch
    {
        MatchMode.PvESolo => "PVE_SOLO",
        MatchMode.PvPRealtime => "PVP_REALTIME",
        MatchMode.PvPRanked => "PVP_RANKED",
        _ => throw new ArgumentOutOfRangeException(nameof(matchMode), matchMode, "Unsupported match mode.")
    };

    public static string ToLifecycleCode(BattleStatus status) => status switch
    {
        BattleStatus.Waiting => "WAITING_FOR_OPPONENT",
        BattleStatus.InProgress => "IN_PROGRESS",
        BattleStatus.Completed => "COMPLETED",
        BattleStatus.Abandoned => "ABANDONED",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unsupported persisted battle status.")
    };
}
