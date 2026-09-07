using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Policies;

public sealed record BattleFormationSnapshot(
    string SnapshotVersion,
    DateTime CapturedAtUtc,
    BattleType BattleType,
    IReadOnlyList<BattleFormationSnapshotUnit> Units)
{
    public const string CurrentVersion = "1.1";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public void Validate()
    {
        if (!string.Equals(SnapshotVersion, CurrentVersion, StringComparison.Ordinal))
            throw new InvalidOperationException("The formation snapshot version is unsupported.");
        if (CapturedAtUtc.Kind != DateTimeKind.Utc)
            throw new InvalidOperationException("The formation snapshot timestamp must be UTC.");
        if (Units.Count != 6)
            throw new InvalidOperationException("A complete formation snapshot must contain exactly six units.");

        foreach (var player in new[] { 1, 2 })
        {
            var slots = Units.Where(unit => unit.PlayerIndex == player)
                .Select(unit => unit.SlotIndex)
                .Order()
                .ToArray();
            if (!slots.SequenceEqual([0, 1, 2]))
                throw new InvalidOperationException("Each formation snapshot side must contain slots 0, 1 and 2.");
        }

        if (Units.Any(unit => unit.CatalogPetId <= 0 || unit.Level < 1 || unit.MaxHp < 1 ||
                              unit.BaseMaxHp < 1 || unit.AttackPower < 1 ||
                              string.IsNullOrWhiteSpace(unit.SourceKind) ||
                              string.IsNullOrWhiteSpace(unit.SnapshotPolicyVersion) ||
                              string.IsNullOrWhiteSpace(unit.StatPolicyVersion) ||
                              string.IsNullOrWhiteSpace(unit.EffectPolicyVersion) ||
                              string.IsNullOrWhiteSpace(unit.EffectCompositionVersion) ||
                              string.IsNullOrWhiteSpace(unit.EffectBoundaryPolicyVersion) ||
                              string.IsNullOrWhiteSpace(unit.EffectSnapshotJson)))
            throw new InvalidOperationException("The formation snapshot contains an incomplete unit.");
    }

    public string ToCanonicalJson()
    {
        Validate();
        var canonical = this with
        {
            CapturedAtUtc = CapturedAtUtc.ToUniversalTime(),
            Units = Units.OrderBy(unit => unit.PlayerIndex).ThenBy(unit => unit.SlotIndex).ToArray()
        };
        return JsonSerializer.Serialize(canonical, JsonOptions);
    }

    public static BattleFormationSnapshot FromJson(string json)
    {
        var snapshot = JsonSerializer.Deserialize<BattleFormationSnapshot>(json, JsonOptions)
            ?? throw new InvalidOperationException("The formation snapshot payload is empty.");
        snapshot.Validate();
        return snapshot;
    }

    public static string ComputeDigest(string canonicalJson) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalJson)));
}

public sealed record BattleFormationSnapshotUnit(
    int PlayerIndex,
    int SlotIndex,
    string SourceKind,
    int SourceRecordId,
    int CatalogPetId,
    long? AssetVersion,
    string? AssetStatus,
    DateTime? CombatEligibleUntilUtc,
    int Level,
    int StarLevel,
    string Rarity,
    PetType PetType,
    PetType? SecondaryPetType,
    string DisplayName,
    string? ImageUrl,
    int? ImageAssetVersion,
    int BaseMaxHp,
    int MaxHp,
    int AttackPower,
    string SnapshotPolicyVersion,
    string StatPolicyVersion,
    string? AssetVerificationContractVersion,
    DateTime? AssetVerifiedAtUtc,
    DateTime? AssetVerificationValidUntilUtc,
    string EffectPolicyVersion,
    string EffectCompositionVersion,
    string EffectBoundaryPolicyVersion,
    string EffectSnapshotJson,
    bool EffectsEmergencyDisabled);
