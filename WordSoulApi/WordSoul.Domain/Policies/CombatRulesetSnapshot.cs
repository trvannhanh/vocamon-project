using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Policies;

public sealed record CombatRulesetSnapshot
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        WriteIndented = false
    };

    public const string SnapshotSchemaVersion = "M08-RULESET-SNAPSHOT-1.0";

    public required string SchemaVersion { get; init; }
    public required string Version { get; init; }
    public required string DamageFormulaVersion { get; init; }
    public required int TurnTimeLimitMs { get; init; }
    public required int RoundTransitionDelayMs { get; init; }
    public required int PveRoundCount { get; init; }
    public required int PvpRoundCount { get; init; }
    public required int MaxCombatTurns { get; init; }
    public required int BaseAttack { get; init; }
    public required int BossCounterAttack { get; init; }
    public required double BaseCriticalChance { get; init; }
    public required double CriticalMultiplier { get; init; }
    public required double ComboBonusPerPriorCorrectAnswer { get; init; }
    public required double MaximumComboBonus { get; init; }

    public static CombatRulesetSnapshot Standard { get; } = new()
    {
        SchemaVersion = SnapshotSchemaVersion,
        Version = "v1.0.0",
        DamageFormulaVersion = CombatCalculator.ContractVersion,
        TurnTimeLimitMs = CombatCalculator.TurnTimeLimitMs,
        RoundTransitionDelayMs = CombatCalculator.RoundTransitionDelayMs,
        PveRoundCount = CombatCalculator.PveRoundCount,
        PvpRoundCount = CombatCalculator.PvpRoundCount,
        MaxCombatTurns = CombatCalculator.MaxCombatTurns,
        BaseAttack = CombatCalculator.StandardBaseAttack,
        BossCounterAttack = CombatCalculator.BossCounterAttack,
        BaseCriticalChance = CombatCalculator.BaseCriticalChance,
        CriticalMultiplier = CombatCalculator.CriticalMultiplier,
        ComboBonusPerPriorCorrectAnswer = CombatCalculator.ComboBonusPerPriorCorrectAnswer,
        MaximumComboBonus = CombatCalculator.MaximumComboBonus
    };

    public string ToCanonicalJson()
    {
        Validate();
        return JsonSerializer.Serialize(this, JsonOptions);
    }

    public string ComputeDigest() => ComputeDigest(ToCanonicalJson());

    public static string ComputeDigest(string snapshotJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(snapshotJson);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(snapshotJson)));
    }

    public static CombatRulesetSnapshot FromJson(string snapshotJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(snapshotJson);
        var snapshot = JsonSerializer.Deserialize<CombatRulesetSnapshot>(snapshotJson, JsonOptions)
            ?? throw new InvalidOperationException("Ruleset snapshot JSON cannot be deserialized.");
        snapshot.Validate();
        return snapshot;
    }

    public int GetRoundCount(BattleType mode) => mode switch
    {
        BattleType.GymBattle => PveRoundCount,
        BattleType.PvP => PvpRoundCount,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unsupported match mode.")
    };

    public void Validate()
    {
        if (!string.Equals(SchemaVersion, SnapshotSchemaVersion, StringComparison.Ordinal))
            throw new InvalidOperationException($"Unsupported ruleset snapshot schema '{SchemaVersion}'.");
        if (!Regex.IsMatch(Version, @"^v(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$", RegexOptions.CultureInvariant))
            throw new InvalidOperationException("Ruleset version must use SemVer format vX.Y.Z.");
        if (string.IsNullOrWhiteSpace(DamageFormulaVersion))
            throw new InvalidOperationException("Damage formula version is required.");
        if (TurnTimeLimitMs is < 1_000 or > 60_000)
            throw new InvalidOperationException("Turn time limit must be between 1 and 60 seconds.");
        if (RoundTransitionDelayMs is < 0 or > 10_000)
            throw new InvalidOperationException("Round transition delay must be between 0 and 10 seconds.");
        if (PveRoundCount is <= 0 || PvpRoundCount is <= 0 || MaxCombatTurns is <= 0)
            throw new InvalidOperationException("Round counts must be positive.");
        if (PveRoundCount > MaxCombatTurns || PvpRoundCount > MaxCombatTurns || MaxCombatTurns > 100)
            throw new InvalidOperationException("Mode round counts must not exceed the absolute combat turn limit of 100.");
        if (BaseAttack <= 0 || BossCounterAttack <= 0)
            throw new InvalidOperationException("Attack values must be positive.");
        if (BaseCriticalChance is < 0d or > 1d)
            throw new InvalidOperationException("Critical chance must be between 0 and 1.");
        if (CriticalMultiplier is < 1d or > 5d)
            throw new InvalidOperationException("Critical multiplier must be between 1 and 5.");
        if (ComboBonusPerPriorCorrectAnswer is < 0d or > 1d || MaximumComboBonus is < 0d or > 5d)
            throw new InvalidOperationException("Combo bonuses are outside their safe bounds.");
    }
}
