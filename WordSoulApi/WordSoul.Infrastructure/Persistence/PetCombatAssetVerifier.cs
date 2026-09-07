using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Common;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Infrastructure.Persistence;

public sealed class PetCombatAssetVerifier(
    WordSoulDbContext db,
    IPetEffectCatalogService petEffects,
    ITimeProvider timeProvider) : IPetCombatAssetVerifier
{
    public async Task<PetCombatAssetVerificationResult> VerifyAsync(
        VerifyPetCombatAssetsRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var nowUtc = timeProvider.UtcNow;
        var requestedIds = request.OrderedCatalogPetIds ?? [];
        var candidates = await db.UserOwnedPets
            .AsNoTracking()
            .Where(owned => owned.UserId == request.UserId && requestedIds.Contains(owned.PetId))
            .Include(owned => owned.Pet)
            .OrderBy(owned => owned.Id)
            .ToListAsync(ct);
        var byCatalogId = candidates.GroupBy(owned => owned.PetId)
            .ToDictionary(group => group.Key, group => group.First());

        var failures = new List<PetCombatAssetFailure>();
        foreach (var catalogPetId in requestedIds.Distinct())
        {
            if (!byCatalogId.TryGetValue(catalogPetId, out var owned))
            {
                failures.Add(new(catalogPetId, PetCombatAssetVerificationPolicy.NotOwned));
                continue;
            }

            var reason = FailureReason(owned, nowUtc);
            if (reason is not null) failures.Add(new(catalogPetId, reason));
        }

        if (failures.Count > 0)
            return Failed(nowUtc, failures);

        var composition = await petEffects.ComposeAsync(new ComposePetEffectsRequestDto
        {
            ConsumerModule = "M08"
        }, ct);
        var release = await petEffects.GetReleaseAsync(composition.PolicyVersion, ct);
        if (!composition.IsEmergencyDisabled)
        {
            composition = await petEffects.ComposeAsync(new ComposePetEffectsRequestDto
            {
                ConsumerModule = "M08",
                PolicyVersion = composition.PolicyVersion,
                RequiredEffectCodes = release.Definitions
                    .Where(definition => definition.ConsumerModule == "M08")
                    .Select(definition => definition.Code)
                    .OrderBy(code => code, StringComparer.Ordinal)
                    .ToArray()
            }, ct);
        }
        BattlePetEffectBoundaryPolicy.EnsureRuntimeBalanceAllowed(composition, request.MatchMode);
        var leaseEnd = nowUtc.Add(PetCombatAssetVerificationPolicy.VerificationLease);
        var validUntilUtc = release.EffectiveUntilUtc is { } releaseEnd && releaseEnd < leaseEnd
            ? releaseEnd
            : leaseEnd;
        if (validUntilUtc <= nowUtc)
            throw new InvalidOperationException("The selected pet-effect release is no longer effective.");

        var units = requestedIds.Select(id => Map(byCatalogId[id])).ToArray();
        return new PetCombatAssetVerificationResult
        {
            ContractVersion = PetCombatAssetVerificationPolicy.ContractVersion,
            StatPolicyVersion = PetCombatStatPolicy.Version,
            AllAssetsVerified = true,
            VerifiedAtUtc = nowUtc,
            ValidUntilUtc = validUntilUtc,
            EffectComposition = composition,
            Units = units
        };
    }

    private static string? FailureReason(UserOwnedPet owned, DateTime nowUtc)
    {
        if (owned.Pet is not { IsActive: true })
            return PetCombatAssetVerificationPolicy.CatalogInactive;
        if (owned.CombatEligibleUntilUtc is { } until && until <= nowUtc)
            return PetCombatAssetVerificationPolicy.EligibilityExpired;
        return owned.AssetStatus switch
        {
            PetAssetStatus.Available => null,
            PetAssetStatus.Locked => PetCombatAssetVerificationPolicy.Locked,
            PetAssetStatus.TransferPending => PetCombatAssetVerificationPolicy.TransferPending,
            PetAssetStatus.Revoked => PetCombatAssetVerificationPolicy.Revoked,
            _ => PetCombatAssetVerificationPolicy.Revoked
        };
    }

    private static VerifiedPetCombatUnit Map(UserOwnedPet owned)
    {
        var pet = owned.Pet!;
        return new VerifiedPetCombatUnit
        {
            OwnershipId = owned.Id,
            CatalogPetId = owned.PetId,
            AssetVersion = owned.AssetVersion,
            AssetStatus = owned.AssetStatus,
            CombatEligibleUntilUtc = owned.CombatEligibleUntilUtc,
            Level = owned.Level,
            StarLevel = owned.StarLevel,
            Rarity = pet.Rarity,
            PetType = pet.Type,
            SecondaryPetType = pet.SecondaryType,
            DisplayName = pet.Name,
            ImageUrl = pet.ImageUrl,
            ImageAssetVersion = pet.ImageAssetVersion,
            BaseMaxHp = PetCombatStatPolicy.CalculateBaseMaxHp(pet.Rarity, owned.Level),
            AttackPower = PetCombatStatPolicy.CalculateAttackPower(pet.Rarity, owned.Level, owned.StarLevel)
        };
    }

    private static PetCombatAssetVerificationResult Failed(
        DateTime nowUtc,
        IReadOnlyList<PetCombatAssetFailure> failures) => new()
    {
        ContractVersion = PetCombatAssetVerificationPolicy.ContractVersion,
        StatPolicyVersion = PetCombatStatPolicy.Version,
        AllAssetsVerified = false,
        VerifiedAtUtc = nowUtc,
        ValidUntilUtc = nowUtc,
        Failures = failures
    };
}
