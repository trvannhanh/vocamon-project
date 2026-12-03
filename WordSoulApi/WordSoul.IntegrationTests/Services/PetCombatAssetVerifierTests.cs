using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Policies;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using WordSoul.IntegrationTests.Fakes;

namespace WordSoul.IntegrationTests.Services;

[Trait("Suite", "M08AssetVerification")]
public sealed class PetCombatAssetVerifierTests : IntegrationTestBase
{
    private static readonly DateTime NowUtc = new(2026, 9, 7, 5, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task AvailableAssets_ReturnOrderedVersionedStatsAndEffects_WithoutMutation()
    {
        var user = new User { Email = "asset-verify@example.test" };
        var pets = new[]
        {
            Pet("Ember", PetRarity.Common, PetType.Ember),
            Pet("Brook", PetRarity.Rare, PetType.Tide),
            Pet("Stone", PetRarity.Epic, PetType.Forge)
        };
        _context.Add(user);
        _context.AddRange(pets);
        await _context.SaveChangesAsync();
        var owned = new[]
        {
            Owned(user, pets[0], 3, 1, 11),
            Owned(user, pets[1], 8, 2, 12),
            Owned(user, pets[2], 5, 3, 13)
        };
        _context.AddRange(owned);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
        var verifier = CreateVerifier();

        var result = await verifier.VerifyAsync(new VerifyPetCombatAssetsRequest
        {
            UserId = user.Id,
            MatchMode = BattleType.PvP,
            OrderedCatalogPetIds = [pets[2].Id, pets[0].Id, pets[1].Id]
        });

        result.AllAssetsVerified.Should().BeTrue();
        result.ContractVersion.Should().Be(PetCombatAssetVerificationPolicy.ContractVersion);
        result.StatPolicyVersion.Should().Be(PetCombatStatPolicy.Version);
        result.ValidUntilUtc.Should().Be(NowUtc.AddSeconds(30));
        result.Units.Select(unit => unit.CatalogPetId).Should().Equal(pets[2].Id, pets[0].Id, pets[1].Id);
        result.Units.Select(unit => unit.AssetVersion).Should().Equal(13, 11, 12);
        result.Units.Should().OnlyContain(unit => unit.BaseMaxHp > 0 && unit.AttackPower > 0);
        result.EffectComposition.Should().NotBeNull();
        result.EffectComposition!.ConsumerModule.Should().Be("M08");
        result.EffectComposition.PolicyVersion.Should().NotBeNullOrWhiteSpace();
        Assert.All(_context.ChangeTracker.Entries(), entry =>
            Assert.True(entry.State is EntityState.Unchanged or EntityState.Detached));
    }

    [Fact]
    public async Task LockedTransferredExpiredAndUnownedAssets_ReturnExplicitFailures()
    {
        var user = new User { Email = "asset-failure@example.test" };
        var lockedPet = Pet("Locked", PetRarity.Common, PetType.Hearth);
        var transferPet = Pet("Transfer", PetRarity.Uncommon, PetType.Flora);
        var expiredPet = Pet("Expired", PetRarity.Rare, PetType.Umbra);
        _context.AddRange(user, lockedPet, transferPet, expiredPet);
        await _context.SaveChangesAsync();
        _context.AddRange(
            Owned(user, lockedPet, 1, 1, 1, PetAssetStatus.Locked),
            Owned(user, transferPet, 1, 1, 1, PetAssetStatus.TransferPending),
            Owned(user, expiredPet, 1, 1, 1, expiresAtUtc: NowUtc));
        await _context.SaveChangesAsync();
        var verifier = CreateVerifier();

        var locked = await Verify(verifier, user.Id, lockedPet.Id);
        var transferred = await Verify(verifier, user.Id, transferPet.Id);
        var expired = await Verify(verifier, user.Id, expiredPet.Id);
        var unowned = await Verify(verifier, user.Id, 999_999);

        locked.Failures.Should().ContainSingle(f => f.ReasonCode == PetCombatAssetVerificationPolicy.Locked);
        transferred.Failures.Should().ContainSingle(f => f.ReasonCode == PetCombatAssetVerificationPolicy.TransferPending);
        expired.Failures.Should().ContainSingle(f => f.ReasonCode == PetCombatAssetVerificationPolicy.EligibilityExpired);
        unowned.Failures.Should().ContainSingle(f => f.ReasonCode == PetCombatAssetVerificationPolicy.NotOwned);
    }

    private PetCombatAssetVerifier CreateVerifier()
    {
        var time = new FakeTimeProvider { UtcNow = NowUtc };
        return new PetCombatAssetVerifier(_context, new PetEffectCatalogService(_unitOfWork, time), time);
    }

    private static Task<PetCombatAssetVerificationResult> Verify(
        PetCombatAssetVerifier verifier,
        int userId,
        int petId) => verifier.VerifyAsync(new VerifyPetCombatAssetsRequest
        {
            UserId = userId,
            MatchMode = BattleType.GymBattle,
            OrderedCatalogPetIds = [petId]
        });

    private static Pet Pet(string name, PetRarity rarity, PetType type) => new()
    {
        Name = name,
        Rarity = rarity,
        Type = type,
        IsActive = true,
        ImageAssetVersion = 1
    };

    private static UserOwnedPet Owned(
        User user,
        Pet pet,
        int level,
        int star,
        long assetVersion,
        PetAssetStatus status = PetAssetStatus.Available,
        DateTime? expiresAtUtc = null) => new()
    {
        UserId = user.Id,
        PetId = pet.Id,
        Level = level,
        StarLevel = star,
        AssetVersion = assetVersion,
        AssetStatus = status,
        CombatEligibleUntilUtc = expiresAtUtc
    };
}
