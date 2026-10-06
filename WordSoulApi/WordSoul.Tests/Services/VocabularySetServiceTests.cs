using FluentAssertions;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Moq;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M02CrossFunctional")]
public class VocabularySetServiceTests
{
    // ─── Deps ──────────────────────────────────────────────────────────────────
    private record Deps(
        Mock<IUnitOfWork>                    Uow,
        Mock<IVocabularySetRepository>       VocabSetRepo,
        Mock<IVocabularyRepository>          VocabRepo,
        Mock<IUserRepository>                UserRepo,
        Mock<IPetRepository>                 PetRepo,
        Mock<IUserVocabularySetRepository>   UserVocabSetRepo,
        Mock<ISystemConfigurationRepository> SysConfigRepo,
        Mock<IAiVocabularyContentService>    AiContent,
        Mock<ITtsSynthesisService>           Speech,
        Mock<IVocabularyAiCacheService>      AiCache,
        Mock<IAiContentModerationService>    AiModeration,
        Mock<IDbContextTransaction>           Transaction);

    // ─── Factory ───────────────────────────────────────────────────────────────
    private static (VocabularySetService service, Deps deps) CreateService()
    {
        var uow              = new Mock<IUnitOfWork>();
        var vocabSetRepo     = new Mock<IVocabularySetRepository>();
        var vocabRepo        = new Mock<IVocabularyRepository>();
        var userRepo         = new Mock<IUserRepository>();
        var petRepo          = new Mock<IPetRepository>();
        var userVocabSetRepo = new Mock<IUserVocabularySetRepository>();
        var sysConfigRepo    = new Mock<ISystemConfigurationRepository>();
        var aiContent        = new Mock<IAiVocabularyContentService>();
        var speech           = new Mock<ITtsSynthesisService>();
        var aiCache          = new Mock<IVocabularyAiCacheService>();
        var aiModeration     = new Mock<IAiContentModerationService>();
        var transaction      = new Mock<IDbContextTransaction>();
        transaction.Setup(item => item.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        transaction.Setup(item => item.RollbackAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        transaction.Setup(item => item.DisposeAsync())
            .Returns(ValueTask.CompletedTask);
        aiContent.SetupGet(service => service.GenerationProfile).Returns(new AiVocabularyGenerationProfile(
            "FAKE",
            "model-v1",
            AiVocabularyContentContract.PromptVersion,
            AiVocabularyContentContract.Version,
            AiVocabularyQualityPolicy.Version));

        uow.Setup(u => u.VocabularySet).Returns(vocabSetRepo.Object);
        uow.Setup(u => u.Vocabulary).Returns(vocabRepo.Object);
        uow.Setup(u => u.User).Returns(userRepo.Object);
        uow.Setup(u => u.Pet).Returns(petRepo.Object);
        uow.Setup(u => u.UserVocabularySet).Returns(userVocabSetRepo.Object);
        uow.Setup(u => u.SystemConfiguration).Returns(sysConfigRepo.Object);
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
           .ReturnsAsync(1);
        uow.Setup(u => u.BeginTransactionAsync(
                It.IsAny<System.Data.IsolationLevel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(transaction.Object);

        var service = new VocabularySetService(
            uow.Object,
            new Mock<ILogger<VocabularySetService>>().Object,
            aiContent.Object,
            speech.Object,
            aiCache.Object,
            aiModeration.Object);

        return (service, new Deps(uow, vocabSetRepo, vocabRepo, userRepo, petRepo,
            userVocabSetRepo, sysConfigRepo, aiContent, speech, aiCache, aiModeration, transaction));
    }

    // ─── Entity helpers ────────────────────────────────────────────────────────
    private static VocabularySet MakeSet(int id = 1, string title = "Test Set",
        int? createdById = null, bool isPublic = false) =>
        new VocabularySet { Id = id, Title = title, CreatedById = createdById, IsPublic = isPublic };

    private static Vocabulary MakeVocab(int id = 1, string word = "hello", int? creatorId = null) =>
        new Vocabulary
        {
            Id = id,
            Word = word,
            Meaning = "default meaning",
            CreatorId = creatorId,
            PartOfSpeech = PartOfSpeech.Noun,
            PublicationStatus = VocabularyPublicationStatus.Published
        };

    private static User MakeUser(int id = 1) =>
        new User { Id = id, Email = $"u{id}@test.com" };

    // ─── Setup helper: configure pet repo to always return enough pets ─────────
    private static void SetupPetRepo(Mock<IPetRepository> petRepo) =>
        petRepo.Setup(r => r.GetRandomPetsByRarityAsync(
                It.IsAny<PetRarity>(), It.IsAny<int>(),
                It.IsAny<IEnumerable<PetType>?>(), It.IsAny<CancellationToken>()))
            .Returns<PetRarity, int, IEnumerable<PetType>?, CancellationToken>((_, count, _, _) =>
                Task.FromResult(
                    Enumerable.Range(1, count)
                        .Select(i => new Pet { Id = i, Name = $"Pet{i}" })
                        .ToList()));

    // ============================================================================
    // CreateVocabularySetAsync
    // ============================================================================

    [Fact]
    public async Task Create_EmptyTitle_ThrowsArgumentException()
    {
        var (service, _) = CreateService();
        var dto = new CreateVocabularySetDto { Title = "   ", VocabularyIds = [] };

        var act = () => service.CreateVocabularySetAsync(dto, null, 1);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task Create_UserNotFound_ThrowsKeyNotFoundException()
    {
        var (service, deps) = CreateService();
        deps.UserRepo.Setup(r => r.GetUserByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        var dto = new CreateVocabularySetDto { Title = "My Set", VocabularyIds = [1] };

        var act = () => service.CreateVocabularySetAsync(dto, null, 1);

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*User 1*");
    }

    [Fact]
    public async Task Create_DuplicateVocabIds_ThrowsArgumentException()
    {
        var (service, deps) = CreateService();
        deps.UserRepo.Setup(r => r.GetUserByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeUser(1));
        var dto = new CreateVocabularySetDto { Title = "My Set", VocabularyIds = [1, 2, 1] };

        var act = () => service.CreateVocabularySetAsync(dto, null, 1);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*unique*");
    }

    [Fact]
    public async Task Create_TooManyVocabs_ThrowsArgumentException()
    {
        var (service, deps) = CreateService();
        deps.UserRepo.Setup(r => r.GetUserByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeUser(1));
        var dto = new CreateVocabularySetDto
        {
            Title = "My Set",
            VocabularyIds = Enumerable.Range(1, 51).ToList()
        };

        var act = () => service.CreateVocabularySetAsync(dto, null, 1);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*50*");
    }

    [Fact]
    public async Task Create_VocabNotFound_ThrowsKeyNotFoundException()
    {
        var (service, deps) = CreateService();
        deps.UserRepo.Setup(r => r.GetUserByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeUser(1));
        deps.VocabRepo.Setup(r => r.GetVocabularyByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vocabulary?)null);
        var dto = new CreateVocabularySetDto { Title = "My Set", VocabularyIds = [99] };

        var act = () => service.CreateVocabularySetAsync(dto, null, 1);

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*99*");
    }

    [Fact]
    public async Task Create_DeprecatedVocabulary_RejectsNewMembership()
    {
        var (service, deps) = CreateService();
        deps.UserRepo.Setup(r => r.GetUserByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeUser(1));
        var deprecated = MakeVocab(12);
        deprecated.RetirementStatus = VocabularyRetirementStatus.Deprecated;
        deps.VocabRepo.Setup(r => r.GetVocabularyByIdAsync(12, It.IsAny<CancellationToken>()))
            .ReturnsAsync(deprecated);
        var dto = new CreateVocabularySetDto { Title = "My Set", VocabularyIds = [12] };

        var act = () => service.CreateVocabularySetAsync(dto, null, 1);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("RETIRED_VOCABULARY_CANNOT_BE_ADDED_TO_SET");
        deps.VocabSetRepo.Verify(r => r.CreateVocabularySetAsync(
            It.IsAny<VocabularySet>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_NotEnoughPets_ThrowsInvalidOperationException()
    {
        var (service, deps) = CreateService();
        deps.UserRepo.Setup(r => r.GetUserByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeUser(1));
        deps.VocabRepo.Setup(r => r.GetVocabularyByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeVocab(1));
        // Pet repo always returns empty list → not enough pets
        deps.PetRepo.Setup(r => r.GetRandomPetsByRarityAsync(
                It.IsAny<PetRarity>(), It.IsAny<int>(),
                It.IsAny<IEnumerable<PetType>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var dto = new CreateVocabularySetDto { Title = "My Set", VocabularyIds = [1] };

        var act = () => service.CreateVocabularySetAsync(dto, null, 1);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Not enough*");
    }

    [Fact]
    public async Task Create_ValidInput_ReturnsVocabularySetDto()
    {
        var (service, deps) = CreateService();
        deps.UserRepo.Setup(r => r.GetUserByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeUser(1));
        deps.VocabRepo.Setup(r => r.GetVocabularyByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeVocab(1));
        SetupPetRepo(deps.PetRepo);
        deps.VocabSetRepo
            .Setup(r => r.CreateVocabularySetAsync(It.IsAny<VocabularySet>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((VocabularySet s, CancellationToken _) => s);
        deps.UserVocabSetRepo
            .Setup(r => r.AddVocabularySetToUserAsync(It.IsAny<UserVocabularySet>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var dto = new CreateVocabularySetDto { Title = "My Set", VocabularyIds = [1] };

        var result = await service.CreateVocabularySetAsync(dto, null, 1);

        result.Should().NotBeNull();
        result.Title.Should().Be("My Set");
        deps.VocabSetRepo.Verify(repository => repository.CreateVocabularySetAsync(
            It.Is<VocabularySet>(set =>
                set.RewardConfiguration != null &&
                set.RewardConfiguration.Version == 1 &&
                set.SetRewardPets.Count > 0 &&
                set.SetRewardPets.All(reward => reward.ConfigVersion == 1)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ============================================================================
    // GetVocabularySetByIdAsync
    // ============================================================================

    [Fact]
    public async Task GetById_NotFound_ReturnsNull()
    {
        var (service, deps) = CreateService();
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((VocabularySet?)null);

        var result = await service.GetVocabularySetByIdAsync(99);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetById_Found_ReturnsDetailDto()
    {
        var (service, deps) = CreateService();
        var set = MakeSet(id: 5, title: "My Vocab Set");
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);

        var result = await service.GetVocabularySetByIdAsync(5);

        result.Should().NotBeNull();
        result!.Id.Should().Be(5);
        result.Title.Should().Be("My Vocab Set");
    }

    // ============================================================================
    // GetAllVocabularySetsAsync
    // ============================================================================

    [Fact]
    public async Task GetAll_ReturnsMappedList()
    {
        var (service, deps) = CreateService();
        var sets = new List<VocabularySet> { MakeSet(id: 1, title: "Set A"), MakeSet(id: 2, title: "Set B") };
        deps.VocabSetRepo
            .Setup(r => r.GetAllVocabularySetsAsync(
                It.IsAny<string?>(), It.IsAny<VocabularySetTheme?>(), It.IsAny<VocabularyDifficultyLevel?>(),
                It.IsAny<DateTime?>(), It.IsAny<bool?>(), It.IsAny<int?>(),
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(sets);

        var result = await service.GetAllVocabularySetsAsync();

        result.Should().HaveCount(2);
        result.Select(s => s.Title).Should().Contain(["Set A", "Set B"]);
    }

    // ============================================================================
    // UpdateVocabularySetAsync
    // ============================================================================

    [Fact]
    public async Task Update_EmptyTitle_ThrowsArgumentException()
    {
        var (service, _) = CreateService();
        var dto = new UpdateVocabularySetDto { Title = "" };

        var act = () => service.UpdateVocabularySetAsync(1, dto);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task Update_SetNotFound_ThrowsKeyNotFoundException()
    {
        var (service, deps) = CreateService();
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((VocabularySet?)null);
        var dto = new UpdateVocabularySetDto { Title = "New Title" };

        var act = () => service.UpdateVocabularySetAsync(1, dto);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task Update_NotOwner_ThrowsUnauthorizedAccessException()
    {
        var (service, deps) = CreateService();
        var set = MakeSet(createdById: 10); // owned by user 10
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);
        var dto = new UpdateVocabularySetDto { Title = "New Title" };

        // requesting as user 99 (not owner)
        var act = () => service.UpdateVocabularySetAsync(1, dto, requestingUserId: 99);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Update_AdminNullUserId_UpdatesRegardlessOfOwner()
    {
        var (service, deps) = CreateService();
        var set = MakeSet(createdById: 10); // owned by user 10
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);
        deps.VocabSetRepo
            .Setup(r => r.UpdateVocabularySetAsync(It.IsAny<VocabularySet>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);
        var dto = new UpdateVocabularySetDto { Title = "Admin Updated" };

        // requestingUserId = null → admin bypass
        var result = await service.UpdateVocabularySetAsync(1, dto, requestingUserId: null);

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Update_Owner_Success_ReturnsDto()
    {
        var (service, deps) = CreateService();
        var set = MakeSet(id: 1, title: "Old Title", createdById: 5);
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);
        deps.VocabSetRepo
            .Setup(r => r.UpdateVocabularySetAsync(It.IsAny<VocabularySet>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);
        var dto = new UpdateVocabularySetDto { Title = "New Title" };

        var result = await service.UpdateVocabularySetAsync(1, dto, requestingUserId: 5);

        result.Should().NotBeNull();
        result!.Title.Should().Be("New Title");
    }

    [Fact]
    public async Task Update_DeprecatedVocabulary_RejectsReplacementMemberships()
    {
        var (service, deps) = CreateService();
        var set = MakeSet(id: 1, createdById: 5);
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);
        var deprecated = MakeVocab(12);
        deprecated.RetirementStatus = VocabularyRetirementStatus.Deprecated;
        deps.VocabRepo.Setup(r => r.GetVocabularyByIdAsync(12, It.IsAny<CancellationToken>()))
            .ReturnsAsync(deprecated);
        var dto = new UpdateVocabularySetDto { Title = "New Title", VocabularyIds = [12] };

        var act = () => service.UpdateVocabularySetAsync(1, dto, requestingUserId: 5);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("RETIRED_VOCABULARY_CANNOT_BE_ADDED_TO_SET");
        deps.VocabSetRepo.Verify(r => r.UpdateVocabularySetAsync(
            It.IsAny<VocabularySet>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ============================================================================
    // DeleteVocabularySetAsync
    // ============================================================================

    [Fact]
    public async Task Delete_SetNotFoundWithUserId_ThrowsKeyNotFoundException()
    {
        var (service, deps) = CreateService();
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((VocabularySet?)null);

        var act = () => service.DeleteVocabularySetAsync(1, requestingUserId: 5);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task Delete_NotOwner_ThrowsUnauthorizedAccessException()
    {
        var (service, deps) = CreateService();
        var set = MakeSet(createdById: 10);
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);

        var act = () => service.DeleteVocabularySetAsync(1, requestingUserId: 99);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Delete_AdminNullUserId_DeletesWithoutOwnerCheck()
    {
        var (service, deps) = CreateService();
        deps.VocabSetRepo.Setup(r => r.DeleteVocabularySetAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await service.DeleteVocabularySetAsync(1, requestingUserId: null);

        result.Should().BeTrue();
        deps.Uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Delete_RepoReturnsFalse_ReturnsFalse()
    {
        var (service, deps) = CreateService();
        deps.VocabSetRepo.Setup(r => r.DeleteVocabularySetAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await service.DeleteVocabularySetAsync(1, requestingUserId: null);

        result.Should().BeFalse();
        deps.Uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // ============================================================================
    // PublishVocabularySetAsync
    // ============================================================================

    [Fact]
    public async Task Publish_SetNotFound_ThrowsKeyNotFoundException()
    {
        var (service, deps) = CreateService();
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((VocabularySet?)null);

        var act = () => service.PublishVocabularySetAsync(1, requestingUserId: 5);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task Publish_NotOwner_ThrowsUnauthorizedAccessException()
    {
        var (service, deps) = CreateService();
        var set = MakeSet(createdById: 10, isPublic: false);
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);

        var act = () => service.PublishVocabularySetAsync(1, requestingUserId: 99);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Publish_AlreadyPublic_ThrowsInvalidOperationException()
    {
        var (service, deps) = CreateService();
        var set = MakeSet(createdById: 5, isPublic: true);
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);

        var act = () => service.PublishVocabularySetAsync(1, requestingUserId: 5);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Publish_Success_SetsIsPublicAndReturnsDto()
    {
        var (service, deps) = CreateService();
        var set = MakeSet(id: 1, createdById: 5, isPublic: false);
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);
        deps.VocabSetRepo
            .Setup(r => r.UpdateVocabularySetAsync(It.IsAny<VocabularySet>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);

        var result = await service.PublishVocabularySetAsync(1, requestingUserId: 5);

        result.Should().NotBeNull();
        set.IsPublic.Should().BeTrue();
        deps.Uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ============================================================================
    // UpdateVocabularyCoreAsync
    // ============================================================================

    [Fact]
    public async Task UpdateCore_SetNotFound_ThrowsKeyNotFoundException()
    {
        var (service, deps) = CreateService();
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((VocabularySet?)null);
        var dto = new UpdateVocabularyCoreDto { Word = "cat" };

        var act = () => service.UpdateVocabularyCoreAsync(1, 1, dto, userId: 5);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task UpdateCore_NotSetOwner_ThrowsUnauthorizedAccessException()
    {
        var (service, deps) = CreateService();
        var set = MakeSet(createdById: 10);
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);
        var dto = new UpdateVocabularyCoreDto { Word = "cat" };

        var act = () => service.UpdateVocabularyCoreAsync(1, 1, dto, userId: 99);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task UpdateCore_VocabNotFound_ThrowsKeyNotFoundException()
    {
        var (service, deps) = CreateService();
        var set = MakeSet(createdById: 5);
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);
        deps.VocabRepo.Setup(r => r.GetVocabularyByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vocabulary?)null);
        var dto = new UpdateVocabularyCoreDto { Word = "cat" };

        var act = () => service.UpdateVocabularyCoreAsync(1, 99, dto, userId: 5);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task UpdateCore_NotVocabCreator_ThrowsUnauthorizedAccessException()
    {
        var (service, deps) = CreateService();
        var set = MakeSet(createdById: 5);
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);
        var vocab = MakeVocab(id: 1, creatorId: 99); // owned by user 99
        deps.VocabRepo.Setup(r => r.GetVocabularyByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vocab);
        var dto = new UpdateVocabularyCoreDto { Word = "cat" };

        var act = () => service.UpdateVocabularyCoreAsync(1, 1, dto, userId: 5);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task UpdateCore_Success_ReturnsAdminVocabularyDto()
    {
        var (service, deps) = CreateService();
        var set = MakeSet(createdById: 5);
        deps.VocabSetRepo.Setup(r => r.GetVocabularySetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(set);
        var vocab = MakeVocab(id: 1, word: "hello", creatorId: 5);
        deps.VocabRepo.Setup(r => r.GetVocabularyByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vocab);
        deps.VocabRepo
            .Setup(r => r.UpdateVocabularyAsync(It.IsAny<Vocabulary>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vocabulary v, CancellationToken _) => v);
        var dto = new UpdateVocabularyCoreDto { Word = "world" };

        var result = await service.UpdateVocabularyCoreAsync(1, 1, dto, userId: 5);

        result.Should().NotBeNull();
        result!.Word.Should().Be("world");
        deps.Uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AiPreview_MoreThanTwentyItems_IsRejectedBeforeDatabaseCacheOrProvider()
    {
        var (service, deps) = CreateService();
        var request = new AiPreviewRequestDto
        {
            Words = Enumerable.Repeat("duplicate", AiPreviewRequestPolicy.MaxItems + 1).ToList()
        };

        var action = () => service.AiPreviewVocabularySetAsync(request, 7);

        var exception = await action.Should().ThrowAsync<AiPreviewBatchSizeExceededException>();
        exception.Which.SubmittedCount.Should().Be(21);
        exception.Which.MaximumCount.Should().Be(20);
        deps.VocabRepo.Verify(repo => repo.GetVocabulariesByWordsAsync(
            It.IsAny<List<string>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        deps.AiCache.Verify(cache => cache.GetAsync(
            It.IsAny<AiVocabularySemanticCacheRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        deps.AiContent.Verify(service => service.GenerateVocabularyMetadataAsync(
            It.IsAny<IReadOnlyList<AiVocabularyGenerationItemDto>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AiPreview_ExactlyTwentyItems_IsAccepted()
    {
        var (service, deps) = CreateService();
        deps.VocabRepo.Setup(repo => repo.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        deps.AiCache.Setup(cache => cache.GetAsync(
                It.IsAny<AiVocabularySemanticCacheRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiVocabularySemanticCacheReadResult(AiVocabularySemanticCacheContract.Miss));

        var result = await service.AiPreviewVocabularySetAsync(new AiPreviewRequestDto
        {
            UseAi = false,
            Words = Enumerable.Range(1, AiPreviewRequestPolicy.MaxItems)
                .Select(index => $"word-{index}")
                .ToList()
        }, 7);

        result.Should().HaveCount(AiPreviewRequestPolicy.MaxItems);
        result.Should().OnlyContain(item => item.AiReasonCode == "AI_DISABLED_BY_REQUEST");
        deps.AiContent.Verify(service => service.GenerateVocabularyMetadataAsync(
            It.IsAny<IReadOnlyList<AiVocabularyGenerationItemDto>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\tapple")]
    [InlineData("apple\r\n")]
    public async Task AiPreview_InvalidItem_IsRejectedBeforeDatabase(string word)
    {
        var (service, deps) = CreateService();

        var action = () => service.AiPreviewVocabularySetAsync(
            new AiPreviewRequestDto { Words = [word] }, 7);

        await action.Should().ThrowAsync<BadRequestException>();
        deps.VocabRepo.Verify(repo => repo.GetVocabulariesByWordsAsync(
            It.IsAny<List<string>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AiPreview_DuplicateCanonicalItems_ReturnsOneResultPerInputWithOneLookup()
    {
        var (service, deps) = CreateService();
        deps.VocabRepo.Setup(repo => repo.GetVocabulariesByWordsAsync(
                It.Is<List<string>>(words => words.SequenceEqual(new[] { "apple" })),
                7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([MakeVocab(42, "apple")]);

        var result = await service.AiPreviewVocabularySetAsync(
            new AiPreviewRequestDto { Words = ["Apple", " apple "] }, 7);

        result.Should().HaveCount(2);
        result.Should().OnlyContain(item => item.Id == 42 && item.AiStatus == AiPreviewRequestPolicy.ReusedStatus);
        deps.VocabRepo.Verify(repo => repo.GetVocabulariesByWordsAsync(
            It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AiPreview_SevereRejectionBlockSkipsCacheAndProviderAndAllowsManualEntry()
    {
        var (service, deps) = CreateService();
        deps.VocabRepo.Setup(repo => repo.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        deps.AiModeration.Setup(moderation => moderation.IsGenerationBlockedAsync(
                "fabricated", "noun", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await service.AiPreviewVocabularySetAsync(new AiPreviewRequestDto
        {
            Items = [new AiPreviewRequestItemDto { Word = "fabricated", PartOfSpeech = "noun" }]
        }, 7);

        result.Should().ContainSingle();
        result[0].AiStatus.Should().Be(AiVocabularyContentContract.Rejected);
        result[0].AiReasonCode.Should().Be(AiStagingGovernancePolicy.RejectionWarningCode);
        result[0].AiManualEntryAllowed.Should().BeTrue();
        deps.AiCache.Verify(cache => cache.GetAsync(
            It.IsAny<AiVocabularySemanticCacheRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        deps.AiContent.Verify(ai => ai.GenerateVocabularyMetadataAsync(
            It.IsAny<IReadOnlyList<AiVocabularyGenerationItemDto>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AiPreview_CatalogCollision_PrefersSystemVocabularyDeterministically()
    {
        var (service, deps) = CreateService();
        var custom = MakeVocab(3, "apple", creatorId: 7);
        custom.Meaning = "fruit";
        var system = MakeVocab(9, "Apple", creatorId: null);
        system.Meaning = "fruit";
        deps.VocabRepo.Setup(repo => repo.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([custom, system]);

        var result = await service.AiPreviewVocabularySetAsync(
            new AiPreviewRequestDto { Words = ["apple"] }, 7);

        result.Single().Id.Should().Be(9);
        result.Single().Meaning.Should().Be("fruit");
    }

    [Fact]
    public async Task AiPreview_PartialContractResult_ExposesPerItemStatusAndCachesOnlySuccess()
    {
        var (service, deps) = CreateService();
        var contentRecordId = Guid.NewGuid();
        deps.VocabRepo.Setup(repo => repo.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        deps.AiCache.Setup(cache => cache.GetAsync(
                It.IsAny<AiVocabularySemanticCacheRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiVocabularySemanticCacheReadResult(AiVocabularySemanticCacheContract.Miss));
        deps.AiModeration.Setup(service => service.StageAsync(
                7, "item-001", It.IsAny<VocabularyPreviewDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(contentRecordId);
        deps.AiContent.Setup(ai => ai.GenerateVocabularyMetadataAsync(
                It.IsAny<IReadOnlyList<AiVocabularyGenerationItemDto>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiVocabularyGenerationResultDto
            {
                ProviderCode = "FAKE",
                ModelVersion = "model-v1",
                QualityPolicyVersion = AiVocabularyQualityPolicy.Version,
                IsSafetyRejected = true,
                Status = AiVocabularyContentContract.PartialSuccess,
                Items =
                [
                    new AiVocabularyItemResultDto
                    {
                        RequestItemId = "item-001",
                        Headword = "resilience",
                        Status = AiVocabularyContentContract.Succeeded,
                        Confidence = 0.95m,
                        Content = new AiGeneratedVocabularyDto
                        {
                            Word = "resilience",
                            Meaning = "khả năng phục hồi",
                            Pronunciation = "/rɪˈzɪliəns/",
                            PartOfSpeech = "noun",
                            CefrLevel = "B2",
                            Description = "The ability to recover quickly.",
                            ExampleSentence = "Her resilience inspired everyone."
                        }
                    },
                    new AiVocabularyItemResultDto
                    {
                        RequestItemId = "item-002",
                        Headword = "adaptability",
                        Status = AiVocabularyContentContract.Uncertain,
                        ReasonCode = "AI_ITEM_LOW_CONFIDENCE",
                        Confidence = 0.42m,
                        IsSafetyRejected = true,
                        QualityFlags = ["PROVIDER_SAFETY_RATING_REJECTED"]
                    }
                ]
            });

        var result = await service.AiPreviewVocabularySetAsync(new AiPreviewRequestDto
        {
            Words = ["resilience", "adaptability"]
        }, 7);

        result[0].IsAiGenerated.Should().BeTrue();
        result[0].AiContractVersion.Should().Be(AiVocabularyContentContract.Version);
        result[0].AiProviderCode.Should().Be("FAKE");
        result[0].AiContentRecordId.Should().Be(contentRecordId);
        result[0].AiModerationStatus.Should().Be(nameof(AiContentModerationStatus.PendingReview));
        result[1].IsAiGenerated.Should().BeFalse();
        result[1].AiStatus.Should().Be(AiVocabularyContentContract.Uncertain);
        result[1].AiReasonCode.Should().Be("AI_ITEM_LOW_CONFIDENCE");
        result[1].AiSafetyRejected.Should().BeTrue();
        result[1].AiQualityPolicyVersion.Should().Be(AiVocabularyQualityPolicy.Version);
        result[1].AiQualityFlags.Should().Contain("PROVIDER_SAFETY_RATING_REJECTED");
        deps.AiCache.Verify(cache => cache.SetAsync(
            It.Is<AiVocabularySemanticCacheRequest>(request => request.Headword == "resilience"),
            It.IsAny<VocabularyPreviewDto>(), It.IsAny<CancellationToken>()), Times.Once);
        deps.AiCache.Verify(cache => cache.SetAsync(
            It.Is<AiVocabularySemanticCacheRequest>(request => request.Headword == "adaptability"),
            It.IsAny<VocabularyPreviewDto>(), It.IsAny<CancellationToken>()), Times.Never);
        deps.VocabRepo.Verify(repo => repo.CreateVocabularyAsync(
            It.IsAny<Vocabulary>(), It.IsAny<CancellationToken>()), Times.Never);
        deps.VocabSetRepo.Verify(repo => repo.CreateVocabularySetAsync(
            It.IsAny<VocabularySet>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AiPreview_ProviderFailureExposesManualEntryStateAndDoesNotStageOrCache()
    {
        var (service, deps) = CreateService();
        deps.VocabRepo.Setup(repo => repo.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        deps.AiCache.Setup(cache => cache.GetAsync(
                It.IsAny<AiVocabularySemanticCacheRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiVocabularySemanticCacheReadResult(AiVocabularySemanticCacheContract.Miss));
        deps.AiContent.Setup(ai => ai.GenerateVocabularyMetadataAsync(
                It.IsAny<IReadOnlyList<AiVocabularyGenerationItemDto>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiVocabularyGenerationResultDto
            {
                ProviderCode = "FAKE",
                ModelVersion = "model-v1",
                QualityPolicyVersion = AiVocabularyQualityPolicy.Version,
                Status = AiVocabularyContentContract.Failed,
                DegradationMode = ExternalCapabilityDegradationContract.ManualEntryOnly,
                ManualEntryAllowed = true,
                UserMessageCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable,
                Items =
                [
                    new AiVocabularyItemResultDto
                    {
                        RequestItemId = "item-001",
                        Headword = "resilience",
                        Status = AiVocabularyContentContract.Invalid,
                        ReasonCode = "AI_PROVIDER_UNAVAILABLE"
                    }
                ]
            });

        var result = await service.AiPreviewVocabularySetAsync(
            new AiPreviewRequestDto { Words = ["resilience"] }, 7);

        result.Single().IsAiGenerated.Should().BeFalse();
        result.Single().AiDegradationMode.Should().Be(ExternalCapabilityDegradationContract.ManualEntryOnly);
        result.Single().AiManualEntryAllowed.Should().BeTrue();
        result.Single().AiUserMessageCode.Should().Be(ExternalCapabilityDegradationContract.TemporarilyUnavailable);
        deps.AiCache.Verify(cache => cache.SetAsync(
            It.IsAny<AiVocabularySemanticCacheRequest>(),
            It.IsAny<VocabularyPreviewDto>(),
            It.IsAny<CancellationToken>()), Times.Never);
        deps.AiModeration.Verify(moderation => moderation.StageAsync(
            It.IsAny<int>(), It.IsAny<string>(), It.IsAny<VocabularyPreviewDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AiPreview_MissingProviderItemRetainsBatchProvenanceAndWarning()
    {
        var (service, deps) = CreateService();
        deps.VocabRepo.Setup(repo => repo.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        deps.AiCache.Setup(cache => cache.GetAsync(
                It.IsAny<AiVocabularySemanticCacheRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiVocabularySemanticCacheReadResult(AiVocabularySemanticCacheContract.Miss));
        deps.AiContent.Setup(ai => ai.GenerateVocabularyMetadataAsync(
                It.IsAny<IReadOnlyList<AiVocabularyGenerationItemDto>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiVocabularyGenerationResultDto
            {
                ProviderCode = "FAKE",
                ModelVersion = "model-v1",
                PromptVersion = "prompt-v1",
                QualityPolicyVersion = "quality-v1",
                Status = AiVocabularyContentContract.PartialSuccess,
                IssueCodes = ["AI_ITEM_RESULT_MISSING"],
                ManualEntryAllowed = true,
                UserMessageCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable,
                Items = []
            });

        var result = await service.AiPreviewVocabularySetAsync(
            new AiPreviewRequestDto { Words = ["apple", "banana"] }, 7);

        result.Should().HaveCount(2);
        result.Should().OnlyContain(item =>
            item.AiStatus == AiVocabularyContentContract.Failed &&
            item.AiReasonCode == "AI_ITEM_RESULT_MISSING" &&
            item.AiProviderCode == "FAKE" &&
            item.AiModelVersion == "model-v1" &&
            item.AiPromptVersion == "prompt-v1" &&
            item.AiQualityPolicyVersion == "quality-v1" &&
            item.AiQualityFlags.Contains("AI_ITEM_RESULT_MISSING") &&
            item.AiManualEntryAllowed);
    }

    [Fact]
    public async Task AiPreview_ExistingContentContinuesWithoutCallingExternalCapability()
    {
        var (service, deps) = CreateService();
        var existing = MakeVocab(id: 42, word: "resilience");
        existing.Meaning = "ability to recover";
        deps.VocabRepo.Setup(repo => repo.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        var result = await service.AiPreviewVocabularySetAsync(
            new AiPreviewRequestDto { Words = ["resilience"] }, 7);

        result.Single().Id.Should().Be(42);
        result.Single().IsExisting.Should().BeTrue();
        result.Single().Meaning.Should().Be("ability to recover");
        result.Single().AiStatus.Should().Be(AiPreviewRequestPolicy.ReusedStatus);
        result.Single().AiContractVersion.Should().Be(PreAiContentReusePolicy.Version);
        result.Single().AiProviderCode.Should().Be(AiPreviewRequestPolicy.CatalogSource);
        result.Single().IsReused.Should().BeTrue();
        result.Single().ReuseSource.Should().Be(PreAiContentReusePolicy.DatabaseExact);
        result.Single().ReuseRecommendation.Should().Be(PreAiContentReusePolicy.ReuseAsIs);
        deps.AiContent.Verify(ai => ai.GenerateVocabularyMetadataAsync(
            It.IsAny<IReadOnlyList<AiVocabularyGenerationItemDto>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AiPreview_DifferentPartOfSpeech_DoesNotReuseExistingSenseAndTargetsProvider()
    {
        var (service, deps) = CreateService();
        var noun = MakeVocab(14, "record");
        noun.PartOfSpeech = PartOfSpeech.Noun;
        noun.Meaning = "bản ghi";
        deps.VocabRepo.Setup(repo => repo.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([noun]);
        deps.AiCache.Setup(cache => cache.GetAsync(
                It.Is<AiVocabularySemanticCacheRequest>(request =>
                    request.PartOfSpeech == "verb" && request.SenseKey == "pos:verb"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiVocabularySemanticCacheReadResult(AiVocabularySemanticCacheContract.Miss));
        deps.AiContent.Setup(ai => ai.GenerateVocabularyMetadataAsync(
                It.Is<IReadOnlyList<AiVocabularyGenerationItemDto>>(items =>
                    items.Count == 1 && items[0].TargetPartOfSpeech == "verb"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiVocabularyGenerationResultDto
            {
                ProviderCode = "FAKE",
                ModelVersion = "model-v1",
                QualityPolicyVersion = AiVocabularyQualityPolicy.Version,
                Status = AiVocabularyContentContract.Rejected,
                Items =
                [
                    new AiVocabularyItemResultDto
                    {
                        RequestItemId = "item-001",
                        Headword = "record",
                        Status = AiVocabularyContentContract.Rejected,
                        ReasonCode = "AI_ITEM_LOW_CONFIDENCE"
                    }
                ]
            });

        var result = await service.AiPreviewVocabularySetAsync(new AiPreviewRequestDto
        {
            Items = [new AiPreviewRequestItemDto { Word = "record", PartOfSpeech = "verb" }]
        }, 7);

        result.Single().IsReused.Should().BeFalse();
        result.Single().ReuseRecommendation.Should().Be(PreAiContentReusePolicy.CallAiForNewSense);
        result.Single().ReuseReasonCode.Should().Be(PreAiContentReusePolicy.DifferentPartOfSpeech);
        result.Single().ExistingDefinitions.Should().ContainSingle(definition =>
            definition.VocabularyId == 14 && definition.PartOfSpeech == "noun");
        deps.AiContent.VerifyAll();
    }

    [Fact]
    public async Task AiPreview_UnspecifiedPartOfSpeechWithMultipleSenses_RequiresDisambiguation()
    {
        var (service, deps) = CreateService();
        var noun = MakeVocab(20, "run");
        noun.PartOfSpeech = PartOfSpeech.Noun;
        var verb = MakeVocab(21, "run");
        verb.PartOfSpeech = PartOfSpeech.Verb;
        deps.VocabRepo.Setup(repo => repo.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([noun, verb]);

        var result = await service.AiPreviewVocabularySetAsync(
            new AiPreviewRequestDto { Words = ["run"] }, 7);

        result.Single().AiStatus.Should().Be(PreAiContentReusePolicy.RequiresDisambiguation);
        result.Single().ReuseRecommendation.Should().Be(PreAiContentReusePolicy.SelectSense);
        result.Single().ExistingDefinitions.Should().HaveCount(2);
        deps.AiCache.Verify(cache => cache.GetAsync(
            It.IsAny<AiVocabularySemanticCacheRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        deps.AiContent.Verify(ai => ai.GenerateVocabularyMetadataAsync(
            It.IsAny<IReadOnlyList<AiVocabularyGenerationItemDto>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AiPreview_SamePartOfSpeechWithDifferentMeanings_RequiresDisambiguation()
    {
        var (service, deps) = CreateService();
        var financial = MakeVocab(22, "bank");
        financial.Meaning = "ngân hàng";
        var riverside = MakeVocab(23, "bank");
        riverside.Meaning = "bờ sông";
        deps.VocabRepo.Setup(repo => repo.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([financial, riverside]);

        var result = await service.AiPreviewVocabularySetAsync(new AiPreviewRequestDto
        {
            Items = [new AiPreviewRequestItemDto { Word = "bank", PartOfSpeech = "noun" }]
        }, 7);

        result.Single().AiStatus.Should().Be(PreAiContentReusePolicy.RequiresDisambiguation);
        result.Single().ExistingDefinitions.Should().HaveCount(2);
        deps.AiCache.VerifyNoOtherCalls();
        deps.AiContent.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AiPreview_MismatchedProviderSuccess_IsNotStagedOrCached()
    {
        var (service, deps) = CreateService();
        deps.VocabRepo.Setup(repo => repo.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        deps.AiCache.Setup(cache => cache.GetAsync(
                It.IsAny<AiVocabularySemanticCacheRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiVocabularySemanticCacheReadResult(AiVocabularySemanticCacheContract.Miss));
        deps.AiContent.Setup(ai => ai.GenerateVocabularyMetadataAsync(
                It.IsAny<IReadOnlyList<AiVocabularyGenerationItemDto>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiVocabularyGenerationResultDto
            {
                ProviderCode = "FAULTY",
                Items =
                [
                    new AiVocabularyItemResultDto
                    {
                        RequestItemId = "item-001",
                        Headword = "record",
                        Status = AiVocabularyContentContract.Succeeded,
                        Content = new AiGeneratedVocabularyDto
                        {
                            Word = "record",
                            PartOfSpeech = "noun"
                        }
                    }
                ]
            });

        var result = await service.AiPreviewVocabularySetAsync(new AiPreviewRequestDto
        {
            Items = [new AiPreviewRequestItemDto { Word = "record", PartOfSpeech = "verb" }]
        }, 7);

        result.Single().AiStatus.Should().Be(AiVocabularyContentContract.Invalid);
        result.Single().AiReasonCode.Should().Be("AI_ITEM_IDENTITY_MISMATCH");
        deps.AiModeration.Verify(moderation => moderation.IsGenerationBlockedAsync(
            "record", "verb", It.IsAny<CancellationToken>()), Times.Once);
        deps.AiModeration.VerifyNoOtherCalls();
        deps.AiCache.Verify(cache => cache.SetAsync(
            It.IsAny<AiVocabularySemanticCacheRequest>(), It.IsAny<VocabularyPreviewDto>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AiPreview_CacheHit_ReportsSemanticReuseAndSkipsProvider()
    {
        var (service, deps) = CreateService();
        deps.VocabRepo.Setup(repo => repo.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        deps.AiCache.Setup(cache => cache.GetAsync(
                It.Is<AiVocabularySemanticCacheRequest>(request => request.PartOfSpeech == "adjective"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiVocabularySemanticCacheReadResult(
                AiVocabularySemanticCacheContract.Hit,
                new VocabularyPreviewDto
                {
                    Word = "sustainable",
                    PartOfSpeech = "adjective",
                    IsAiGenerated = false,
                    AiContractVersion = AiVocabularyContentContract.Version,
                    AiProviderCode = "FAKE",
                    AiModelVersion = "model-v1",
                    AiPromptVersion = AiVocabularyContentContract.PromptVersion,
                    AiQualityPolicyVersion = AiVocabularyQualityPolicy.Version,
                    AiGeneratedAtUtc = DateTime.UtcNow,
                    AiGenerationCostTokens = 12
                },
                DateTime.UtcNow));

        var result = await service.AiPreviewVocabularySetAsync(new AiPreviewRequestDto
        {
            Items = [new AiPreviewRequestItemDto { Word = "sustainable", PartOfSpeech = "adjective" }]
        }, 7);

        result.Single().IsReused.Should().BeTrue();
        result.Single().ReuseSource.Should().Be(PreAiContentReusePolicy.SemanticCache);
        result.Single().ReuseReasonCode.Should().Be(PreAiContentReusePolicy.CacheHit);
        deps.AiContent.Verify(ai => ai.GenerateVocabularyMetadataAsync(
            It.IsAny<IReadOnlyList<AiVocabularyGenerationItemDto>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AiPreview_WordsAndItemsTogether_AreRejectedBeforeDatabase()
    {
        var (service, deps) = CreateService();

        var action = () => service.AiPreviewVocabularySetAsync(new AiPreviewRequestDto
        {
            Words = ["record"],
            Items = [new AiPreviewRequestItemDto { Word = "record", PartOfSpeech = "verb" }]
        }, 7);

        await action.Should().ThrowAsync<BadRequestException>();
        deps.VocabRepo.Verify(repo => repo.GetVocabulariesByWordsAsync(
            It.IsAny<List<string>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AiPreview_SameSemanticRequestAcrossUsers_CallsProviderOnlyOnce()
    {
        var (service, deps) = CreateService();
        VocabularyPreviewDto? storedPreview = null;
        deps.VocabRepo.Setup(repo => repo.GetVocabulariesByWordsAsync(
                It.IsAny<List<string>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        deps.AiCache.Setup(cache => cache.GetAsync(
                It.IsAny<AiVocabularySemanticCacheRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => storedPreview is null
                ? new AiVocabularySemanticCacheReadResult(AiVocabularySemanticCacheContract.Miss)
                : new AiVocabularySemanticCacheReadResult(
                    AiVocabularySemanticCacheContract.Hit, storedPreview, DateTime.UtcNow));
        deps.AiCache.Setup(cache => cache.SetAsync(
                It.IsAny<AiVocabularySemanticCacheRequest>(),
                It.IsAny<VocabularyPreviewDto>(),
                It.IsAny<CancellationToken>()))
            .Callback<AiVocabularySemanticCacheRequest, VocabularyPreviewDto, CancellationToken>(
                (_, preview, _) => storedPreview = preview)
            .ReturnsAsync(true);
        deps.AiModeration.Setup(moderation => moderation.StageAsync(
                It.IsAny<int>(), It.IsAny<string>(), It.IsAny<VocabularyPreviewDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => Guid.NewGuid());
        deps.AiContent.Setup(ai => ai.GenerateVocabularyMetadataAsync(
                It.IsAny<IReadOnlyList<AiVocabularyGenerationItemDto>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiVocabularyGenerationResultDto
            {
                ProviderCode = "FAKE",
                ModelVersion = "model-v1",
                QualityPolicyVersion = AiVocabularyQualityPolicy.Version,
                Status = AiVocabularyContentContract.Succeeded,
                GenerationCostTokens = 25,
                Items =
                [
                    new AiVocabularyItemResultDto
                    {
                        RequestItemId = "item-001",
                        Headword = "ubiquitous",
                        Status = AiVocabularyContentContract.Succeeded,
                        Confidence = 0.98m,
                        Content = new AiGeneratedVocabularyDto
                        {
                            Word = "ubiquitous",
                            Meaning = "phổ biến khắp nơi",
                            Pronunciation = "/juːˈbɪkwɪtəs/",
                            PartOfSpeech = "adjective",
                            CefrLevel = "C1",
                            Description = "Present everywhere.",
                            ExampleSentence = "Mobile devices are ubiquitous."
                        }
                    }
                ]
            });

        var first = await service.AiPreviewVocabularySetAsync(
            new AiPreviewRequestDto { Words = ["ubiquitous"] }, 7);
        var second = await service.AiPreviewVocabularySetAsync(
            new AiPreviewRequestDto { Words = ["ubiquitous"] }, 8);

        first.Single().AiCacheStatus.Should().Be(AiVocabularySemanticCacheContract.Miss);
        second.Single().AiCacheStatus.Should().Be(AiVocabularySemanticCacheContract.Hit);
        deps.AiContent.Verify(ai => ai.GenerateVocabularyMetadataAsync(
            It.IsAny<IReadOnlyList<AiVocabularyGenerationItemDto>>(),
            It.IsAny<CancellationToken>()), Times.Once);
        deps.AiModeration.Verify(moderation => moderation.StageAsync(
            It.IsAny<int>(), It.IsAny<string>(), It.IsAny<VocabularyPreviewDto>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    public async Task AiCreate_UsesApprovedServerSnapshotInsteadOfClientPayload()
    {
        var (service, deps) = CreateService();
        var contentRecordId = Guid.NewGuid();
        deps.AiModeration.Setup(service => service.ResolveApprovedContentAsync(
                contentRecordId, 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiGeneratedVocabularyDto
            {
                Word = "hello",
                Meaning = "xin chào",
                Pronunciation = "/həˈləʊ/",
                PartOfSpeech = "determiner",
                CefrLevel = "A1",
                Description = "A greeting used when meeting someone.",
                ExampleSentence = "Hello, it is good to see you."
            });
        deps.UserRepo.Setup(repo => repo.GetUserByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeUser(7));
        SetupPetRepo(deps.PetRepo);
        deps.Speech.Setup(service => service.SynthesizeAsync(
                It.IsAny<TtsSynthesisRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TtsSynthesisResultDto
            {
                Status = TtsSynthesisContract.Succeeded,
                AssetUrl = "https://example.test/audio.mp3"
            });
        Vocabulary? createdVocabulary = null;
        deps.VocabRepo.Setup(repo => repo.CreateVocabularyAsync(
                It.IsAny<Vocabulary>(), It.IsAny<CancellationToken>()))
            .Callback<Vocabulary, CancellationToken>((vocabulary, _) =>
            {
                vocabulary.Id = 33;
                createdVocabulary = vocabulary;
            })
            .ReturnsAsync((Vocabulary vocabulary, CancellationToken _) => vocabulary);
        deps.VocabRepo.Setup(repo => repo.GetVocabularyByIdAsync(33, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => createdVocabulary);
        deps.VocabSetRepo.Setup(repo => repo.CreateVocabularySetAsync(
                It.IsAny<VocabularySet>(), It.IsAny<CancellationToken>()))
            .Callback<VocabularySet, CancellationToken>((set, _) => set.Id = 9)
            .ReturnsAsync((VocabularySet set, CancellationToken _) => set);

        await service.AiCreateVocabularySetAsync(new AiCreateVocabularySetDto
        {
            Title = "Approved AI set",
            Theme = VocabularySetTheme.DailyLife,
            IsPublic = false,
            Vocabularies =
            [
                new VocabularyPreviewDto
                {
                    IsAiGenerated = true,
                    AiContentRecordId = contentRecordId,
                    Word = "client-tampered-word",
                    Meaning = "client-tampered-meaning",
                    ExampleSentence = "client tampered sentence"
                }
            ]
        }, null, 7);

        createdVocabulary.Should().NotBeNull();
        createdVocabulary!.Word.Should().Be("hello");
        createdVocabulary.Meaning.Should().Be("xin chào");
        createdVocabulary.PartOfSpeech.Should().Be(PartOfSpeech.Determiner);
        createdVocabulary.ImageUrl.Should().BeNull("search candidates must pass managed ingestion and rights review");
        deps.AiModeration.Verify(service => service.LinkVocabularyAsync(
            contentRecordId, 33, It.IsAny<CancellationToken>()), Times.Once);
        deps.AiModeration.Verify(service => service.ResolveApprovedContentAsync(
            contentRecordId, 7, It.IsAny<CancellationToken>()), Times.Exactly(2));
        deps.Uow.Verify(unit => unit.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AiCreate_DuplicateContentRecordId_IsRejectedBeforeMaterialization()
    {
        var (service, deps) = CreateService();
        var contentRecordId = Guid.NewGuid();

        var action = () => service.AiCreateVocabularySetAsync(new AiCreateVocabularySetDto
        {
            Title = "Duplicate AI content",
            Theme = VocabularySetTheme.DailyLife,
            Vocabularies =
            [
                new VocabularyPreviewDto
                {
                    IsAiGenerated = true,
                    AiContentRecordId = contentRecordId,
                    Word = "hello"
                },
                new VocabularyPreviewDto
                {
                    IsAiGenerated = true,
                    AiContentRecordId = contentRecordId,
                    Word = "hello-again"
                }
            ]
        }, null, 7);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_CONTENT_RECORD_DUPLICATE_IN_REQUEST");
        deps.AiModeration.VerifyNoOtherCalls();
        deps.VocabRepo.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AiCreate_ConcurrentConsumptionDetectedInsideTransaction_DoesNotSaveOrLink()
    {
        var (service, deps) = CreateService();
        var contentRecordId = Guid.NewGuid();
        var approved = new AiGeneratedVocabularyDto
        {
            Word = "hello",
            Meaning = "xin chào",
            Pronunciation = "/həˈləʊ/",
            PartOfSpeech = "interjection",
            CefrLevel = "A1",
            Description = "A greeting used when meeting someone.",
            ExampleSentence = "Hello, it is good to see you."
        };
        deps.AiModeration.SetupSequence(item => item.ResolveApprovedContentAsync(
                contentRecordId, 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(approved)
            .ThrowsAsync(new InvalidOperationException("AI_CONTENT_ALREADY_CONSUMED"));
        deps.Speech.Setup(service => service.SynthesizeAsync(
                It.IsAny<TtsSynthesisRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TtsSynthesisResultDto { Status = TtsSynthesisContract.Disabled });
        deps.VocabRepo.Setup(repo => repo.CreateVocabularyAsync(
                It.IsAny<Vocabulary>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vocabulary vocabulary, CancellationToken _) => vocabulary);

        var action = () => service.AiCreateVocabularySetAsync(new AiCreateVocabularySetDto
        {
            Title = "Concurrent consume",
            Theme = VocabularySetTheme.DailyLife,
            Vocabularies =
            [
                new VocabularyPreviewDto
                {
                    IsAiGenerated = true,
                    AiContentRecordId = contentRecordId,
                    Word = "hello"
                }
            ]
        }, null, 7);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("AI_CONTENT_ALREADY_CONSUMED");
        deps.Uow.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        deps.AiModeration.Verify(item => item.LinkVocabularyAsync(
            It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        deps.Transaction.Verify(item => item.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        deps.Transaction.Verify(item => item.DisposeAsync(), Times.Once);
    }

    [Fact]
    public async Task AiCreate_PendingContentFailsClosedBeforeMediaOrPersistence()
    {
        var (service, deps) = CreateService();
        var contentRecordId = Guid.NewGuid();
        deps.AiModeration.Setup(service => service.ResolveApprovedContentAsync(
                contentRecordId, 7, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("UNAUTHORIZED_AI_PUBLISH"));

        var action = () => service.AiCreateVocabularySetAsync(new AiCreateVocabularySetDto
        {
            Title = "Pending set",
            Theme = VocabularySetTheme.DailyLife,
            Vocabularies =
            [
                new VocabularyPreviewDto
                {
                    IsAiGenerated = true,
                    AiContentRecordId = contentRecordId,
                    Word = "hello"
                }
            ]
        }, null, 7);

        await action.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("UNAUTHORIZED_AI_PUBLISH");
        deps.Speech.VerifyNoOtherCalls();
        deps.VocabRepo.Verify(repo => repo.CreateVocabularyAsync(
            It.IsAny<Vocabulary>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddNewVocabulary_TtsDisabledStillCreatesManualContentWithoutAudio()
    {
        var (service, deps) = CreateService();
        var setVocabularyRepository = new Mock<ISetVocabularyRepository>();
        deps.Uow.SetupGet(unit => unit.SetVocabulary).Returns(setVocabularyRepository.Object);
        deps.VocabSetRepo.Setup(repo => repo.GetVocabularySetByIdAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeSet(9, createdById: 7));
        deps.Speech.Setup(tts => tts.SynthesizeAsync(
                It.IsAny<TtsSynthesisRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TtsSynthesisResultDto
            {
                Status = TtsSynthesisContract.Disabled,
                FailureCode = "TTS_LIVE_DISABLED"
            });
        deps.VocabRepo.Setup(repo => repo.CreateVocabularyAsync(
                It.IsAny<Vocabulary>(), It.IsAny<CancellationToken>()))
            .Callback<Vocabulary, CancellationToken>((vocabulary, _) => vocabulary.Id = 44)
            .ReturnsAsync((Vocabulary vocabulary, CancellationToken _) => vocabulary);
        setVocabularyRepository.Setup(repo => repo.GetVocabularyOrderMaxAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        setVocabularyRepository.Setup(repo => repo.CreateSetVocabularyAsync(
                It.IsAny<SetVocabulary>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SetVocabulary relation, CancellationToken _) => relation);

        var result = await service.AddNewVocabularyToSetAsync(9, new VocabularyPreviewDto
        {
            Word = "eloquent",
            Meaning = "fluent or persuasive",
            PartOfSpeech = "auxiliaryverb",
            CefrLevel = "C1"
        }, 7);

        result.Id.Should().Be(44);
        result.PartOfSpeech.Should().Be(nameof(PartOfSpeech.AuxiliaryVerb));
        result.PronunciationUrl.Should().BeNull();
        deps.VocabRepo.Verify(repo => repo.CreateVocabularyAsync(
            It.Is<Vocabulary>(vocabulary => vocabulary.Word == "eloquent" && vocabulary.PronunciationUrl == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AddNewAiVocabulary_ConsumesApprovedRecordInsideSerializableTransaction()
    {
        var (service, deps) = CreateService();
        var contentRecordId = Guid.NewGuid();
        var setVocabularyRepository = new Mock<ISetVocabularyRepository>();
        deps.Uow.SetupGet(unit => unit.SetVocabulary).Returns(setVocabularyRepository.Object);
        deps.VocabSetRepo.Setup(repo => repo.GetVocabularySetByIdAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeSet(9, createdById: 7));
        deps.AiModeration.Setup(item => item.ResolveApprovedContentAsync(
                contentRecordId, 7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiGeneratedVocabularyDto
            {
                Word = "the",
                Meaning = "mạo từ xác định",
                Pronunciation = "/ðə/",
                PartOfSpeech = "determiner",
                CefrLevel = "A1",
                Description = "Used before a specific noun.",
                ExampleSentence = "The book is open."
            });
        deps.Speech.Setup(tts => tts.SynthesizeAsync(
                It.IsAny<TtsSynthesisRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TtsSynthesisResultDto { Status = TtsSynthesisContract.Disabled });
        Vocabulary? createdVocabulary = null;
        deps.VocabRepo.Setup(repo => repo.CreateVocabularyAsync(
                It.IsAny<Vocabulary>(), It.IsAny<CancellationToken>()))
            .Callback<Vocabulary, CancellationToken>((vocabulary, _) =>
            {
                vocabulary.Id = 45;
                createdVocabulary = vocabulary;
            })
            .ReturnsAsync((Vocabulary vocabulary, CancellationToken _) => vocabulary);
        setVocabularyRepository.Setup(repo => repo.GetVocabularyOrderMaxAsync(
                9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        setVocabularyRepository.Setup(repo => repo.CreateSetVocabularyAsync(
                It.IsAny<SetVocabulary>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SetVocabulary relation, CancellationToken _) => relation);

        var result = await service.AddNewVocabularyToSetAsync(9, new VocabularyPreviewDto
        {
            IsAiGenerated = true,
            AiContentRecordId = contentRecordId,
            Word = "client-value"
        }, 7);

        result.Id.Should().Be(45);
        createdVocabulary!.PublicationStatus.Should().Be(VocabularyPublicationStatus.Published);
        deps.AiModeration.Verify(item => item.ResolveApprovedContentAsync(
            contentRecordId, 7, It.IsAny<CancellationToken>()), Times.Exactly(2));
        deps.AiModeration.Verify(item => item.LinkVocabularyAsync(
            contentRecordId, 45, It.IsAny<CancellationToken>()), Times.Once);
        deps.Uow.Verify(unit => unit.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("determiner", PartOfSpeech.Determiner)]
    [InlineData("auxiliaryverb", PartOfSpeech.AuxiliaryVerb)]
    [InlineData("particle", PartOfSpeech.Particle)]
    public void PartOfSpeechMapper_PreservesSupportedEditorValues(
        string input,
        PartOfSpeech expected)
    {
        var mapper = typeof(VocabularySetService).GetMethod(
            "MapPartOfSpeech",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        mapper.Should().NotBeNull();
        mapper!.Invoke(null, [input]).Should().Be(expected);
    }
}
