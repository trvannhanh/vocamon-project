using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using WordSoul.Application.DTOs.Battle;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Policies;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;
using WordSoul.Infrastructure.Persistence;
using WordSoul.IntegrationTests.Fakes;

namespace WordSoul.IntegrationTests.Services;

[Trait("Suite", "M06PetContextSnapshot")]
[Trait("Suite", "M06CrossFunctional")]
public sealed class PetContextSnapshotTests : IntegrationTestBase
{
    [Fact]
    public async Task PvpFormation_EvolutionAfterCreation_PreservesOldSnapshotAndNewContextUsesTarget()
    {
        var user = new User { Email = "snapshot@example.test", Username = "snapshot-user" };
        var source = Pet(1, "Ember", PetType.Fire, PetRarity.Common);
        var second = Pet(2, "Brook", PetType.Water, PetRarity.Uncommon);
        var third = Pet(3, "Stone", PetType.Rock, PetRarity.Rare);
        var target = Pet(4, "Inferno", PetType.Dragon, PetRarity.Epic);
        _context.AddRange(user, source, second, third, target);
        await _context.SaveChangesAsync();

        var ownerships = new[]
        {
            new UserOwnedPet { UserId = user.Id, PetId = source.Id, Pet = source, Level = 12 },
            new UserOwnedPet { UserId = user.Id, PetId = second.Id, Pet = second, Level = 8 },
            new UserOwnedPet { UserId = user.Id, PetId = third.Id, Pet = third, Level = 6 }
        };
        _context.UserOwnedPets.AddRange(ownerships);
        await _context.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var timeProvider = new FakeTimeProvider
        {
            UtcNow = new DateTime(2026, 9, 3, 8, 0, 0, DateTimeKind.Utc)
        };
        var initialSnapshotAtUtc = timeProvider.UtcNow;
        var petEffectCatalog = new PetEffectCatalogService(_unitOfWork, timeProvider);
        var service = new ArenaBattleService(
            _context,
            NullLogger<ArenaBattleService>.Instance,
            cache,
            new PetCombatAssetVerifier(_context, petEffectCatalog, timeProvider),
            petEffectCatalog,
            new StaticCombatRulesetCatalogService(),
            new StaticRoomUnlockEvaluator(),
            new StaticRoomUnlockService(),
            timeProvider);

        var oldContext = await service.CreatePvpSessionAsync(
            new CreatePvpSessionDto { SelectedPetIds = [source.Id, second.Id, third.Id] },
            user.Id);
        var persistedFormation = await _context.BattleSessions.AsNoTracking()
            .SingleAsync(x => x.Id == oldContext.SessionId);
        oldContext.FormationDigest.Should().HaveLength(64);
        oldContext.FormationPolicyVersion.Should().Be(BattleFormationPolicy.Version);
        persistedFormation.ChallengerFormationDigest.Should().Be(oldContext.FormationDigest);
        persistedFormation.FormationPolicyVersion.Should().Be(BattleFormationPolicy.Version);

        var duplicate = () => service.CreatePvpSessionAsync(
            new CreatePvpSessionDto { SelectedPetIds = [source.Id, source.Id, third.Id] },
            user.Id);
        (await duplicate.Should().ThrowAsync<BattleFormationException>())
            .Which.Code.Should().Be(ErrorCodes.DuplicatePetInFormation);

        var unowned = () => service.CreatePvpSessionAsync(
            new CreatePvpSessionDto { SelectedPetIds = [source.Id, second.Id, 999_999] },
            user.Id);
        var unownedError = (await unowned.Should().ThrowAsync<BattleFormationException>()).Which;
        unownedError.Code.Should().Be(ErrorCodes.PetNotOwned);
        unownedError.InvalidCatalogPetIds.Should().Equal(999_999);

        ownerships[1].AssetStatus = PetAssetStatus.Locked;
        await _context.SaveChangesAsync();
        var sessionCountBeforeLockedAttempt = await _context.BattleSessions.CountAsync();
        var locked = () => service.CreatePvpSessionAsync(
            new CreatePvpSessionDto { SelectedPetIds = [source.Id, second.Id, third.Id] },
            user.Id);
        var lockedError = (await locked.Should().ThrowAsync<PetCombatAssetVerificationException>()).Which;
        lockedError.Failures.Should().ContainSingle(failure =>
            failure.CatalogPetId == second.Id &&
            failure.ReasonCode == PetCombatAssetVerificationPolicy.Locked);
        (await _context.BattleSessions.CountAsync()).Should().Be(sessionCountBeforeLockedAttempt);
        ownerships[1].AssetStatus = PetAssetStatus.Available;
        await _context.SaveChangesAsync();
        var oldStates = await _context.BattlePetStates.AsNoTracking()
            .Where(x => x.BattleSessionId == oldContext.SessionId)
            .OrderBy(x => x.SlotIndex)
            .ToListAsync();

        ownerships[0].PetId = target.Id;
        ownerships[0].Pet = target;
        var currentDefinitions = await _context.PetEffectDefinitions.AsNoTracking().ToListAsync();
        _context.PetEffectCatalogReleases.Add(new PetEffectCatalogRelease
        {
            Version = "PET-EFFECTS-1.1.0",
            EffectiveFromUtc = timeProvider.UtcNow.AddHours(1),
            CreatedAtUtc = timeProvider.UtcNow,
            Definitions = currentDefinitions.Select(CloneDefinition).ToList()
        });
        await _context.SaveChangesAsync();
        timeProvider.UtcNow = timeProvider.UtcNow.AddHours(2);

        var newContext = await service.CreatePvpSessionAsync(
            new CreatePvpSessionDto { SelectedPetIds = [target.Id, second.Id, third.Id] },
            user.Id);
        var newStates = await _context.BattlePetStates.AsNoTracking()
            .Where(x => x.BattleSessionId == newContext.SessionId)
            .OrderBy(x => x.SlotIndex)
            .ToListAsync();

        oldStates.Should().HaveCount(3);
        oldStates.Select(x => x.SlotIndex).Should().Equal(0, 1, 2);
        var oldEvolvedOwnershipSnapshot = oldStates.Single(x => x.PetIdSnapshot == source.Id);
        oldEvolvedOwnershipSnapshot.DisplayName.Should().Be("Ember");
        oldEvolvedOwnershipSnapshot.PetType.Should().Be(PetType.Fire);
        oldEvolvedOwnershipSnapshot.LevelSnapshot.Should().Be(12);
        oldEvolvedOwnershipSnapshot.RaritySnapshot.Should().Be("COMMON");
        oldStates.Should().OnlyContain(x =>
            x.SnapshotPolicyVersion == PetContextSnapshotPolicy.Version &&
            x.PetEffectBoundaryPolicyVersion == BattlePetEffectBoundaryPolicy.ContractVersion &&
            x.PetEffectPolicyVersion == "PET-EFFECTS-1.0.0" &&
            x.PetEffectCompositionVersion == PetEffectCombinationPolicy.ContractVersion &&
            x.PetEffectSnapshotJson == "[]" &&
            x.ImageAssetVersionSnapshot == 1 &&
            x.SnapshottedAtUtc == initialSnapshotAtUtc);

        newStates.Should().HaveCount(3);
        var newEvolvedOwnershipSnapshot = newStates.Single(x => x.PetIdSnapshot == target.Id);
        newEvolvedOwnershipSnapshot.DisplayName.Should().Be("Inferno");
        newEvolvedOwnershipSnapshot.PetType.Should().Be(PetType.Dragon);
        newEvolvedOwnershipSnapshot.RaritySnapshot.Should().Be("EPIC");
        newStates.Should().OnlyContain(x =>
            x.PetEffectBoundaryPolicyVersion == BattlePetEffectBoundaryPolicy.ContractVersion &&
            x.PetEffectPolicyVersion == "PET-EFFECTS-1.1.0" &&
            x.PetEffectSnapshotJson == "[]" &&
            x.SnapshottedAtUtc == timeProvider.UtcNow);
        oldStates.Should().OnlyContain(x => x.PetEffectPolicyVersion == "PET-EFFECTS-1.0.0");
        oldEvolvedOwnershipSnapshot.UserOwnedPetId.Should().Be(
            newEvolvedOwnershipSnapshot.UserOwnedPetId);
    }

