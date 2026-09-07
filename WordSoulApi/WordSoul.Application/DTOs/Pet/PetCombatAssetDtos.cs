using WordSoul.Domain.Enums;

namespace WordSoul.Application.DTOs.Pet;

public sealed class VerifyPetCombatAssetsRequest
{
    public int UserId { get; init; }
    public BattleType MatchMode { get; init; }
    public IReadOnlyList<int> OrderedCatalogPetIds { get; init; } = [];
}

public sealed class PetCombatAssetVerificationResult
{
    public string ContractVersion { get; init; } = string.Empty;
    public string StatPolicyVersion { get; init; } = string.Empty;
    public bool AllAssetsVerified { get; init; }
    public DateTime VerifiedAtUtc { get; init; }
    public DateTime ValidUntilUtc { get; init; }
    public PetEffectCompositionDto? EffectComposition { get; init; }
    public IReadOnlyList<VerifiedPetCombatUnit> Units { get; init; } = [];
    public IReadOnlyList<PetCombatAssetFailure> Failures { get; init; } = [];
}

public sealed class VerifiedPetCombatUnit
{
    public int OwnershipId { get; init; }
    public int CatalogPetId { get; init; }
    public long AssetVersion { get; init; }
    public PetAssetStatus AssetStatus { get; init; }
    public DateTime? CombatEligibleUntilUtc { get; init; }
    public int Level { get; init; }
    public int StarLevel { get; init; }
    public PetRarity Rarity { get; init; }
    public PetType PetType { get; init; }
    public PetType? SecondaryPetType { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string? ImageUrl { get; init; }
    public int ImageAssetVersion { get; init; }
    public int BaseMaxHp { get; init; }
    public int AttackPower { get; init; }
}

public sealed record PetCombatAssetFailure(int CatalogPetId, string ReasonCode);
