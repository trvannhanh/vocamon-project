using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using WordSoul.Application.DTOs.Achievement;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Battle;
using WordSoul.Application.DTOs.DailyQuest;
using WordSoul.Application.DTOs.Gym;
using WordSoul.Application.DTOs.Item;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.DTOs.User;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Learning.InitialRecall;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Application.Learning.ReviewOutcome;
using WordSoul.Application.Policies;
using WordSoul.Application.Services;
using WordSoul.Application.Services.SRS;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using WordSoul.IntegrationTests.Fakes;

namespace WordSoul.IntegrationTests.Persistence;

/// <summary>
/// Kiểm thử E2E đi từ database hoàn toàn trống (clean deploy) đến khi người chơi có thể học và đánh Gym.
/// </summary>
[Trait("Suite", "CleanDeployE2E")]
public sealed class CleanDeployZeroToPlayableTests : IntegrationTestBase
{
    [Fact]
    public async Task EmptyDatabase_BootstrapBulkImportAndPlayerFlow_BecomesFullyPlayable()
    {
        var timeProvider = new FakeTimeProvider
        {
            UtcNow = new DateTime(2026, 11, 27, 9, 0, 0, DateTimeKind.Utc)
        };

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Bootstrap:SuperAdmin:Enabled"] = "true",
                ["Bootstrap:SuperAdmin:Username"] = "root_superadmin",
                ["Bootstrap:SuperAdmin:Email"] = "root@wordsoul.local",
                ["Bootstrap:SuperAdmin:Password"] = "StrongPass123!",
                ["Jwt:Key"] = "ThisIsATestSigningKeyWithAtLeast32BytesLength!",
                ["Jwt:Issuer"] = "WordSoul.Test",
                ["Jwt:Audience"] = "WordSoul.Test"
            })
            .Build();

        // 1. Database sạch ban đầu chưa sẵn sàng
        var bootstrapService = new CleanDeployBootstrapService(
            _context, config, NullLogger<CleanDeployBootstrapService>.Instance);

        var beforeReadiness = await bootstrapService.GetSetupReadinessAsync();
        beforeReadiness.IsReadyForGameplay.Should().BeFalse();
        beforeReadiness.HasSuperAdmin.Should().BeFalse();
        beforeReadiness.HasActiveCombatRuleset.Should().BeFalse();

        // 2. Startup Bootstrap idempotent (tạo SuperAdmin + CombatRuleset v1.0.0)
        var firstBootstrap = await bootstrapService.BootstrapAsync();
        firstBootstrap.CombatRulesetBootstrapped.Should().BeTrue();
        firstBootstrap.ActiveCombatRulesetVersion.Should().Be("v1.0.0");
        firstBootstrap.SuperAdminBootstrapped.Should().BeTrue();
        firstBootstrap.BootstrappedSuperAdminUsername.Should().Be("root_superadmin");

        var secondBootstrap = await bootstrapService.BootstrapAsync();
        secondBootstrap.CombatRulesetBootstrapped.Should().BeFalse();
        secondBootstrap.SuperAdminBootstrapped.Should().BeFalse();

        // 3. Bulk Items
        var itemService = new ItemService(_unitOfWork, NullLogger<ItemService>.Instance);
        var itemsRes = await itemService.CreateItemsBulkAsync(new BulkCreateItemsRequestDto
        {
            SkipExistingNames = true,
            Items =
            [
                new BulkItemEntryDto { Name = "Sun Shard", Description = "Fire evo stone", Type = ItemType.Evolution },
                new BulkItemEntryDto { Name = "Focus Elixir", Description = "XP booster", Type = ItemType.Booster }
            ]
        });
        itemsRes.SucceededCount.Should().Be(2);
        itemsRes.FailedCount.Should().Be(0);

        // 4. Bulk Pets (kèm chuỗi tiến hóa TempKey / BaseFormKey / NextEvolutionKey)
        var petService = new PetService(
            _unitOfWork,
            NullLogger<PetService>.Instance,
            new StubUploadAssetsService(),
            new FakeActivityLogService());

        var petsDryRun = await petService.CreatePetsCatalogBulkAsync(new BulkCreatePetsRequestDto
        {
            DryRun = true,
            Pets =
            [
                new BulkPetCatalogItemDto { TempKey = "p-1", Name = "Emberkit", Description = "Base ember", Rarity = PetRarity.Common, Type = PetType.Ember, RequiredLevel = 1, Order = 1, NextEvolutionKey = "p-2", IsActive = true },
                new BulkPetCatalogItemDto { TempKey = "p-2", Name = "Emberlynx", Description = "Evolved ember", Rarity = PetRarity.Uncommon, Type = PetType.Ember, RequiredLevel = 10, Order = 2, BaseFormKey = "p-1", IsActive = true },
                new BulkPetCatalogItemDto { TempKey = "p-3", Name = "Pebblin", Description = "Forge guard", Rarity = PetRarity.Rare, Type = PetType.Forge, RequiredLevel = 1, Order = 3, IsActive = true }
            ]
        });
        petsDryRun.FailedCount.Should().Be(0);
        (await _context.Pets.CountAsync()).Should().Be(0);

        var petsCommit = await petService.CreatePetsCatalogBulkAsync(new BulkCreatePetsRequestDto
        {
            DryRun = false,
            Pets =
            [
                new BulkPetCatalogItemDto { TempKey = "p-1", Name = "Emberkit", Description = "Base ember", Rarity = PetRarity.Common, Type = PetType.Ember, RequiredLevel = 1, Order = 1, NextEvolutionKey = "p-2", IsActive = true },
                new BulkPetCatalogItemDto { TempKey = "p-2", Name = "Emberlynx", Description = "Evolved ember", Rarity = PetRarity.Uncommon, Type = PetType.Ember, RequiredLevel = 10, Order = 2, BaseFormKey = "p-1", IsActive = true },
                new BulkPetCatalogItemDto { TempKey = "p-3", Name = "Pebblin", Description = "Forge guard", Rarity = PetRarity.Rare, Type = PetType.Forge, RequiredLevel = 1, Order = 3, IsActive = true }
            ]
        });
        petsCommit.SucceededCount.Should().Be(3);

        var emberkit = await _context.Pets.SingleAsync(p => p.Name == "Emberkit");
        var emberlynx = await _context.Pets.SingleAsync(p => p.Name == "Emberlynx");
        var pebblin = await _context.Pets.SingleAsync(p => p.Name == "Pebblin");
        emberkit.NextEvolutionId.Should().Be(emberlynx.Id);
        emberlynx.BaseFormId.Should().Be(emberkit.Id);

        // 5. Tạo VocabularySet chế độ AutoAvailable (< 21 pets vẫn tạo được) & Bulk Vocabularies gắn vào set
        var vocabSetService = new VocabularySetService(
            _unitOfWork,
            NullLogger<VocabularySetService>.Instance,
            new StubAiContentService(),
            new StubTtsService(),
            new StubAiCacheService(),
            new StubAiModerationService());

        var superAdmin = await _context.Users.SingleAsync(u => u.Role == UserRole.SuperAdmin);
        var createdSet = await vocabSetService.CreateVocabularySetAsync(new CreateVocabularySetDto
        {
            Title = "Clean Deploy Starter Set",
            Theme = VocabularySetTheme.DailyLife,
            DifficultyLevel = VocabularyDifficultyLevel.Easy,
            IsPublic = true,
            IsActive = true,
            RewardAssignmentMode = VocabularySetRewardAssignmentMode.AutoAvailable
        }, imageUrl: null, userId: superAdmin.Id);
        createdSet.RewardPoolStatus.Should().Be("Partial");

        var vocabService = new VocabularyService(_unitOfWork, NullLogger<VocabularyService>.Instance);
        var vocabBulk = await vocabService.CreateVocabulariesBulkAsync(new BulkCreateVocabulariesRequestDto
        {
            DuplicateStrategy = BulkVocabularyDuplicateStrategy.Skip,
            AttachToSetId = createdSet.Id,
            Items = Enumerable.Range(1, 12).Select(i => new BulkVocabularyItemDto
            {
                Word = $"starterword{i}",
                Meaning = $"meaning {i}",
                PartOfSpeech = PartOfSpeech.Noun,
                CEFRLevel = CEFRLevel.A1,
                QualityScore = 85,
                RightsCleared = true,
                MarkPublished = true
            }).ToList()
        });
        vocabBulk.SucceededCount.Should().Be(12);

        // 6. Bulk Quests, Achievements & Gyms (có đủ 3 Boss Pets + DAG)
        var questService = new DailyQuestService(_unitOfWork, new StubInventoryService(), NullLogger<DailyQuestService>.Instance);
        var questsRes = await questService.CreateQuestsBulkAsync(new BulkCreateDailyQuestsRequestDto
        {
            Quests = [new CreateDailyQuestDto { Title = "Daily 5", QuestType = QuestType.Learn, TargetValue = 5, RewardType = RewardType.XP, RewardValue = 50 }]
        });
        questsRes.SucceededCount.Should().Be(1);

        var achievementService = new AchievementService(_unitOfWork, NullLogger<AchievementService>.Instance, timeProvider);
        var achRes = await achievementService.CreateAchievementsBulkAsync(new BulkCreateAchievementsRequestDto
        {
            Achievements =
            [
                new BulkAchievementItemDto
                {
                    Name = "First 10",
                    LearningValue = "Learn 10 core words",
                    ConditionType = ConditionType.MasterWords,
                    ConditionValue = 10,
                    TierGroupCode = "MASTERY_WORDS",
                    TierOrder = 1,
                    AutoMapProgressRule = true,
                    RewardPackageCode = "REWARD_PKG_DEFAULT",
                    DefinitionVersion = "1.0.0"
                }
            ]
        });
        achRes.SucceededCount.Should().Be(1);

        var roomEvaluator = new RoomUnlockEvaluator(_context, timeProvider);
        var roomUnlockService = new RoomUnlockService(_context, roomEvaluator, timeProvider);
        var gymService = new GymLeaderService(_context, NullLogger<GymLeaderService>.Instance, roomEvaluator, roomUnlockService);
        var gymsRes = await gymService.AdminCreateGymsBulkAsync(new BulkCreateGymsRequestDto
        {
            Gyms =
            [
                new BulkGymItemDto
                {
                    GymOrder = 1,
                    Name = "Warden Ignis",
                    Title = "Trial Keeper",
                    Description = "First Gym",
                    BadgeName = "Spark Badge",
                    Theme = VocabularySetTheme.DailyLife,
                    RequiredCefrLevel = CEFRLevel.A1,
                    XpThreshold = 0,
                    RequiredLevel = 1,
                    IsActive = true,
                    QuestionCount = 5,
                    Pets =
                    [
                        new GymLeaderPetSlotDto { SlotIndex = 0, PetName = "Emberkit", Level = 5, BotAccuracy = 0.5, BotAvgResponseMs = 5000 },
                        new GymLeaderPetSlotDto { SlotIndex = 1, PetName = "Emberlynx", Level = 7, BotAccuracy = 0.6, BotAvgResponseMs = 4500 },
                        new GymLeaderPetSlotDto { SlotIndex = 2, PetName = "Pebblin", Level = 9, BotAccuracy = 0.7, BotAvgResponseMs = 4000 }
                    ]
                }
            ]
        });
        gymsRes.SucceededCount.Should().Be(1);

        // 7. Setup Readiness giờ phải đạt trạng thái sẵn sàng chơi!
        var readyReport = await bootstrapService.GetSetupReadinessAsync();
        readyReport.IsReadyForGameplay.Should().BeTrue();
        readyReport.Blockers.Should().BeEmpty();
        readyReport.StarterEligiblePets.Should().BeGreaterThanOrEqualTo(1);

        // 8. Người chơi đăng ký mới (StarterPetId = null -> fallback an toàn sang Common base form dù ID không phải 1/4/7)
        var authService = new AuthService(
            _unitOfWork,
            config,
            new FakeActivityLogService(),
            questService,
            achievementService,
            NullLogger<AuthService>.Instance,
            new StubGoogleOAuthService());

        var player = await authService.RegisterAsync(new RegisterDto
        {
            Username = "fresh_player",
            Email = "fresh_player@wordsoul.local",
            Password = "PlayerPass123!"
        });
        player.Should().NotBeNull();

        var ownedPets = await _context.UserOwnedPets.Where(up => up.UserId == player!.Id).ToListAsync();
        ownedPets.Should().HaveCount(1);
        ownedPets[0].PetId.Should().Be(emberkit.Id);

        // 9. Người chơi bắt đầu phiên học & mở khóa Gym Combat được ngay
        _context.UserVocabularySets.Add(new UserVocabularySet { UserId = player!.Id, VocabularySetId = createdSet.Id, IsActive = true });
        await _context.SaveChangesAsync();

        var srsService = new SRSService(
            _unitOfWork,
            _srsAlgorithm,
            NullLogger<SRSService>.Instance,
            timeProvider,
            new FakeSrsAlgorithmSettingsProvider(),
            fsrsAlgorithm: new FsrsAlgorithm());

        var learningService = new LearningSessionService(
            _unitOfWork,
            NullLogger<LearningSessionService>.Instance,
            new FakeUserOwnedPetService(),
            new FakeUserVocabularyProgressService(),
            new FakeActivityLogService(),
            new SetRewardPetService(_unitOfWork, NullLogger<SetRewardPetService>.Instance, timeProvider),
            srsService,
            questService,
            new FakePetBuffService(),
            new PetEffectCatalogService(_unitOfWork, timeProvider),
            timeProvider,
            gymService,
            new FakeSystemConfigurationService(),
            new QuestionFlowResolver(
                new LegacyQuestionFlowPolicy(),
                new LearningQuestionFlowPolicy(),
                new ReviewQuestionFlowPolicy(),
                new AdaptiveLearningFlowPolicy(),
                new AdaptiveSpeakingLearningFlowPolicy(),
                new AdaptiveLearningV5FlowPolicy(),
                new ReviewV6FlowPolicy()),
            new InitialRecallRecorder(new InitialRecallGradingPolicy()),
            new ReviewOutcomeProcessor(_unitOfWork, srsService, questService, timeProvider));

        var learningSession = await learningService.CreateLearningSessionAsync(player.Id, createdSet.Id);
        learningSession.Should().NotBeNull();
        var questions = (await learningService.GetSessionQuestionsAsync(player.Id, learningSession.Id)).ToList();
        questions.Should().NotBeEmpty();

        // Gán thêm 2 pet cho người chơi để tạo đội hình 3 pet vào đánh Gym #1 với CombatRuleset v1.0.0 vừa bootstrap
        _context.UserOwnedPets.AddRange(
            new UserOwnedPet { UserId = player.Id, PetId = emberlynx.Id, Level = 5, AcquiredAt = timeProvider.UtcNow },
            new UserOwnedPet { UserId = player.Id, PetId = pebblin.Id, Level = 5, AcquiredAt = timeProvider.UtcNow });
        await _context.SaveChangesAsync();

        using var memCache = new MemoryCache(new MemoryCacheOptions());
        var effectCatalog = new PetEffectCatalogService(_unitOfWork, timeProvider);
        var rulesetCatalog = new CombatRulesetCatalogService(_context, timeProvider, NullLogger<CombatRulesetCatalogService>.Instance);
        var arenaService = new ArenaBattleService(
            _context,
            NullLogger<ArenaBattleService>.Instance,
            memCache,
            new PetCombatAssetVerifier(_context, effectCatalog, timeProvider),
            new BattleQuestionSetProvider(_context),
            effectCatalog,
            rulesetCatalog,
            roomEvaluator,
            roomUnlockService,
            timeProvider);

        var gymId = gymsRes.CreatedItems[0].Id;
        var battleSessionId = await arenaService.CreateSessionAsync(new StartArenaBattleRequestDto
        {
            GymLeaderId = gymId,
            SelectedPetIds = [emberkit.Id, emberlynx.Id, pebblin.Id]
        }, player.Id);

        battleSessionId.Should().BeGreaterThan(0);
    }

    private sealed class StubUploadAssetsService : IUploadAssetsService
    {
        public Task<(string? Url, string? PublicId)> UploadImageAsync(Microsoft.AspNetCore.Http.IFormFile file, string folder) =>
            Task.FromResult<(string?, string?)>((null, null));
        public Task<ManagedImageUploadResult> UploadManagedImageAsync(Microsoft.AspNetCore.Http.IFormFile file, string folder, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<ManagedImageUploadResult> UploadManagedImageAsync(Microsoft.AspNetCore.Http.IFormFile file, string folder, ManagedImageUploadOptions options, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<(string Url, string PublicId)> UploadGeneratedMediaAsync(byte[] bytes, string fileName, string folder, bool isAudio = false, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteImageAsync(string publicId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubAiContentService : IAiVocabularyContentService
    {
        public AiVocabularyGenerationProfile GenerationProfile =>
            new("STUB", "stub", "1", "1", "1");
        public Task<AiVocabularyGenerationResultDto> GenerateVocabularyMetadataAsync(IReadOnlyList<AiVocabularyGenerationItemDto> items, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class StubTtsService : ITtsSynthesisService
    {
        public Task<TtsSynthesisResultDto> SynthesizeAsync(TtsSynthesisRequestDto request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class StubAiCacheService : IVocabularyAiCacheService
    {
        public Task<AiVocabularySemanticCacheReadResult> GetAsync(AiVocabularySemanticCacheRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new AiVocabularySemanticCacheReadResult(AiVocabularySemanticCacheContract.Miss));
        public Task<bool> SetAsync(AiVocabularySemanticCacheRequest request, VocabularyPreviewDto preview, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
        public Task InvalidateAsync(AiVocabularySemanticCacheRequest request, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class StubAiModerationService : IAiContentModerationService
    {
        public Task<Guid> StageAsync(int requestedByUserId, string requestItemId, VocabularyPreviewDto preview, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<AiContentModerationDto>> GetPendingAsync(int actorUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AiContentModerationDto>>([]);
        public Task<AiContentModerationDto> EditAsync(Guid id, int actorUserId, AiContentMutationContext mutation, AiGeneratedVocabularyDto content, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<AiContentModerationDto> ApproveAsync(Guid id, int actorUserId, AiContentMutationContext mutation, bool rightsCleared, string? approvalNotes, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<AiContentModerationDto> RejectAsync(Guid id, int actorUserId, AiContentMutationContext mutation, string reason, string decisionCategory = "OTHER", CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<AiContentModerationDto> RefreshAsync(Guid id, int actorUserId, AiContentMutationContext mutation, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<bool> IsGenerationBlockedAsync(string headword, string? partOfSpeech, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
        public Task<AiGeneratedVocabularyDto> ResolveApprovedContentAsync(Guid id, int requestedByUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task LinkVocabularyAsync(Guid id, int vocabularyId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
        public Task EnsureVocabularyIsNotAiManagedAsync(int vocabularyId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class StubInventoryService : IUserInventoryService
    {
        public Task AddItemToUserAsync(int userId, int itemId, int quantity, CancellationToken ct = default) => Task.CompletedTask;
        public Task RemoveItemFromUserAsync(int userId, int itemId, int quantity, CancellationToken ct = default) => Task.CompletedTask;
        public Task<List<UserItem>> GetUserInventoryAsync(int userId, CancellationToken ct = default) => Task.FromResult(new List<UserItem>());
    }

    private sealed class StubGoogleOAuthService : IGoogleOAuthService
    {
        public Task<GoogleUserInfoDto?> ExchangeCodeForUserInfoAsync(string code, CancellationToken ct = default) =>
            Task.FromResult<GoogleUserInfoDto?>(null);
    }
}
