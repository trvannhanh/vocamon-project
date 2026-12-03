using System.Data;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Moq;
using WordSoul.Application.Common;
using WordSoul.Application.DTOs.Achievement;
using WordSoul.Application.DTOs.DailyQuest;
using WordSoul.Application.DTOs.Item;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.DTOs.User;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Models;
using WordSoul.Application.Policies;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services;

public class CleanDeployBulkAndDecouplingTests
{
    private static Mock<IDbContextTransaction> MockTransaction(Mock<IUnitOfWork> uow)
    {
        var tx = new Mock<IDbContextTransaction>();
        tx.Setup(t => t.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        tx.Setup(t => t.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        tx.Setup(t => t.DisposeAsync()).Returns(ValueTask.CompletedTask);
        uow.Setup(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(tx.Object);
        uow.Setup(u => u.BeginTransactionAsync(It.IsAny<IsolationLevel>(), It.IsAny<CancellationToken>())).ReturnsAsync(tx.Object);
        return tx;
    }

    // -------------------------------------------------------------------------
    // Pets Bulk Import + Evolution Chain Resolution
    // -------------------------------------------------------------------------

    [Fact]
    public async Task PetService_CreatePetsCatalogBulk_ResolvesTempKeyEvolutionChain()
    {
        var uow = new Mock<IUnitOfWork>();
        var petRepo = new Mock<IPetRepository>();
        MockTransaction(uow);
        uow.SetupGet(u => u.Pet).Returns(petRepo.Object);

        var storedPets = new List<Pet>();
        var nextId = 100;
        petRepo.Setup(r => r.GetPetCatalogAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<Pet>());
        petRepo.Setup(r => r.CreatePetAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()))
            .Callback<Pet, CancellationToken>((p, _) => storedPets.Add(p))
            .ReturnsAsync((Pet p, CancellationToken _) => p);
        petRepo.Setup(r => r.AddPetImageAsync(It.IsAny<PetImageAsset>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() =>
            {
                foreach (var p in storedPets.Where(x => x.Id == 0))
                    p.Id = nextId++;
            })
            .ReturnsAsync(1);

        var service = new PetService(
            uow.Object,
            new Mock<ILogger<PetService>>().Object,
            new Mock<IUploadAssetsService>().Object,
            new Mock<IActivityLogService>().Object);

        var result = await service.CreatePetsCatalogBulkAsync(new BulkCreatePetsRequestDto
        {
            DryRun = false,
            Pets =
            [
                new BulkPetCatalogItemDto { TempKey = "spark-1", Name = "Sparkling", Rarity = PetRarity.Common, Type = PetType.Forge, NextEvolutionKey = "spark-2" },
                new BulkPetCatalogItemDto { TempKey = "spark-2", Name = "Sparkvolt", Rarity = PetRarity.Uncommon, Type = PetType.Forge, RequiredLevel = 10, BaseFormKey = "spark-1" }
            ]
        });

        result.FailedCount.Should().Be(0);
        result.SucceededCount.Should().Be(2);
        storedPets.Should().HaveCount(2);
        storedPets[0].NextEvolutionId.Should().Be(storedPets[1].Id);
        storedPets[1].BaseFormId.Should().Be(storedPets[0].Id);
    }

    [Fact]
    public async Task PetService_CreatePetsCatalogBulk_DryRun_ValidatesWithoutPersisting()
    {
        var uow = new Mock<IUnitOfWork>();
        var petRepo = new Mock<IPetRepository>();
        uow.SetupGet(u => u.Pet).Returns(petRepo.Object);
        petRepo.Setup(r => r.GetPetCatalogAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<Pet>());

        var service = new PetService(
            uow.Object,
            new Mock<ILogger<PetService>>().Object,
            new Mock<IUploadAssetsService>().Object,
            new Mock<IActivityLogService>().Object);

        var result = await service.CreatePetsCatalogBulkAsync(new BulkCreatePetsRequestDto
        {
            DryRun = true,
            Pets =
            [
                new BulkPetCatalogItemDto { TempKey = "a", Name = "Flame", Rarity = PetRarity.Common, Type = PetType.Ember, NextEvolutionKey = "b" },
                new BulkPetCatalogItemDto { TempKey = "b", Name = "Blaze", Rarity = PetRarity.Rare, Type = PetType.Ember, BaseFormKey = "a" }
            ]
        });

        result.DryRun.Should().BeTrue();
        result.SucceededCount.Should().Be(2);
        result.FailedCount.Should().Be(0);
        petRepo.Verify(r => r.CreatePetAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PetService_CreatePetsCatalogBulk_EvolutionCycle_ReportsExactRowErrors()
    {
        var uow = new Mock<IUnitOfWork>();
        var petRepo = new Mock<IPetRepository>();
        uow.SetupGet(u => u.Pet).Returns(petRepo.Object);
        petRepo.Setup(r => r.GetPetCatalogAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<Pet>());

        var service = new PetService(
            uow.Object,
            new Mock<ILogger<PetService>>().Object,
            new Mock<IUploadAssetsService>().Object,
            new Mock<IActivityLogService>().Object);

        var result = await service.CreatePetsCatalogBulkAsync(new BulkCreatePetsRequestDto
        {
            DryRun = false,
            Pets =
            [
                new BulkPetCatalogItemDto { TempKey = "x1", Name = "LoopA", Rarity = PetRarity.Common, Type = PetType.Ember, NextEvolutionKey = "x2" },
                new BulkPetCatalogItemDto { TempKey = "x2", Name = "LoopB", Rarity = PetRarity.Common, Type = PetType.Ember, NextEvolutionKey = "x1" }
            ]
        });

        result.FailedCount.Should().BeGreaterThan(0);
        result.Errors.Should().Contain(e => e.ErrorCode == "EVOLUTION_CYCLE");
        petRepo.Verify(r => r.CreatePetAsync(It.IsAny<Pet>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PetService_CreatePetsCatalogBulk_LegacyBrokenCatalog_DoesNotBlockValidBatch()
    {
        var uow = new Mock<IUnitOfWork>();
        var petRepo = new Mock<IPetRepository>();
        uow.SetupGet(u => u.Pet).Returns(petRepo.Object);
        petRepo.Setup(r => r.GetPetCatalogAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<Pet>
        {
            new() { Id = 1, Name = "LegacyA", BaseFormId = 999, IsActive = true }, // MISSING_BASE_FORM
            new() { Id = 2, Name = "LegacyB", BaseFormId = 1, NextEvolutionId = 3, IsActive = true }, // BASE_FORM_NOT_ROOT + EVOLUTION_FAMILY_MISMATCH
            new() { Id = 3, Name = "LegacyC", BaseFormId = null, IsActive = true },
        });

        var service = new PetService(
            uow.Object,
            new Mock<ILogger<PetService>>().Object,
            new Mock<IUploadAssetsService>().Object,
            new Mock<IActivityLogService>().Object);

        var result = await service.CreatePetsCatalogBulkAsync(new BulkCreatePetsRequestDto
        {
            DryRun = true,
            Pets =
            [
                new BulkPetCatalogItemDto { TempKey = "e1", Name = "Emberkit", Rarity = PetRarity.Common, Type = PetType.Ember, NextEvolutionKey = "e2" },
                new BulkPetCatalogItemDto { TempKey = "e2", Name = "Emberlynx", Rarity = PetRarity.Uncommon, Type = PetType.Ember, BaseFormKey = "e1", NextEvolutionKey = "e3" },
                new BulkPetCatalogItemDto { TempKey = "e3", Name = "Solflare", Rarity = PetRarity.Rare, Type = PetType.Ember, BaseFormKey = "e1" }
            ]
        });

        result.DryRun.Should().BeTrue();
        result.FailedCount.Should().Be(0);
        result.Errors.Should().BeEmpty();
        result.SucceededCount.Should().Be(3);
    }

    [Fact]
    public async Task PetService_CreatePetsCatalogBulk_DuplicateNameWithDb_AttributesFailureOnlyToBatchRow()
    {
        var uow = new Mock<IUnitOfWork>();
        var petRepo = new Mock<IPetRepository>();
        uow.SetupGet(u => u.Pet).Returns(petRepo.Object);
        petRepo.Setup(r => r.GetPetCatalogAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<Pet>
        {
            new() { Id = 1, Name = "Emberkit", IsActive = true }
        });

        var service = new PetService(
            uow.Object,
            new Mock<ILogger<PetService>>().Object,
            new Mock<IUploadAssetsService>().Object,
            new Mock<IActivityLogService>().Object);

        var result = await service.CreatePetsCatalogBulkAsync(new BulkCreatePetsRequestDto
        {
            DryRun = true,
            Pets =
            [
                new BulkPetCatalogItemDto { TempKey = "e1", Name = "Emberkit", Rarity = PetRarity.Common, Type = PetType.Ember }
            ]
        });

        result.FailedCount.Should().Be(1);
        result.Errors.Should().ContainSingle(e => e.RowIndex == 0 && e.ErrorCode == "DUPLICATE_CATALOG_NAME");
    }

    // -------------------------------------------------------------------------
    // VocabularySet Decoupled Reward Modes (AutoAvailable / Manual / AutoStrict21)
    // -------------------------------------------------------------------------

    private static VocabularySetService CreateVocabSetService(Mock<IUnitOfWork> uow, Mock<IPetRepository> petRepo)
    {
        var setRepo = new Mock<IVocabularySetRepository>();
        var userRepo = new Mock<IUserRepository>();
        var userSetRepo = new Mock<IUserVocabularySetRepository>();
        var aiContent = new Mock<IAiVocabularyContentService>();
        aiContent.SetupGet(s => s.GenerationProfile).Returns(new AiVocabularyGenerationProfile(
            "FAKE", "v1", AiVocabularyContentContract.PromptVersion, AiVocabularyContentContract.Version, AiVocabularyQualityPolicy.Version));

        uow.SetupGet(u => u.VocabularySet).Returns(setRepo.Object);
        uow.SetupGet(u => u.User).Returns(userRepo.Object);
        uow.SetupGet(u => u.Pet).Returns(petRepo.Object);
        uow.SetupGet(u => u.UserVocabularySet).Returns(userSetRepo.Object);
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        userRepo.Setup(r => r.GetUserByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(new User { Id = 1, Email = "admin@test.com" });
        setRepo.Setup(r => r.CreateVocabularySetAsync(It.IsAny<VocabularySet>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((VocabularySet s, CancellationToken _) => { s.Id = 42; return s; });
        userSetRepo.Setup(r => r.AddVocabularySetToUserAsync(It.IsAny<UserVocabularySet>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return new VocabularySetService(
            uow.Object,
            new Mock<ILogger<VocabularySetService>>().Object,
            aiContent.Object,
            new Mock<ITtsSynthesisService>().Object,
            new Mock<IVocabularyAiCacheService>().Object,
            new Mock<IAiContentModerationService>().Object);
    }

    [Fact]
    public async Task VocabularySet_AutoAvailable_SucceedsEvenWithPartialPetPool()
    {
        var uow = new Mock<IUnitOfWork>();
        var petRepo = new Mock<IPetRepository>();
        petRepo.Setup(r => r.GetRandomPetsByRarityAsync(PetRarity.Common, It.IsAny<int>(), It.IsAny<IEnumerable<PetType>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Pet { Id = 1, Name = "C1" }, new Pet { Id = 2, Name = "C2" }]);
        petRepo.Setup(r => r.GetRandomPetsByRarityAsync(It.Is<PetRarity>(p => p != PetRarity.Common), It.IsAny<int>(), It.IsAny<IEnumerable<PetType>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var service = CreateVocabSetService(uow, petRepo);

        var created = await service.CreateVocabularySetAsync(new CreateVocabularySetDto
        {
            Title = "Partial Pool Set",
            Theme = VocabularySetTheme.DailyLife,
            DifficultyLevel = VocabularyDifficultyLevel.Easy,
            RewardAssignmentMode = VocabularySetRewardAssignmentMode.AutoAvailable
        }, null, 1);

        created.RewardPoolStatus.Should().Be("Partial");
        created.RewardPoolSummary.Should().Contain("2/21");
    }

    [Fact]
    public async Task VocabularySet_ManualMode_SucceedsWithZeroPetsInDatabase()
    {
        var uow = new Mock<IUnitOfWork>();
        var petRepo = new Mock<IPetRepository>();
        var service = CreateVocabSetService(uow, petRepo);

        var created = await service.CreateVocabularySetAsync(new CreateVocabularySetDto
        {
            Title = "Manual Empty Set",
            Theme = VocabularySetTheme.DailyLife,
            DifficultyLevel = VocabularyDifficultyLevel.Easy,
            RewardAssignmentMode = VocabularySetRewardAssignmentMode.Manual
        }, null, 1);

        created.RewardPoolStatus.Should().Be("Empty");
    }

    [Fact]
    public async Task VocabularySet_AutoStrict21_StillThrowsWhenPetsInsufficient()
    {
        var uow = new Mock<IUnitOfWork>();
        var petRepo = new Mock<IPetRepository>();
        petRepo.Setup(r => r.GetRandomPetsByRarityAsync(It.IsAny<PetRarity>(), It.IsAny<int>(), It.IsAny<IEnumerable<PetType>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var service = CreateVocabSetService(uow, petRepo);

        var act = () => service.CreateVocabularySetAsync(new CreateVocabularySetDto
        {
            Title = "Strict Fail",
            Theme = VocabularySetTheme.DailyLife,
            DifficultyLevel = VocabularyDifficultyLevel.Easy,
            RewardAssignmentMode = VocabularySetRewardAssignmentMode.AutoStrict21
        }, null, 1);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    // -------------------------------------------------------------------------
    // Vocabularies, Items, Quests, Achievements & Users Bulk Endpoints Logic
    // -------------------------------------------------------------------------

    [Fact]
    public async Task VocabularyService_CreateVocabulariesBulk_HandlesSkipUpdateAndFail()
    {
        var uow = new Mock<IUnitOfWork>();
        var vocabRepo = new Mock<IVocabularyRepository>();
        MockTransaction(uow);
        uow.SetupGet(u => u.Vocabulary).Returns(vocabRepo.Object);
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var existingApple = new Vocabulary { Id = 10, Word = "apple", Meaning = "old meaning", PartOfSpeech = PartOfSpeech.Noun };
        vocabRepo.Setup(r => r.GetAllByNormalizedWordsAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([existingApple]);
        vocabRepo.Setup(r => r.CreateVocabularyAsync(It.IsAny<Vocabulary>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vocabulary v, CancellationToken _) => v);
        vocabRepo.Setup(r => r.UpdateVocabularyAsync(It.IsAny<Vocabulary>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vocabulary v, CancellationToken _) => v);

        var service = new VocabularyService(uow.Object, new Mock<ILogger<VocabularyService>>().Object);

        var updateRes = await service.CreateVocabulariesBulkAsync(new BulkCreateVocabulariesRequestDto
        {
            DuplicateStrategy = BulkVocabularyDuplicateStrategy.Update,
            Items =
            [
                new BulkVocabularyItemDto { Word = "apple", Meaning = "updated meaning", PartOfSpeech = PartOfSpeech.Noun },
                new BulkVocabularyItemDto { Word = "banana", Meaning = "yellow fruit", PartOfSpeech = PartOfSpeech.Noun }
            ]
        });

        updateRes.FailedCount.Should().Be(0);
        updateRes.SucceededCount.Should().Be(2);
        existingApple.Meaning.Should().Be("updated meaning");

        var skipRes = await service.CreateVocabulariesBulkAsync(new BulkCreateVocabulariesRequestDto
        {
            DuplicateStrategy = BulkVocabularyDuplicateStrategy.Skip,
            DryRun = true,
            Items =
            [
                new BulkVocabularyItemDto { Word = "apple", Meaning = "ignored", PartOfSpeech = PartOfSpeech.Noun }
            ]
        });

        skipRes.SkippedCount.Should().Be(1);
        skipRes.SucceededCount.Should().Be(0);
    }

    [Fact]
    public async Task ItemService_CreateItemsBulk_SkipsExistingNamesCleanly()
    {
        var uow = new Mock<IUnitOfWork>();
        var itemRepo = new Mock<IItemRepository>();
        uow.SetupGet(u => u.Item).Returns(itemRepo.Object);
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        itemRepo.Setup(r => r.GetItemAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Item { Id = 1, Name = "Sun Shard", Description = "existing", Type = ItemType.Evolution }]);
        itemRepo.Setup(r => r.CreateItemAsync(It.IsAny<Item>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var service = new ItemService(uow.Object, new Mock<ILogger<ItemService>>().Object);

        var res = await service.CreateItemsBulkAsync(new BulkCreateItemsRequestDto
        {
            SkipExistingNames = true,
            Items =
            [
                new BulkItemEntryDto { Name = "Sun Shard", Description = "dup", Type = ItemType.Evolution },
                new BulkItemEntryDto { Name = "Focus Elixir", Description = "boost", Type = ItemType.Booster }
            ]
        });

        res.SkippedCount.Should().Be(1);
        res.SucceededCount.Should().Be(1);
        res.FailedCount.Should().Be(0);
    }

    [Fact]
    public async Task DailyQuestAndAchievementBulk_ReportValidationErrorsAndAutoMap()
    {
        var uow = new Mock<IUnitOfWork>();
        var questRepo = new Mock<IDailyQuestRepository>();
        var itemRepo = new Mock<IItemRepository>();
        var achRepo = new Mock<IAchievementRepository>();
        uow.SetupGet(u => u.DailyQuest).Returns(questRepo.Object);
        uow.SetupGet(u => u.Item).Returns(itemRepo.Object);
        uow.SetupGet(u => u.Achievement).Returns(achRepo.Object);

        var questService = new DailyQuestService(uow.Object, new Mock<IUserInventoryService>().Object, new Mock<ILogger<DailyQuestService>>().Object);
        var questRes = await questService.CreateQuestsBulkAsync(new BulkCreateDailyQuestsRequestDto
        {
            Quests =
            [
                new CreateDailyQuestDto { Title = "Missing Item Ref", QuestType = QuestType.Learn, TargetValue = 5, RewardType = RewardType.Item, RewardValue = 1, RewardReferenceId = 999 }
            ]
        });
        questRes.FailedCount.Should().Be(1);
        questRes.Errors[0].ErrorCode.Should().Be("REWARD_ITEM_NOT_FOUND");

        var timeProvider = new Mock<ITimeProvider>();
        timeProvider.SetupGet(t => t.UtcNow).Returns(new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc));
        var achService = new AchievementService(uow.Object, new Mock<ILogger<AchievementService>>().Object, timeProvider.Object);
        var achRes = await achService.CreateAchievementsBulkAsync(new BulkCreateAchievementsRequestDto
        {
            DryRun = true,
            Achievements =
            [
                new BulkAchievementItemDto
                {
                    Name = "Master 50",
                    LearningValue = "Learn 50 core words",
                    ConditionType = ConditionType.MasterWords,
                    ConditionValue = 50,
                    TierGroupCode = "MASTERY",
                    TierOrder = 1,
                    AutoMapProgressRule = true,
                    RewardPackageCode = "REWARD_PKG_50",
                    DefinitionVersion = "1.0.0"
                }
            ]
        });
        achRes.FailedCount.Should().Be(0);
        achRes.CreatedItems.Should().ContainSingle();
        achRes.CreatedItems[0].SourceEventType.Should().Be("M04.VocabularySenseFirstLearnedV1");
    }

    [Fact]
    public async Task UserService_AdminProvisioningRbac_BlocksPrivilegeEscalation()
    {
        var uow = new Mock<IUnitOfWork>();
        var authRepo = new Mock<IAuthRepository>();
        uow.SetupGet(u => u.Auth).Returns(authRepo.Object);
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        authRepo.Setup(r => r.UserExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        authRepo.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var userService = new UserService(uow.Object, new Mock<IActivityLogService>().Object, new Mock<ILogger<UserService>>().Object);

        var act = () => userService.CreateUserByAdminAsync(new AdminCreateUserDto
        {
            Username = "sneaky_admin",
            Email = "sneaky@test.com",
            Password = "Password123!",
            Role = UserRole.SuperAdmin
        }, callerIsSuperAdmin: false);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();

        var bulkRes = await userService.CreateUsersBulkAsync(new BulkCreateUsersRequestDto
        {
            DryRun = true,
            Users =
            [
                new AdminCreateUserDto { Username = "allowed_admin", Email = "admin@test.com", Password = "Password123!", Role = UserRole.Admin }
            ]
        }, callerIsSuperAdmin: true);

        bulkRes.FailedCount.Should().Be(0);
        bulkRes.SucceededCount.Should().Be(1);
    }
}
