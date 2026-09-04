namespace WordSoul.Domain.Enums;

/// <summary>
/// Canonical match modes exposed by the M08 contract.
/// Persistence may keep using <see cref="BattleType"/> until its schema is migrated.
/// </summary>
public enum MatchMode
{
    PvESolo,
    PvPRealtime,
    PvPRanked
}
