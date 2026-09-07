using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Policies;

public static class BattleFormationPolicy
{
    public const string Version = "M08-FORMATION-VALIDATION-RULES-1.1";
    public const int RequiredPetCount = 3;

    public static BattleFormationValidation Validate(IReadOnlyList<int>? catalogPetIds)
    {
        if (catalogPetIds is null || catalogPetIds.Count != RequiredPetCount)
            return BattleFormationValidation.Invalid(BattleFormationFailure.SlotCount);

        if (catalogPetIds.Any(id => id <= 0))
            return BattleFormationValidation.Invalid(
                BattleFormationFailure.InvalidIdentifier,
                catalogPetIds.Where(id => id <= 0).Distinct().ToArray());

        var duplicates = catalogPetIds.GroupBy(id => id)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .OrderBy(id => id)
            .ToArray();

        return duplicates.Length == 0
            ? BattleFormationValidation.Valid
            : BattleFormationValidation.Invalid(BattleFormationFailure.DuplicatePet, duplicates);
    }

    public static string ComputeDigest(BattleType mode, IReadOnlyList<BattleFormationMember> orderedMembers)
    {
        ArgumentNullException.ThrowIfNull(orderedMembers);
        if (orderedMembers.Count != RequiredPetCount)
            throw new ArgumentException($"Formation must contain exactly {RequiredPetCount} members.", nameof(orderedMembers));

        var canonical = string.Join('|', orderedMembers.Select((member, slotIndex) =>
            string.Join(':',
                slotIndex.ToString(CultureInfo.InvariantCulture),
                slotIndex == 0 ? "MAIN" : "SUPPORT",
                member.OwnershipId.ToString(CultureInfo.InvariantCulture),
                member.CatalogPetId.ToString(CultureInfo.InvariantCulture),
                member.Level.ToString(CultureInfo.InvariantCulture),
                member.StarLevel.ToString(CultureInfo.InvariantCulture),
                member.AssetVersion.ToString(CultureInfo.InvariantCulture))))
            + $"|mode:{mode}|policy:{Version}";

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    }
}

public enum BattleFormationFailure { None, SlotCount, InvalidIdentifier, DuplicatePet }

public sealed record BattleFormationValidation(bool IsValid, BattleFormationFailure Failure, IReadOnlyList<int> InvalidCatalogPetIds)
{
    public static BattleFormationValidation Valid { get; } = new(true, BattleFormationFailure.None, []);
    public static BattleFormationValidation Invalid(BattleFormationFailure failure, IReadOnlyList<int>? invalidCatalogPetIds = null) =>
        new(false, failure, invalidCatalogPetIds ?? []);
}

public sealed record BattleFormationMember(
    int OwnershipId,
    int CatalogPetId,
    int Level,
    int StarLevel,
    long AssetVersion);
