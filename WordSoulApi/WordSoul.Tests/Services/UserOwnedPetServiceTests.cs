using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M06CrossFunctional")]
public class UserOwnedPetServiceTests
{
    // ─── Deps ──────────────────────────────────────────────────────────────────
    private record Deps(
        Mock<IUnitOfWork>             Uow,
        Mock<IPetRepository>          PetRepo,
        Mock<IItemRepository>         ItemRepo,
        Mock<IUserItemRepository>     UserItemRepo,
        Mock<IUserRepository>         UserRepo,
        Mock<IUserOwnedPetRepository> UserOwnedPetRepo,
        Mock<IActivityLogService>     ActivityLog,
        Mock<IDbContextTransaction>   Transaction);

    // ─── Factory ───────────────────────────────────────────────────────────────
    private static (UserOwnedPetService service, Deps deps) CreateService()
    {
        var uow              = new Mock<IUnitOfWork>();
        var petRepo          = new Mock<IPetRepository>();
        var itemRepo         = new Mock<IItemRepository>();
        var userItemRepo     = new Mock<IUserItemRepository>();
        var userRepo         = new Mock<IUserRepository>();
        var userOwnedPetRepo = new Mock<IUserOwnedPetRepository>();
        var activityLog      = new Mock<IActivityLogService>();
        var transaction      = new Mock<IDbContextTransaction>();

        uow.Setup(u => u.Pet).Returns(petRepo.Object);
        uow.Setup(u => u.Item).Returns(itemRepo.Object);
        uow.Setup(u => u.UserItem).Returns(userItemRepo.Object);
        uow.Setup(u => u.User).Returns(userRepo.Object);
        uow.Setup(u => u.UserOwnedPet).Returns(userOwnedPetRepo.Object);
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
           .ReturnsAsync(1);
        uow.Setup(u => u.BeginTransactionAsync(
                IsolationLevel.Serializable, It.IsAny<CancellationToken>()))
            .ReturnsAsync(transaction.Object);

        activityLog
            .Setup(s => s.CreateActivityLogAsync(
                It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var service = new UserOwnedPetService(
            uow.Object, activityLog.Object,
            new Mock<ILogger<UserOwnedPetService>>().Object);

        return (service, new Deps(
            uow, petRepo, itemRepo, userItemRepo, userRepo, userOwnedPetRepo, activityLog, transaction));
    }

    // ─── Helpers ───────────────────────────────────────────────────────────────
    private static Pet MakePet(int id = 1, string name = "Pikachu") =>
        new Pet { Id = id, Name = name };

    private static User MakeUser(int id = 1) =>
        new User { Id = id, Email = $"u{id}@test.com" };

    private static UserOwnedPet MakeOwnedPet(int userId = 1, int petId = 1, int level = 1, int xp = 0) =>
        new UserOwnedPet
        {
            Id = 9,
            UserId = userId,
            PetId = petId,
            Pet = MakePet(petId),
            Level = level,
            Experience = xp
        };

    private static (UserOwnedPet OwnedPet, UserItem Inventory) SetupEligibleEvolution(Deps deps)
    {
        var owned = MakeOwnedPet(level: 12, xp: 45);
        owned.LifetimeExperience = 2_500;
        owned.Pet!.NextEvolutionId = 2;
        owned.Pet.RequiredLevel = 10;
        var target = MakePet(2, "Raichu");
        target.BaseFormId = 1;
        target.Rarity = PetRarity.Rare;
        var material = new Item { Id = 7, Name = "Evolution Stone", Type = ItemType.Evolution };
        var inventory = new UserItem { Id = 8, UserId = 1, ItemId = 7, Quantity = 4 };
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByIdAsync(1, owned.Id, default)).ReturnsAsync(owned);
        deps.PetRepo.Setup(r => r.GetPetByIdAsync(2, default)).ReturnsAsync(target);
        deps.UserOwnedPetRepo.Setup(r => r.CheckPetOwnedByUserAsync(1, 2, default)).ReturnsAsync(false);
        deps.ItemRepo.Setup(r => r.GetItemAsync(default)).ReturnsAsync([material]);
        deps.UserItemRepo.Setup(r => r.GetUserItemAsync(1, 7, default)).ReturnsAsync(inventory);
        return (owned, inventory);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // AssignPetToUserAsync
    // ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Assign_PetNotFound_ReturnsNull()
    {
        var (service, deps) = CreateService();
        deps.PetRepo
            .Setup(r => r.GetPetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pet?)null);
        deps.UserRepo
            .Setup(r => r.GetUserByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeUser());

        var result = await service.AssignPetToUserAsync(new AssignPetDto { PetId = 99, UserId = 1 });

        result.Should().BeNull();
    }

    [Fact]
    public async Task Assign_UserNotFound_ReturnsNull()
    {
        var (service, deps) = CreateService();
        deps.PetRepo
            .Setup(r => r.GetPetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakePet());
        deps.UserRepo
            .Setup(r => r.GetUserByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var result = await service.AssignPetToUserAsync(new AssignPetDto { PetId = 1, UserId = 99 });

        result.Should().BeNull();
    }

    [Fact]
    public async Task Assign_PetAlreadyOwned_ThrowsArgumentException()
    {
        var (service, deps) = CreateService();
        deps.PetRepo
            .Setup(r => r.GetPetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakePet());
        deps.UserRepo
            .Setup(r => r.GetUserByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeUser());
        deps.UserOwnedPetRepo
            .Setup(r => r.CheckPetOwnedByUserAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var act = () => service.AssignPetToUserAsync(new AssignPetDto { PetId = 1, UserId = 1 });

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task Assign_Success_ReturnsDtoWithCorrectFields()
    {
        var (service, deps) = CreateService();
        deps.PetRepo
            .Setup(r => r.GetPetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakePet(id: 5, name: "Charmander"));
        deps.UserRepo
            .Setup(r => r.GetUserByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeUser(id: 2));
        deps.UserOwnedPetRepo
            .Setup(r => r.CheckPetOwnedByUserAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        deps.UserOwnedPetRepo
            .Setup(r => r.CreateUserOwnedPetAsync(It.IsAny<UserOwnedPet>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await service.AssignPetToUserAsync(
            new AssignPetDto { PetId = 5, UserId = 2, InitialLevel = 3, IsActive = true });

        result.Should().NotBeNull();
        result!.PetId.Should().Be(5);
        result.UserId.Should().Be(2);
        result.Level.Should().Be(3);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // GrantPetAsync
    // ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Grant_AlreadyOwned_DefersDuplicatePolicyWithoutBonus()
    {
        var (service, deps) = CreateService();
        var owned = MakeOwnedPet(userId: 1, petId: 10);
        owned.Id = 7;
        owned.Pet = new Pet { Id = 10, Name = "Pikachu", Rarity = PetRarity.Rare };
        deps.UserOwnedPetRepo
            .Setup(r => r.GetUserOwnedPetByUserAndPetIdAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(owned);

        var (alreadyOwned, isSuccess, bonusXp) = await service.GrantPetAsync(1, 10, 0.8);

        alreadyOwned.Should().BeTrue();
        isSuccess.Should().BeFalse();
        bonusXp.Should().Be(0);
        deps.UserOwnedPetRepo.Verify(r => r.AddDuplicateClaimAsync(
            It.Is<PetDuplicateClaim>(c => c.StarUnits == 3 && c.GrowthMaterialAmount == 35),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Grant_CatchFails_ReturnsFail()
    {
        var (service, deps) = CreateService();
        deps.UserOwnedPetRepo
            .Setup(r => r.CheckPetOwnedByUserAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var (alreadyOwned, isSuccess, bonusXp) = await service.GrantPetAsync(1, 10, catchRate: 0.0);

        alreadyOwned.Should().BeFalse();
        isSuccess.Should().BeFalse();
        bonusXp.Should().Be(0);
    }

    [Fact]
    public async Task Grant_CatchSucceeds_NoActivePet_NewPetSetToActive()
    {
        var (service, deps) = CreateService();
        deps.UserOwnedPetRepo
            .Setup(r => r.CheckPetOwnedByUserAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        deps.UserOwnedPetRepo
            .Setup(r => r.GetActivePetByUserIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pet?)null);
        deps.UserOwnedPetRepo
            .Setup(r => r.CreateUserOwnedPetAsync(It.IsAny<UserOwnedPet>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        deps.PetRepo
            .Setup(r => r.GetPetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakePet());

        var (alreadyOwned, isSuccess, bonusXp) = await service.GrantPetAsync(1, 10, catchRate: 1.0);

        alreadyOwned.Should().BeFalse();
        isSuccess.Should().BeTrue();
        bonusXp.Should().Be(0);
        deps.UserOwnedPetRepo.Verify(
            r => r.CreateUserOwnedPetAsync(
                It.Is<UserOwnedPet>(p => p.IsActive == true), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Grant_CatchSucceeds_HasActivePet_NewPetSetToInactive()
    {
        var (service, deps) = CreateService();
        deps.UserOwnedPetRepo
            .Setup(r => r.CheckPetOwnedByUserAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        deps.UserOwnedPetRepo
            .Setup(r => r.GetActivePetByUserIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakePet(id: 99));   // user already has an active pet
        deps.UserOwnedPetRepo
            .Setup(r => r.CreateUserOwnedPetAsync(It.IsAny<UserOwnedPet>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        deps.PetRepo
            .Setup(r => r.GetPetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakePet());

        var (_, isSuccess, _) = await service.GrantPetAsync(1, 10, catchRate: 1.0);

        isSuccess.Should().BeTrue();
        deps.UserOwnedPetRepo.Verify(
            r => r.CreateUserOwnedPetAsync(
                It.Is<UserOwnedPet>(p => p.IsActive == false), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Grant_ReplayWithSameFingerprint_ReturnsStoredOutcomeWithoutCreatingOwnership()
    {
        var (service, deps) = CreateService();
        var fingerprint = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes("1|10|1"))).ToLowerInvariant();
        deps.UserOwnedPetRepo
            .Setup(r => r.GetAcquisitionOperationAsync("M03", "session:42", default))
            .ReturnsAsync(new PetAcquisitionOperation
            {
                SourceModule = "M03",
                ReferenceEventId = "session:42",
                RequestFingerprint = fingerprint,
                OutcomeCode = "GRANTED"
            });

        var result = await service.GrantPetAsync(1, 10, 1, "M03", "session:42");

        result.IsSuccess.Should().BeTrue();
        deps.UserOwnedPetRepo.Verify(
            r => r.CreateUserOwnedPetAsync(It.IsAny<UserOwnedPet>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Grant_ReusedOperationWithDifferentPayload_ThrowsConflict()
    {
        var (service, deps) = CreateService();
        deps.UserOwnedPetRepo
            .Setup(r => r.GetAcquisitionOperationAsync("M03", "session:42", default))
            .ReturnsAsync(new PetAcquisitionOperation
            {
                SourceModule = "M03",
                ReferenceEventId = "session:42",
                RequestFingerprint = new string('a', 64),
                OutcomeCode = "GRANTED"
            });

        var act = () => service.GrantPetAsync(1, 10, 1, "M03", "session:42");

        await act.Should().ThrowAsync<PetAcquisitionIdempotencyException>();
    }

    [Fact]
    public async Task ResolveDuplicate_StarProgress_WritesLedgerAndResolvesClaim()
    {
        var (service, deps) = CreateService();
        var claim = MakeClaim("UNCOMMON", 2, 20);
        var owned = MakeOwnedPet();
        owned.Id = claim.UserOwnedPetId;
        deps.UserOwnedPetRepo.Setup(r => r.GetDuplicateClaimAsync(claim.Id, default)).ReturnsAsync(claim);
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByUserAndPetIdAsync(1, 1, default)).ReturnsAsync(owned);

        var result = await service.ResolveDuplicatePetAsync(1, claim.Id,
            new ResolvePetDuplicateDto { ResolutionOperationId = Guid.NewGuid(), Action = "star_progress" });

        result.Action.Should().Be("STAR_PROGRESS");
        result.Amount.Should().Be(2);
        result.StarLevelBefore.Should().Be(1);
        result.StarLevelAfter.Should().Be(1);
        owned.StarProgress.Should().Be(2);
        owned.AssetVersion.Should().Be(2);
        claim.State.Should().Be("RESOLVED");
        deps.UserOwnedPetRepo.Verify(r => r.AddDuplicateLedgerEntryAsync(
            It.Is<PetDuplicateLedgerEntry>(x => x.ClaimId == claim.Id && x.AfterValue == 2), default), Times.Once);
    }

    [Fact]
    public async Task ResolveDuplicate_KeepVariant_CreatesCollectionIdentity()
    {
        var (service, deps) = CreateService();
        var claim = MakeClaim("COMMON", 1, 10);
        var owned = MakeOwnedPet();
        owned.Id = claim.UserOwnedPetId;
        deps.UserOwnedPetRepo.Setup(r => r.GetDuplicateClaimAsync(claim.Id, default)).ReturnsAsync(claim);
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByUserAndPetIdAsync(1, 1, default)).ReturnsAsync(owned);
        deps.UserOwnedPetRepo.Setup(r => r.CountVariantsAsync(owned.Id, default)).ReturnsAsync(1);

        var result = await service.ResolveDuplicatePetAsync(1, claim.Id,
            new ResolvePetDuplicateDto { ResolutionOperationId = Guid.NewGuid(), Action = "KEEP_VARIANT" });

        result.AfterValue.Should().Be(2);
        deps.UserOwnedPetRepo.Verify(r => r.AddVariantAsync(
            It.Is<OwnedPetVariant>(x => x.ClaimId == claim.Id && x.VariantNumber == 2), default), Times.Once);
    }

    [Fact]
    public async Task ResolveDuplicate_GrowthMaterial_UpdatesBalance()
    {
        var (service, deps) = CreateService();
        var claim = MakeClaim("RARE", 3, 35);
        var owned = MakeOwnedPet();
        owned.Id = claim.UserOwnedPetId;
        var balance = new PetGrowthMaterialBalance { UserId = 1, Quantity = 5 };
        deps.UserOwnedPetRepo.Setup(r => r.GetDuplicateClaimAsync(claim.Id, default)).ReturnsAsync(claim);
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByUserAndPetIdAsync(1, 1, default)).ReturnsAsync(owned);
        deps.UserOwnedPetRepo.Setup(r => r.GetDailyGrowthMaterialIssuedAsync(1, It.IsAny<DateTime>(), default)).ReturnsAsync(100);
        deps.UserOwnedPetRepo.Setup(r => r.GetGrowthMaterialBalanceAsync(1, default)).ReturnsAsync(balance);

        var result = await service.ResolveDuplicatePetAsync(1, claim.Id,
            new ResolvePetDuplicateDto { ResolutionOperationId = Guid.NewGuid(), Action = "GROWTH_MATERIAL" });

        result.BeforeValue.Should().Be(5);
        result.AfterValue.Should().Be(40);
        balance.Quantity.Should().Be(40);
    }

    [Fact]
    public async Task ResolveDuplicate_Replay_ReturnsStoredLedgerWithoutApplyingAgain()
    {
        var (service, deps) = CreateService();
        var claimId = Guid.NewGuid();
        var operationId = Guid.NewGuid();
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"1|{claimId:D}|KEEP_VARIANT|M06-PET-DUPLICATE-POLICY-1.0"))).ToLowerInvariant();
        deps.UserOwnedPetRepo.Setup(r => r.GetDuplicateLedgerByOperationAsync(operationId, default))
            .ReturnsAsync(new PetDuplicateLedgerEntry
            {
                ClaimId = claimId, ResolutionOperationId = operationId, UserId = 1, PetId = 1,
                RequestFingerprint = fingerprint, Action = "KEEP_VARIANT", UnitCode = "PET_VARIANT",
                Amount = 1, BeforeValue = 0, AfterValue = 1, PolicyVersion = "M06-PET-DUPLICATE-POLICY-1.0"
            });

        var result = await service.ResolveDuplicatePetAsync(1, claimId,
            new ResolvePetDuplicateDto { ResolutionOperationId = operationId, Action = "KEEP_VARIANT" });

        result.AfterValue.Should().Be(1);
        deps.UserOwnedPetRepo.Verify(r => r.AddVariantAsync(It.IsAny<OwnedPetVariant>(), default), Times.Never);
        deps.Uow.Verify(r => r.SaveChangesAsync(default), Times.Never);
    }

    private static PetDuplicateClaim MakeClaim(string rarity, int starUnits, int material) => new()
    {
        AcquisitionOperationId = Guid.NewGuid(),
        UserId = 1,
        PetId = 1,
        UserOwnedPetId = 9,
        RaritySnapshot = rarity,
        StarLevelSnapshot = 1,
        StarUnits = starUnits,
        GrowthMaterialAmount = material
    };

    // ──────────────────────────────────────────────────────────────────────────
    // AwardPetExperienceAsync
    // ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task AwardExperience_PetNotOwned_ThrowsKeyNotFoundException()
    {
        var (service, deps) = CreateService();
        deps.UserOwnedPetRepo
            .Setup(r => r.GetUserOwnedPetByIdAsync(1, 10, default))
            .ReturnsAsync((UserOwnedPet?)null);

        var act = () => service.AwardPetExperienceAsync(1, 10, 50, "M03", "session:1");

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task AwardExperience_BelowThreshold_WritesLedgerWithoutLevelUp()
    {
        var (service, deps) = CreateService();
        var owned = MakeOwnedPet(xp: 0, level: 1);
        deps.UserOwnedPetRepo
            .Setup(r => r.GetUserOwnedPetByIdAsync(1, owned.Id, default))
            .ReturnsAsync(owned);

        var result = await service.AwardPetExperienceAsync(1, owned.Id, 50, "M03", "session:1");

        result.IsLevelUp.Should().BeFalse();
        result.IsEvolved.Should().BeFalse();
        result.Experience.Should().Be(50);
        result.Level.Should().Be(1);
        result.LifetimeExperience.Should().Be(50);
        result.PolicyVersion.Should().Be(PetLevelPolicy.Version);
        owned.AssetVersion.Should().Be(2);
        deps.UserOwnedPetRepo.Verify(r => r.AddExperienceLedgerAsync(
            It.Is<PetExperienceLedgerEntry>(x => x.ExperienceAwarded == 50 && x.ExperienceAfter == 50), default),
            Times.Once);
    }

    [Fact]
    public async Task AwardExperience_MultipleLevels_PreservesRemainderAndDoesNotEvolve()
    {
        var (service, deps) = CreateService();
        var owned = MakeOwnedPet(xp: 90, level: 1);
        owned.Pet!.NextEvolutionId = 2;
        owned.Pet.RequiredLevel = 2;
        deps.UserOwnedPetRepo
            .Setup(r => r.GetUserOwnedPetByIdAsync(1, owned.Id, default))
            .ReturnsAsync(owned);

        var result = await service.AwardPetExperienceAsync(1, owned.Id, 260, "M03", "session:2");

        result.Should().NotBeNull();
        result.IsLevelUp.Should().BeTrue();
        result.LevelsGained.Should().Be(2);
        result.IsEvolved.Should().BeFalse();
        result.PetId.Should().Be(1);
        result.Level.Should().Be(3);
        result.Experience.Should().Be(125);
    }

    [Fact]
    public async Task AwardExperience_RarePetUsesVersionedRarityThreshold()
    {
        var (service, deps) = CreateService();
        var owned = MakeOwnedPet();
        owned.Pet!.Rarity = PetRarity.Rare;
        deps.UserOwnedPetRepo
            .Setup(r => r.GetUserOwnedPetByIdAsync(1, owned.Id, default))
            .ReturnsAsync(owned);

        var result = await service.AwardPetExperienceAsync(1, owned.Id, 124, "M03", "session:3");

        result.Level.Should().Be(1);
        result.Experience.Should().Be(124);
        result.NextLevelExperienceRequired.Should().Be(125);
    }

    [Fact]
    public async Task AwardExperience_Replay_ReturnsStoredResultWithoutMutation()
    {
        var (service, deps) = CreateService();
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"1|9|50|{PetLevelPolicy.Version}"))).ToLowerInvariant();
        deps.UserOwnedPetRepo.Setup(r => r.GetExperienceLedgerAsync("M03", "session:4", default))
            .ReturnsAsync(new PetExperienceLedgerEntry
            {
                UserId = 1, UserOwnedPetId = 9, PetIdSnapshot = 1, SourceModule = "M03",
                ReferenceEventId = "session:4", RequestFingerprint = fingerprint,
                PolicyVersion = PetLevelPolicy.Version, ExperienceAwarded = 50,
                LevelBefore = 1, LevelAfter = 1, ExperienceBefore = 0, ExperienceAfter = 50,
                LifetimeExperienceAfter = 50, NextLevelExperienceRequired = 100
            });

        var result = await service.AwardPetExperienceAsync(1, 9, 50, "m03", "session:4");

        result.Experience.Should().Be(50);
        deps.UserOwnedPetRepo.Verify(r => r.UpdateUserOwnedPetAsync(It.IsAny<UserOwnedPet>(), default), Times.Never);
        deps.Uow.Verify(r => r.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task AwardExperience_ReusedReferenceWithDifferentPayload_ThrowsConflict()
    {
        var (service, deps) = CreateService();
        deps.UserOwnedPetRepo.Setup(r => r.GetExperienceLedgerAsync("M03", "session:5", default))
            .ReturnsAsync(new PetExperienceLedgerEntry
            {
                UserId = 1, UserOwnedPetId = 9, PetIdSnapshot = 1, SourceModule = "M03",
                ReferenceEventId = "session:5", RequestFingerprint = new string('a', 64),
                PolicyVersion = PetLevelPolicy.Version
            });

        var act = () => service.AwardPetExperienceAsync(1, 9, 50, "M03", "session:5");

        await act.Should().ThrowAsync<PetExperienceIdempotencyException>();
    }

    [Fact]
    public async Task AwardExperience_AtMaximumLevel_PreservesAllExperience()
    {
        var (service, deps) = CreateService();
        var owned = MakeOwnedPet(level: PetLevelPolicy.MaximumLevel, xp: 25);
        owned.LifetimeExperience = 10_000;
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByIdAsync(1, owned.Id, default)).ReturnsAsync(owned);

        var result = await service.AwardPetExperienceAsync(1, owned.Id, 500, "M03", "session:6");

        result.Level.Should().Be(PetLevelPolicy.MaximumLevel);
        result.Experience.Should().Be(525);
        result.LifetimeExperience.Should().Be(10_500);
        result.NextLevelExperienceRequired.Should().BeNull();
    }

    // ──────────────────────────────────────────────────────────────────────────
    // PreviewPetEvolutionAsync
    // ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task PreviewEvolution_NotOwner_ReturnsNotFoundWithoutReadingInventory()
    {
        var (service, deps) = CreateService();
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByIdAsync(1, 9, default))
            .ReturnsAsync((UserOwnedPet?)null);

        var act = () => service.PreviewPetEvolutionAsync(1, 9);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        deps.ItemRepo.Verify(r => r.GetItemAsync(default), Times.Never);
        deps.Uow.Verify(r => r.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task PreviewEvolution_Eligible_ReturnsTargetCostAndPreservedProgressWithoutMutation()
    {
        var (service, deps) = CreateService();
        var owned = MakeOwnedPet(level: 12, xp: 45);
        owned.LifetimeExperience = 2_500;
        owned.Pet!.NextEvolutionId = 2;
        owned.Pet.RequiredLevel = 10;
        var target = MakePet(2, "Raichu");
        target.BaseFormId = 1;
        target.Rarity = PetRarity.Rare;
        var material = new Item { Id = 7, Name = "Evolution Stone", Type = ItemType.Evolution };
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByIdAsync(1, owned.Id, default)).ReturnsAsync(owned);
        deps.PetRepo.Setup(r => r.GetPetByIdAsync(2, default)).ReturnsAsync(target);
        deps.UserOwnedPetRepo.Setup(r => r.CheckPetOwnedByUserAsync(1, 2, default)).ReturnsAsync(false);
        deps.ItemRepo.Setup(r => r.GetItemAsync(default)).ReturnsAsync([material]);
        deps.UserItemRepo.Setup(r => r.GetUserItemAsync(1, 7, default))
            .ReturnsAsync(new UserItem { UserId = 1, ItemId = 7, Quantity = 4 });

        var result = await service.PreviewPetEvolutionAsync(1, owned.Id);

        result.CanEvolve.Should().BeTrue();
        result.Blockers.Should().BeEmpty();
        result.TargetPetId.Should().Be(2);
        result.Cost.RequiredQuantity.Should().Be(3);
        result.Cost.AvailableQuantity.Should().Be(4);
        result.Cost.WillDebitOnCommit.Should().BeFalse();
        result.CurrentLevel.Should().Be(12);
        result.ExperienceAfter.Should().Be(45);
        result.LifetimeExperienceAfter.Should().Be(2_500);
        result.PreviewDigest.Should().HaveLength(64);
        result.PolicyVersion.Should().Be(PetEvolutionPolicy.Version);
        deps.Uow.Verify(r => r.SaveChangesAsync(default), Times.Never);
        deps.UserItemRepo.Verify(r => r.UpdateUserItemAsync(It.IsAny<UserItem>(), default), Times.Never);
        deps.UserOwnedPetRepo.Verify(r => r.UpdateUserOwnedPetAsync(It.IsAny<UserOwnedPet>(), default), Times.Never);
    }

    [Fact]
    public async Task PreviewEvolution_LowLevelAndInsufficientMaterial_ReturnsBothBlockers()
    {
        var (service, deps) = CreateService();
        var owned = MakeOwnedPet(level: 4);
        owned.Pet!.NextEvolutionId = 2;
        owned.Pet.RequiredLevel = 10;
        var target = MakePet(2, "Raichu");
        target.BaseFormId = 1;
        target.Rarity = PetRarity.Epic;
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByIdAsync(1, owned.Id, default)).ReturnsAsync(owned);
        deps.PetRepo.Setup(r => r.GetPetByIdAsync(2, default)).ReturnsAsync(target);
        deps.ItemRepo.Setup(r => r.GetItemAsync(default)).ReturnsAsync(
            [new Item { Id = 7, Name = "Evolution Stone", Type = ItemType.Evolution }]);
        deps.UserItemRepo.Setup(r => r.GetUserItemAsync(1, 7, default))
            .ReturnsAsync(new UserItem { UserId = 1, ItemId = 7, Quantity = 2 });

        var result = await service.PreviewPetEvolutionAsync(1, owned.Id);

        result.CanEvolve.Should().BeFalse();
        result.Blockers.Should().Contain(["EVOLUTION_LEVEL_TOO_LOW", "INSUFFICIENT_EVOLUTION_MATERIAL"]);
        result.Cost.RequiredQuantity.Should().Be(5);
    }

    [Fact]
    public async Task PreviewEvolution_InvalidTargetAndExistingOwnership_FailsClosed()
    {
        var (service, deps) = CreateService();
        var owned = MakeOwnedPet(level: 20);
        owned.Pet!.NextEvolutionId = 2;
        owned.Pet.RequiredLevel = 10;
        var target = MakePet(2, "Other Family");
        target.BaseFormId = 99;
        target.IsActive = false;
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByIdAsync(1, owned.Id, default)).ReturnsAsync(owned);
        deps.PetRepo.Setup(r => r.GetPetByIdAsync(2, default)).ReturnsAsync(target);
        deps.UserOwnedPetRepo.Setup(r => r.CheckPetOwnedByUserAsync(1, 2, default)).ReturnsAsync(true);
        deps.ItemRepo.Setup(r => r.GetItemAsync(default)).ReturnsAsync(
            [new Item { Id = 7, Name = "Evolution Stone", Type = ItemType.Evolution }]);
        deps.UserItemRepo.Setup(r => r.GetUserItemAsync(1, 7, default))
            .ReturnsAsync(new UserItem { UserId = 1, ItemId = 7, Quantity = 99 });

        var result = await service.PreviewPetEvolutionAsync(1, owned.Id);

        result.CanEvolve.Should().BeFalse();
        result.Blockers.Should().Contain([
            "EVOLUTION_TARGET_INACTIVE",
            "EVOLUTION_FAMILY_MISMATCH",
            "EVOLUTION_TARGET_ALREADY_OWNED"]);
    }

    [Fact]
    public async Task PreviewEvolution_AmbiguousEvolutionItemConfiguration_FailsClosed()
    {
        var (service, deps) = CreateService();
        var owned = MakeOwnedPet(level: 10);
        owned.Pet!.NextEvolutionId = 2;
        owned.Pet.RequiredLevel = 10;
        var target = MakePet(2, "Raichu");
        target.BaseFormId = 1;
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByIdAsync(1, owned.Id, default)).ReturnsAsync(owned);
        deps.PetRepo.Setup(r => r.GetPetByIdAsync(2, default)).ReturnsAsync(target);
        deps.ItemRepo.Setup(r => r.GetItemAsync(default)).ReturnsAsync([
            new Item { Id = 7, Name = "Stone A", Type = ItemType.Evolution },
            new Item { Id = 8, Name = "Stone B", Type = ItemType.Evolution }
        ]);

        var result = await service.PreviewPetEvolutionAsync(1, owned.Id);

        result.CanEvolve.Should().BeFalse();
        result.Blockers.Should().Contain("EVOLUTION_ITEM_CONFIG_AMBIGUOUS");
        result.Cost.ItemId.Should().BeNull();
        deps.UserItemRepo.Verify(r => r.GetUserItemAsync(It.IsAny<int>(), It.IsAny<int>(), default), Times.Never);
    }

    [Fact]
    public async Task EvolvePet_Eligible_CommitsDebitFormChangeAndImmutableHistoryTogether()
    {
        var (service, deps) = CreateService();
        var (owned, inventory) = SetupEligibleEvolution(deps);
        var preview = await service.PreviewPetEvolutionAsync(1, owned.Id);
        var operationId = Guid.NewGuid();

        var result = await service.EvolvePetAsync(1, owned.Id, new EvolvePetRequestDto
        {
            EvolutionOperationId = operationId,
            PreviewDigest = preview.PreviewDigest
        });

        result.EvolutionOperationId.Should().Be(operationId);
        result.FromPetId.Should().Be(1);
        result.ToPetId.Should().Be(2);
        result.MaterialBefore.Should().Be(4);
        result.MaterialAfter.Should().Be(1);
        result.Level.Should().Be(12);
        result.Experience.Should().Be(45);
        result.LifetimeExperience.Should().Be(2_500);
        owned.PetId.Should().Be(2);
        owned.AssetVersion.Should().Be(2);
        inventory.Quantity.Should().Be(1);
        deps.UserOwnedPetRepo.Verify(r => r.AddEvolutionOperationAsync(
            It.Is<PetEvolutionOperation>(x =>
                x.Id == operationId && x.FromPetId == 1 && x.ToPetId == 2 &&
                x.MaterialBefore == 4 && x.MaterialAfter == 1 && x.LevelSnapshot == 12), default),
            Times.Once);
        deps.Uow.Verify(r => r.SaveChangesAsync(default), Times.Once);
        deps.Transaction.Verify(r => r.CommitAsync(default), Times.Once);
    }

    [Fact]
    public async Task EvolvePet_ExactReplay_ReturnsStoredResultWithoutDebitingAgain()
    {
        var (service, deps) = CreateService();
        var operationId = Guid.NewGuid();
        var digest = new string('a', 64);
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"1|9|{operationId:D}|{digest}|{PetEvolutionPolicy.Version}"))).ToLowerInvariant();
        deps.UserOwnedPetRepo.Setup(r => r.GetEvolutionOperationAsync(operationId, default))
            .ReturnsAsync(new PetEvolutionOperation
            {
                Id = operationId, UserId = 1, UserOwnedPetId = 9, FromPetId = 1, ToPetId = 2,
                EvolutionItemId = 7, MaterialQuantity = 3, MaterialBefore = 4, MaterialAfter = 1,
                LevelSnapshot = 12, ExperienceSnapshot = 45, LifetimeExperienceSnapshot = 2_500,
                PreviewDigest = digest, RequestFingerprint = fingerprint,
                PolicyVersion = PetEvolutionPolicy.Version
            });

        var result = await service.EvolvePetAsync(1, 9, new EvolvePetRequestDto
        {
            EvolutionOperationId = operationId,
            PreviewDigest = digest
        });

        result.ToPetId.Should().Be(2);
        result.MaterialAfter.Should().Be(1);
        deps.UserItemRepo.Verify(r => r.UpdateUserItemAsync(It.IsAny<UserItem>(), default), Times.Never);
        deps.UserOwnedPetRepo.Verify(r => r.UpdateUserOwnedPetAsync(It.IsAny<UserOwnedPet>(), default), Times.Never);
        deps.Uow.Verify(r => r.SaveChangesAsync(default), Times.Never);
        deps.Transaction.Verify(r => r.CommitAsync(default), Times.Once);
    }

    [Fact]
    public async Task EvolvePet_ReusedOperationWithDifferentPayload_RollsBackConflict()
    {
        var (service, deps) = CreateService();
        var operationId = Guid.NewGuid();
        deps.UserOwnedPetRepo.Setup(r => r.GetEvolutionOperationAsync(operationId, default))
            .ReturnsAsync(new PetEvolutionOperation
            {
                Id = operationId, UserId = 1, UserOwnedPetId = 9, FromPetId = 1, ToPetId = 2,
                EvolutionItemId = 7, PreviewDigest = new string('a', 64),
                RequestFingerprint = new string('b', 64), PolicyVersion = PetEvolutionPolicy.Version
            });

        var act = () => service.EvolvePetAsync(1, 9, new EvolvePetRequestDto
        {
            EvolutionOperationId = operationId,
            PreviewDigest = new string('a', 64)
        });

        await act.Should().ThrowAsync<PetEvolutionIdempotencyException>();
        deps.Transaction.Verify(r => r.RollbackAsync(default), Times.Once);
        deps.Uow.Verify(r => r.ClearTrackedChanges(), Times.Once);
    }

    [Fact]
    public async Task EvolvePet_StalePreview_DoesNotDebitOrChangeOwnership()
    {
        var (service, deps) = CreateService();
        var (owned, inventory) = SetupEligibleEvolution(deps);

        var act = () => service.EvolvePetAsync(1, owned.Id, new EvolvePetRequestDto
        {
            EvolutionOperationId = Guid.NewGuid(),
            PreviewDigest = new string('f', 64)
        });

        await act.Should().ThrowAsync<PetEvolutionEligibilityException>();
        owned.PetId.Should().Be(1);
        inventory.Quantity.Should().Be(4);
        deps.Uow.Verify(r => r.SaveChangesAsync(default), Times.Never);
        deps.Transaction.Verify(r => r.RollbackAsync(default), Times.Once);
    }

    [Fact]
    public async Task EvolvePet_SaveFailure_RollsBackAndClearsTrackedState()
    {
        var (service, deps) = CreateService();
        var (owned, _) = SetupEligibleEvolution(deps);
        var preview = await service.PreviewPetEvolutionAsync(1, owned.Id);
        deps.Uow.Setup(r => r.SaveChangesAsync(default)).ThrowsAsync(new InvalidOperationException("write failed"));

        var act = () => service.EvolvePetAsync(1, owned.Id, new EvolvePetRequestDto
        {
            EvolutionOperationId = Guid.NewGuid(),
            PreviewDigest = preview.PreviewDigest
        });

        await act.Should().ThrowAsync<InvalidOperationException>();
        deps.Transaction.Verify(r => r.RollbackAsync(default), Times.Once);
        deps.Uow.Verify(r => r.ClearTrackedChanges(), Times.Once);
        deps.Transaction.Verify(r => r.CommitAsync(default), Times.Never);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // SelectActivePetAsync
    // ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task SelectActive_PetNotOwned_RollsBack()
    {
        var (service, deps) = CreateService();
        deps.UserOwnedPetRepo
            .Setup(r => r.GetUserOwnedPetByIdAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserOwnedPet?)null);

        var act = () => service.SelectActivePetAsync(1, 10, new SelectActivePetRequestDto
        {
            SelectionOperationId = Guid.NewGuid()
        });

        await act.Should().ThrowAsync<KeyNotFoundException>();
        deps.Transaction.Verify(x => x.RollbackAsync(default), Times.Once);
        deps.Uow.Verify(x => x.ClearTrackedChanges(), Times.Once);
    }

    [Fact]
    public async Task SelectActive_Success_SwapsPetsAndWritesHistoryAtomically()
    {
        var (service, deps) = CreateService();
        var target    = MakeOwnedPet(userId: 1, petId: 5);
        var otherPet  = MakeOwnedPet(userId: 1, petId: 3);
        target.Id = 15;
        otherPet.Id = 13;
        otherPet.IsActive = true;

        deps.UserOwnedPetRepo
            .Setup(r => r.GetUserOwnedPetByIdAsync(1, 15, It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);
        deps.UserOwnedPetRepo
            .Setup(r => r.GetAllUserOwnedPetByUserIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserOwnedPet> { otherPet, target }.AsEnumerable());
        deps.UserOwnedPetRepo
            .Setup(r => r.UpdateUserOwnedPetAsync(It.IsAny<UserOwnedPet>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        PetActiveSelectionOperation? history = null;
        deps.UserOwnedPetRepo
            .Setup(r => r.AddActiveSelectionOperationAsync(
                It.IsAny<PetActiveSelectionOperation>(), It.IsAny<CancellationToken>()))
            .Callback<PetActiveSelectionOperation, CancellationToken>((x, _) => history = x)
            .Returns(Task.CompletedTask);

        var operationId = Guid.NewGuid();
        var result = await service.SelectActivePetAsync(1, 15, new SelectActivePetRequestDto
        {
            SelectionOperationId = operationId
        });

        result.SelectionOperationId.Should().Be(operationId);
        result.UserOwnedPetId.Should().Be(15);
        result.PetId.Should().Be(5);
        result.PreviousUserOwnedPetId.Should().Be(13);
        result.PreviousPetId.Should().Be(3);
        result.Changed.Should().BeTrue();
        result.PolicyVersion.Should().Be("M06-ACTIVE-PET-SELECTION-1.0");
        otherPet.IsActive.Should().BeFalse();
        target.IsActive.Should().BeTrue();
        history.Should().NotBeNull();
        deps.Uow.Verify(x => x.SaveChangesAsync(default), Times.Exactly(2));
        deps.Transaction.Verify(x => x.CommitAsync(default), Times.Once);
    }

    [Fact]
    public async Task SelectActive_SamePet_RecordsAuditableNoOpWithoutUpdatingProjection()
    {
        var (service, deps) = CreateService();
        var target = MakeOwnedPet(userId: 1, petId: 5);
        target.Id = 15;
        target.IsActive = true;
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByIdAsync(1, 15, default)).ReturnsAsync(target);
        deps.UserOwnedPetRepo.Setup(r => r.GetAllUserOwnedPetByUserIdAsync(1, default))
            .ReturnsAsync([target]);

        var result = await service.SelectActivePetAsync(1, 15, new SelectActivePetRequestDto
        {
            SelectionOperationId = Guid.NewGuid()
        });

        result.Changed.Should().BeFalse();
        result.PreviousUserOwnedPetId.Should().Be(15);
        deps.UserOwnedPetRepo.Verify(
            r => r.UpdateUserOwnedPetAsync(It.IsAny<UserOwnedPet>(), default), Times.Never);
        deps.UserOwnedPetRepo.Verify(
            r => r.AddActiveSelectionOperationAsync(It.IsAny<PetActiveSelectionOperation>(), default), Times.Once);
    }

    [Fact]
    public async Task SelectActive_ExactReplay_ReturnsStoredResultWithoutMutation()
    {
        var (service, deps) = CreateService();
        var operationId = Guid.NewGuid();
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            "user=1|ownership=15|policy=M06-ACTIVE-PET-SELECTION-1.0")));
        deps.UserOwnedPetRepo.Setup(r => r.GetActiveSelectionOperationAsync(operationId, default))
            .ReturnsAsync(new PetActiveSelectionOperation
            {
                Id = operationId,
                UserId = 1,
                UserOwnedPetId = 15,
                PetIdSnapshot = 5,
                PreviousUserOwnedPetId = 13,
                PreviousPetIdSnapshot = 3,
                Changed = true,
                RequestFingerprint = fingerprint,
                PolicyVersion = "M06-ACTIVE-PET-SELECTION-1.0"
            });

        var result = await service.SelectActivePetAsync(1, 15, new SelectActivePetRequestDto
        {
            SelectionOperationId = operationId
        });

        result.PetId.Should().Be(5);
        result.PreviousPetId.Should().Be(3);
        deps.Uow.Verify(x => x.SaveChangesAsync(default), Times.Never);
        deps.UserOwnedPetRepo.Verify(
            r => r.GetUserOwnedPetByIdAsync(It.IsAny<int>(), It.IsAny<int>(), default), Times.Never);
    }

    [Fact]
    public async Task SelectActive_OperationReusedForDifferentOwnership_ThrowsConflict()
    {
        var (service, deps) = CreateService();
        var operationId = Guid.NewGuid();
        deps.UserOwnedPetRepo.Setup(r => r.GetActiveSelectionOperationAsync(operationId, default))
            .ReturnsAsync(new PetActiveSelectionOperation
            {
                Id = operationId,
                UserId = 1,
                UserOwnedPetId = 14,
                PetIdSnapshot = 4,
                RequestFingerprint = new string('0', 64),
                PolicyVersion = "M06-ACTIVE-PET-SELECTION-1.0"
            });

        var act = () => service.SelectActivePetAsync(1, 15, new SelectActivePetRequestDto
        {
            SelectionOperationId = operationId
        });

        await act.Should().ThrowAsync<PetActiveSelectionIdempotencyException>();
        deps.Transaction.Verify(x => x.RollbackAsync(default), Times.Once);
    }

    [Fact]
    public async Task SelectActive_MultipleLegacyActivePets_FailsClosedWithoutRepairingSilently()
    {
        var (service, deps) = CreateService();
        var target = MakeOwnedPet(userId: 1, petId: 5);
        target.Id = 15;
        target.IsActive = true;
        var other = MakeOwnedPet(userId: 1, petId: 3);
        other.Id = 13;
        other.IsActive = true;
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByIdAsync(1, 15, default)).ReturnsAsync(target);
        deps.UserOwnedPetRepo.Setup(r => r.GetAllUserOwnedPetByUserIdAsync(1, default))
            .ReturnsAsync([target, other]);

        var act = () => service.SelectActivePetAsync(1, 15, new SelectActivePetRequestDto
        {
            SelectionOperationId = Guid.NewGuid()
        });

        await act.Should().ThrowAsync<PetActiveSelectionStateException>();
        target.IsActive.Should().BeTrue();
        other.IsActive.Should().BeTrue();
        deps.Uow.Verify(x => x.SaveChangesAsync(default), Times.Never);
    }

    // Pet collection preferences

    [Fact]
    public async Task GetCollection_ReturnsStableManualOrderAndRevision()
    {
        var (service, deps) = CreateService();
        var first = MakeOwnedPet(userId: 1, petId: 3);
        first.Id = 13;
        first.CollectionPosition = 1;
        first.IsActive = true;
        var second = MakeOwnedPet(userId: 1, petId: 5);
        second.Id = 15;
        second.CollectionPosition = 0;
        second.IsFavorite = true;
        deps.UserOwnedPetRepo.Setup(r => r.GetCollectionStateAsync(1, default))
            .ReturnsAsync(new PetCollectionState { UserId = 1, Revision = 7 });
        deps.UserOwnedPetRepo.Setup(r => r.GetAllUserOwnedPetByUserIdAsync(1, default))
            .ReturnsAsync([first, second]);

        var result = await service.GetCollectionAsync(1);

        result.Revision.Should().Be(7);
        result.PolicyVersion.Should().Be("M06-PET-COLLECTION-PREFERENCES-1.0");
        result.Items.Select(x => x.UserOwnedPetId).Should().Equal(15, 13);
        result.Items[0].IsFavorite.Should().BeTrue();
        result.Items[1].IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task SetFavorite_StaleDeviceRevision_IsRejectedBeforeMutation()
    {
        var (service, deps) = CreateService();
        deps.UserOwnedPetRepo.Setup(r => r.GetCollectionStateAsync(1, default))
            .ReturnsAsync(new PetCollectionState { UserId = 1, Revision = 4 });

        var act = () => service.SetFavoriteAsync(1, 15, new SetPetFavoriteRequestDto
        {
            ExpectedRevision = 3,
            IsFavorite = true
        });

        await act.Should().ThrowAsync<PetCollectionRevisionException>();
        deps.UserOwnedPetRepo.Verify(
            r => r.GetUserOwnedPetByIdAsync(It.IsAny<int>(), It.IsAny<int>(), default), Times.Never);
        deps.Uow.Verify(x => x.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task SetFavorite_NotOwner_IsRejectedAndRolledBack()
    {
        var (service, deps) = CreateService();
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByIdAsync(1, 15, default))
            .ReturnsAsync((UserOwnedPet?)null);

        var act = () => service.SetFavoriteAsync(1, 15, new SetPetFavoriteRequestDto
        {
            ExpectedRevision = 0,
            IsFavorite = true
        });

        await act.Should().ThrowAsync<KeyNotFoundException>();
        deps.Transaction.Verify(x => x.RollbackAsync(default), Times.Once);
    }

    [Fact]
    public async Task SetFavorite_Success_IncrementsRevisionWithoutChangingActiveOrOrder()
    {
        var (service, deps) = CreateService();
        var target = MakeOwnedPet(userId: 1, petId: 5);
        target.Id = 15;
        target.IsActive = true;
        target.CollectionPosition = 6;
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByIdAsync(1, 15, default)).ReturnsAsync(target);
        deps.UserOwnedPetRepo.Setup(r => r.GetAllUserOwnedPetByUserIdAsync(1, default))
            .ReturnsAsync([target]);
        PetCollectionState? addedState = null;
        deps.UserOwnedPetRepo.Setup(r => r.AddCollectionStateAsync(
                It.IsAny<PetCollectionState>(), default))
            .Callback<PetCollectionState, CancellationToken>((state, _) => addedState = state)
            .Returns(Task.CompletedTask);

        var result = await service.SetFavoriteAsync(1, 15, new SetPetFavoriteRequestDto
        {
            ExpectedRevision = 0,
            IsFavorite = true
        });

        result.Revision.Should().Be(1);
        target.IsFavorite.Should().BeTrue();
        target.IsActive.Should().BeTrue();
        target.CollectionPosition.Should().Be(6);
        addedState.Should().NotBeNull();
        deps.Uow.Verify(x => x.SaveChangesAsync(default), Times.Once);
        deps.Transaction.Verify(x => x.CommitAsync(default), Times.Once);
    }

    [Fact]
    public async Task SetFavorite_SameValue_IsNoOpWithoutRevisionChange()
    {
        var (service, deps) = CreateService();
        var target = MakeOwnedPet(userId: 1, petId: 5);
        target.Id = 15;
        target.IsFavorite = true;
        var state = new PetCollectionState { UserId = 1, Revision = 2 };
        deps.UserOwnedPetRepo.Setup(r => r.GetCollectionStateAsync(1, default)).ReturnsAsync(state);
        deps.UserOwnedPetRepo.Setup(r => r.GetUserOwnedPetByIdAsync(1, 15, default)).ReturnsAsync(target);
        deps.UserOwnedPetRepo.Setup(r => r.GetAllUserOwnedPetByUserIdAsync(1, default))
            .ReturnsAsync([target]);

        var result = await service.SetFavoriteAsync(1, 15, new SetPetFavoriteRequestDto
        {
            ExpectedRevision = 2,
            IsFavorite = true
        });

        result.Revision.Should().Be(2);
        deps.Uow.Verify(x => x.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task Reorder_MissingOrForeignOwnership_IsRejectedWithoutPartialChange()
    {
        var (service, deps) = CreateService();
        var first = MakeOwnedPet(userId: 1, petId: 3);
        first.Id = 13;
        var second = MakeOwnedPet(userId: 1, petId: 5);
        second.Id = 15;
        deps.UserOwnedPetRepo.Setup(r => r.GetAllUserOwnedPetByUserIdAsync(1, default))
            .ReturnsAsync([first, second]);

        var act = () => service.ReorderCollectionAsync(1, new ReorderPetCollectionRequestDto
        {
            ExpectedRevision = 0,
            OrderedUserOwnedPetIds = [15, 999]
        });

        await act.Should().ThrowAsync<PetCollectionOrderException>();
        first.CollectionPosition.Should().Be(0);
        second.CollectionPosition.Should().Be(0);
        deps.Uow.Verify(x => x.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task Reorder_Success_ChangesOnlyPositionsAndAdvancesRevision()
    {
        var (service, deps) = CreateService();
        var first = MakeOwnedPet(userId: 1, petId: 3);
        first.Id = 13;
        first.CollectionPosition = 0;
        first.IsFavorite = true;
        first.IsActive = true;
        var second = MakeOwnedPet(userId: 1, petId: 5);
        second.Id = 15;
        second.CollectionPosition = 1;
        var state = new PetCollectionState { UserId = 1, Revision = 8 };
        deps.UserOwnedPetRepo.Setup(r => r.GetCollectionStateAsync(1, default)).ReturnsAsync(state);
        deps.UserOwnedPetRepo.Setup(r => r.GetAllUserOwnedPetByUserIdAsync(1, default))
            .ReturnsAsync([first, second]);

        var result = await service.ReorderCollectionAsync(1, new ReorderPetCollectionRequestDto
        {
            ExpectedRevision = 8,
            OrderedUserOwnedPetIds = [15, 13]
        });

        result.Revision.Should().Be(9);
        result.Items.Select(x => x.UserOwnedPetId).Should().Equal(15, 13);
        second.CollectionPosition.Should().Be(0);
        first.CollectionPosition.Should().Be(1);
        first.IsFavorite.Should().BeTrue();
        first.IsActive.Should().BeTrue();
        deps.Uow.Verify(x => x.SaveChangesAsync(default), Times.Once);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // RemovePetFromUserAsync
    // ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Remove_PetNotOwned_ReturnsFalse()
    {
        var (service, deps) = CreateService();
        deps.UserOwnedPetRepo
            .Setup(r => r.GetUserOwnedPetByUserAndPetIdAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserOwnedPet?)null);

        var result = await service.RemovePetFromUserAsync(1, 99);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task Remove_PetOwned_DeletesAndReturnsTrue()
    {
        var (service, deps) = CreateService();
        var owned = MakeOwnedPet();
        deps.UserOwnedPetRepo
            .Setup(r => r.GetUserOwnedPetByUserAndPetIdAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(owned);
        deps.UserOwnedPetRepo
            .Setup(r => r.DeleteUserOwnedPetAsync(It.IsAny<UserOwnedPet>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await service.RemovePetFromUserAsync(1, 1);

        result.Should().BeTrue();
        deps.UserOwnedPetRepo.Verify(
            r => r.DeleteUserOwnedPetAsync(owned, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