    [Fact]
    public async Task BattleFormation_DuplicateSlot_IsRejected()
    {
        var user = new User { Email = "slot@example.test" };
        var pet = Pet(10, "Unique", PetType.Normal, PetRarity.Common);
        _context.AddRange(user, pet);
        await _context.SaveChangesAsync();
        var ownership = new UserOwnedPet { UserId = user.Id, PetId = pet.Id, Pet = pet };
        var session = new BattleSession
        {
            ChallengerUserId = user.Id,
            Type = BattleType.PvP,
            PetStates =
            [
                Snapshot(ownership, pet, 0),
                Snapshot(ownership, pet, 0)
            ]
        };
        session.InitializeLifecycle(DateTime.UtcNow, BattleStatus.MatchInit);
        _context.BattleSessions.Add(session);

        Func<Task> act = () => _context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task StartBattle_MissingFormationSnapshot_FailsClosed()
    {
        var user = new User { Email = "missing-snapshot@example.test" };
        var gym = new GymLeader
        {
            Name = "Snapshot Gym",
            Title = "Snapshot keeper",
            Description = "Test gym",
            BadgeName = "Snapshot badge"
        };
        var session = new BattleSession
        {
            ChallengerUser = user,
            GymLeader = gym,
            Type = BattleType.GymBattle
        };
        session.InitializeLifecycle(DateTime.UtcNow, BattleStatus.InProgress);
        _context.Add(session);
        await _context.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var timeProvider = new FakeTimeProvider { UtcNow = DateTime.UtcNow };
        var petEffectCatalog = new PetEffectCatalogService(_unitOfWork, timeProvider);
        var service = new ArenaBattleService(
            _context,
            NullLogger<ArenaBattleService>.Instance,
            cache,
            new PetCombatAssetVerifier(_context, petEffectCatalog, timeProvider),
            petEffectCatalog,
            new StaticCombatRulesetCatalogService(),
            new StaticRoomUnlockEvaluator(),
            new StaticRoomUnlockService(),
            timeProvider);

        var action = () => service.StartBattleAsync(session.Id, user.Id);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*snapshot is missing or incomplete*");
        (await _context.BattlePetStates.CountAsync(x => x.BattleSessionId == session.Id))
            .Should().Be(0);
    }

    private static Pet Pet(int id, string name, PetType type, PetRarity rarity) => new()
    {
        Id = id,
        Name = name,
        Type = type,
        Rarity = rarity,
        ImageAssetVersion = 1,
        IsActive = true
    };

    private static BattlePetState Snapshot(UserOwnedPet ownership, Pet pet, int slot) => new()
    {
        UserOwnedPet = ownership,
        PlayerIndex = 1,
        SlotIndex = slot,
        PetIdSnapshot = pet.Id,
        LevelSnapshot = ownership.Level,
        RaritySnapshot = pet.Rarity.ToString().ToUpperInvariant(),
        SnapshotPolicyVersion = PetContextSnapshotPolicy.Version,
        SnapshottedAtUtc = DateTime.UtcNow,
        DisplayName = pet.Name,
        PetType = pet.Type
    };

    private static PetEffectDefinition CloneDefinition(PetEffectDefinition source) => new()
    {
        Code = source.Code,
        DisplayName = source.DisplayName,
        Description = source.Description,
        ConsumerModule = source.ConsumerModule,
        Unit = source.Unit,
        MinimumValue = source.MinimumValue,
        MaximumValue = source.MaximumValue,
        ApplicationOrder = source.ApplicationOrder,
        MissingBehavior = source.MissingBehavior,
        MissingValue = source.MissingValue,
        CreatedAtUtc = source.CreatedAtUtc,
        UpdatedAtUtc = source.UpdatedAtUtc
    };
}
