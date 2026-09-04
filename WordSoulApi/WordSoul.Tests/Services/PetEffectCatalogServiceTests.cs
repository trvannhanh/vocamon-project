using FluentAssertions;
using Moq;
using WordSoul.Application.Common;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Policies;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M06CrossFunctional")]
public sealed class PetEffectCatalogServiceTests
{
    private static readonly DateTime Now = new(2026, 9, 3, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task GetCatalog_UsesCurrentEffectiveRelease()
    {
        var release = Release("PET-EFFECTS-1.0.0", Now.AddDays(-1));
        var (service, repository, _) = CreateService();
        repository.Setup(x => x.GetEffectiveCandidateAsync(Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync(release);

        var result = await service.GetCatalogAsync();

        result.Should().ContainSingle(x => x.Code == "LEARNING_XP_MULTIPLIER");
    }

    [Fact]
    public async Task GetCatalog_CorruptPersistedDefinition_FailsClosed()
    {
        var release = Release("PET-EFFECTS-1.0.0", Now.AddDays(-1));
        release.Definitions.Single().ConsumerModule = "UNKNOWN";
        var (service, repository, _) = CreateService();
        repository.Setup(x => x.GetEffectiveCandidateAsync(Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync(release);

        var action = () => service.GetCatalogAsync();

        await action.Should().ThrowAsync<PetEffectCatalogInvalidException>();
    }

    [Fact]
    public async Task CreateRelease_NormalizesAndPersistsImmutableSnapshot()
    {
        var existing = Release("PET-EFFECTS-1.0.0", Now.AddDays(-10));
        var (service, repository, unitOfWork) = CreateService();
        repository.Setup(x => x.GetReleasesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);
        PetEffectCatalogRelease? saved = null;
        repository.Setup(x => x.AddReleaseAsync(It.IsAny<PetEffectCatalogRelease>(), It.IsAny<CancellationToken>()))
            .Callback<PetEffectCatalogRelease, CancellationToken>((x, _) => saved = x)
            .Returns(Task.CompletedTask);

        var result = await service.CreateReleaseAsync(ReleaseRequest(" pet-effects-1.1.0 ", Now.AddDays(1)), 42);

        result.Version.Should().Be("PET-EFFECTS-1.1.0");
        saved.Should().NotBeNull();
        saved!.Definitions.Single().Code.Should().Be("LEARNING_XP_MULTIPLIER");
        saved.Definitions.Single().CreatedAtUtc.Should().Be(Now);
        saved.GovernanceContractVersion.Should().Be(PetEffectCatalogService.GovernanceContractVersion);
        saved.BalanceSimulationDecision.Should().Be("PASS");
        saved.BalanceSimulationFingerprint.Should().HaveLength(64);
        saved.ApprovedByUserId.Should().Be(42);
        saved.ApprovedAtUtc.Should().Be(Now);
        result.ApprovalNote.Should().Be("Reviewed against the balance thresholds.");
        result.AssetMutationPolicy.Should().Be(PetEffectCatalogService.AssetMutationPolicy);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("PET-EFFECTS-1.0.0", "DUPLICATE_POLICY_VERSION")]
    [InlineData("PET-EFFECTS-0.9.0", "NON_MONOTONIC_POLICY_VERSION")]
    public async Task CreateRelease_InvalidVersion_DoesNotWrite(string version, string issue)
    {
        var existing = Release("PET-EFFECTS-1.0.0", Now.AddDays(-10));
        var (service, repository, unitOfWork) = CreateService();
        repository.Setup(x => x.GetReleasesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        var action = () => service.CreateReleaseAsync(ReleaseRequest(version, Now.AddDays(1)), 42);

        var exception = await action.Should().ThrowAsync<PetEffectReleaseInvalidException>();
        exception.Which.IssueCodes.Should().Contain(issue);
        repository.Verify(x => x.AddReleaseAsync(It.IsAny<PetEffectCatalogRelease>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateRelease_NonUtcOrRetroactiveEffectiveTime_IsRejected()
    {
        var existing = Release("PET-EFFECTS-1.0.0", Now);
        var (service, repository, _) = CreateService();
        repository.Setup(x => x.GetReleasesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);
        var request = ReleaseRequest("PET-EFFECTS-1.1.0", DateTime.SpecifyKind(Now.AddDays(-1), DateTimeKind.Local));

        var action = () => service.CreateReleaseAsync(request, 42);

        var exception = await action.Should().ThrowAsync<PetEffectReleaseInvalidException>();
        exception.Which.IssueCodes.Should().Contain([
            "EFFECTIVE_FROM_NOT_UTC", "RETROACTIVE_EFFECTIVE_TIME", "NON_MONOTONIC_EFFECTIVE_TIME"
        ]);
    }

    [Fact]
    public async Task CreateRelease_MissingSimulationOrApproval_DoesNotWrite()
    {
        var (service, repository, unitOfWork) = CreateService();
        repository.Setup(x => x.GetReleasesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var request = ReleaseRequest("PET-EFFECTS-1.1.0", Now.AddDays(1));
        request.ApprovalNote = "short";
        request.BalanceSimulation = null;

        var action = () => service.CreateReleaseAsync(request, 42);

        var exception = await action.Should().ThrowAsync<PetEffectReleaseInvalidException>();
        exception.Which.IssueCodes.Should().Contain(["INVALID_APPROVAL_NOTE", "MISSING_BALANCE_SIMULATION"]);
        repository.Verify(x => x.AddReleaseAsync(It.IsAny<PetEffectCatalogRelease>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateRelease_BlockedSimulation_DoesNotWrite()
    {
        var (service, repository, unitOfWork) = CreateService();
        repository.Setup(x => x.GetReleasesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var request = ReleaseRequest("PET-EFFECTS-1.1.0", Now.AddDays(1));
        request.Definitions.Single().MaximumValue = 1.4m;
        request.BalanceSimulation!.LearningContributions =
        [
            new PetEffectContributionDto
            {
                EffectCode = "LEARNING_XP_MULTIPLIER", SourceKey = "SIM:MAX", Value = 1.4m
            }
        ];

        var action = () => service.CreateReleaseAsync(request, 42);

        var exception = await action.Should().ThrowAsync<PetEffectReleaseInvalidException>();
        exception.Which.IssueCodes.Should().Contain([
            "BALANCE_SIMULATION_BLOCKED", "LEARNING_XP_MULTIPLIER_ABOVE_RELEASE_THRESHOLD"
        ]);
        repository.Verify(x => x.AddReleaseAsync(It.IsAny<PetEffectCatalogRelease>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateRelease_UnauthenticatedApprover_IsRejectedBeforeReadOrWrite()
    {
        var (service, repository, unitOfWork) = CreateService();

        var action = () => service.CreateReleaseAsync(
            ReleaseRequest("PET-EFFECTS-1.1.0", Now.AddDays(1)), 0);

        await action.Should().ThrowAsync<UnauthorizedAccessException>();
        repository.Verify(x => x.GetReleasesAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateRelease_SimulationMissingGovernedMetric_DoesNotWrite()
    {
        var (service, repository, unitOfWork) = CreateService();
        repository.Setup(x => x.GetReleasesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var request = ReleaseRequest("PET-EFFECTS-1.1.0", Now.AddDays(1));
        request.BalanceSimulation!.LearningContributions = [];

        var action = () => service.CreateReleaseAsync(request, 42);

        var exception = await action.Should().ThrowAsync<PetEffectReleaseInvalidException>();
        exception.Which.IssueCodes.Should().Contain("SIMULATION_MISSING_LEARNING_LEARNING_XP_MULTIPLIER");
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Compose_PinnedOldVersion_DoesNotUseCurrentRelease()
    {
        var oldRelease = Release("PET-EFFECTS-1.0.0", Now.AddDays(-10), Now.AddDays(-5));
        var (service, repository, _) = CreateService();
        repository.Setup(x => x.GetReleaseByVersionAsync("PET-EFFECTS-1.0.0", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(oldRelease);
        var request = ComposeRequest("PET-EFFECTS-1.0.0");

        var result = await service.ComposeAsync(request);

        result.PolicyVersion.Should().Be("PET-EFFECTS-1.0.0");
        result.ResolvedAtUtc.Should().Be(Now);
        result.Effects.Single().Value.Should().Be(1.1m);
        repository.Verify(x => x.GetEffectiveCandidateAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Compose_UnpinnedRequest_ResolvesAndReturnsCurrentPolicyVersion()
    {
        var current = Release("PET-EFFECTS-1.1.0", Now.AddDays(-1));
        var (service, repository, _) = CreateService();
        repository.Setup(x => x.GetEffectiveCandidateAsync(Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync(current);
        var request = ComposeRequest("PET-EFFECTS-1.0.0");
        request.PolicyVersion = null;

        var result = await service.ComposeAsync(request);

        result.PolicyVersion.Should().Be("PET-EFFECTS-1.1.0");
        result.IsEmergencyDisabled.Should().BeFalse();
    }

    [Fact]
    public async Task Compose_EmergencyDisabledVersion_ReturnsNoEffects()
    {
        var release = Release("PET-EFFECTS-1.0.0", Now.AddDays(-1));
        release.IsEmergencyDisabled = true;
        var (service, repository, _) = CreateService();
        repository.Setup(x => x.GetReleaseByVersionAsync("PET-EFFECTS-1.0.0", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(release);

        var result = await service.ComposeAsync(ComposeRequest("PET-EFFECTS-1.0.0"));

        result.IsEmergencyDisabled.Should().BeTrue();
        result.Effects.Should().BeEmpty();
    }

    [Fact]
    public async Task Compose_EmergencyDisabledVersion_WinsOverCorruptCatalog()
    {
        var release = Release("PET-EFFECTS-1.0.0", Now.AddDays(-1));
        release.IsEmergencyDisabled = true;
        release.Definitions.Single().ConsumerModule = "UNKNOWN";
        var (service, repository, _) = CreateService();
        repository.Setup(x => x.GetReleaseByVersionAsync("PET-EFFECTS-1.0.0", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(release);

        var result = await service.ComposeAsync(ComposeRequest("PET-EFFECTS-1.0.0"));

        result.IsEmergencyDisabled.Should().BeTrue();
        result.Effects.Should().BeEmpty();
    }

    [Fact]
    public async Task GetCatalog_EmergencyDisabledCurrentRelease_IsUnavailable()
    {
        var release = Release("PET-EFFECTS-1.0.0", Now.AddDays(-1));
        release.IsEmergencyDisabled = true;
        var (service, repository, _) = CreateService();
        repository.Setup(x => x.GetEffectiveCandidateAsync(Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync(release);

        var action = () => service.GetCatalogAsync();

        var exception = await action.Should().ThrowAsync<PetEffectPolicyUnavailableException>();
        exception.Which.ReasonCode.Should().Be("EMERGENCY_DISABLED");
    }

    [Fact]
    public async Task EmergencyDisable_IsAuditedAndIdempotent()
    {
        var release = Release("PET-EFFECTS-1.0.0", Now.AddDays(-1));
        var (service, repository, unitOfWork) = CreateService();
        repository.Setup(x => x.GetReleaseByVersionAsync("PET-EFFECTS-1.0.0", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(release);
        var request = new EmergencyDisablePetEffectReleaseRequestDto { Reason = "Balance incident under investigation" };

        await service.EmergencyDisableAsync("PET-EFFECTS-1.0.0", request, 42);
        await service.EmergencyDisableAsync("PET-EFFECTS-1.0.0", request, 42);

        release.IsEmergencyDisabled.Should().BeTrue();
        release.EmergencyDisabledAtUtc.Should().Be(Now);
        release.EmergencyDisabledByUserId.Should().Be(42);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CurrentRelease_ExpiredLatestCandidate_DoesNotFallback()
    {
        var expired = Release("PET-EFFECTS-1.1.0", Now.AddDays(-2), Now.AddDays(-1));
        var (service, repository, _) = CreateService();
        repository.Setup(x => x.GetEffectiveCandidateAsync(Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expired);

        var action = () => service.GetCatalogAsync();

        var exception = await action.Should().ThrowAsync<PetEffectPolicyUnavailableException>();
        exception.Which.ReasonCode.Should().Be("LATEST_RELEASE_EXPIRED");
    }

    [Fact]
    public async Task SimulateBalance_PinnedRelease_IsReadOnlyAndReturnsReleaseGate()
    {
        var release = Release("PET-EFFECTS-1.1.0", Now.AddDays(-1));
        foreach (var definition in new[]
        {
            BattleDefinition(BattlePetEffectBoundaryPolicy.MaxHpMultiplier, "MULTIPLIER", 1m, 1.25m, 100),
            BattleDefinition(BattlePetEffectBoundaryPolicy.DamageMultiplier, "MULTIPLIER", 1m, 1.2m, 200),
            BattleDefinition(BattlePetEffectBoundaryPolicy.DamageReduction, "RATIO_DELTA", 0m, 0.2m, 300)
        }) release.Definitions.Add(definition);
        var (service, repository, unitOfWork) = CreateService();
        repository.Setup(x => x.GetReleaseByVersionAsync("PET-EFFECTS-1.1.0", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(release);

        var result = await service.SimulateBalanceAsync(new PetEffectBalanceSimulationRequestDto
        {
            PolicyVersion = "PET-EFFECTS-1.1.0",
            LearningContributions = [new() { EffectCode = "LEARNING_XP_MULTIPLIER", SourceKey = "SIM:LEARN", Value = 1.4m }],
            PveContributions = [new() { EffectCode = BattlePetEffectBoundaryPolicy.DamageMultiplier, SourceKey = "SIM:PVE", Value = 1.2m }],
            PvpContributions = [new() { EffectCode = BattlePetEffectBoundaryPolicy.DamageMultiplier, SourceKey = "SIM:PVP", Value = 1.1m }]
        });

        result.ReleaseDecision.Should().Be("BLOCK_RELEASE");
        result.PolicyVersion.Should().Be("PET-EFFECTS-1.1.0");
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static (PetEffectCatalogService Service, Mock<IPetEffectRepository> Repository, Mock<IUnitOfWork> UnitOfWork)
        CreateService()
    {
        var repository = new Mock<IPetEffectRepository>();
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.SetupGet(x => x.PetEffect).Returns(repository.Object);
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        return (new PetEffectCatalogService(unitOfWork.Object, new FixedTimeProvider(Now)), repository, unitOfWork);
    }

    private static CreatePetEffectReleaseRequestDto ReleaseRequest(string version, DateTime effectiveFrom) => new()
    {
        Version = version,
        EffectiveFromUtc = effectiveFrom,
        ApprovalNote = "Reviewed against the balance thresholds.",
        BalanceSimulation = new PetEffectBalanceSimulationRequestDto
        {
            LearningContributions =
            [
                new PetEffectContributionDto
                {
                    EffectCode = "LEARNING_XP_MULTIPLIER", SourceKey = "SIM:EXPECTED_MAX", Value = 1.3m
                }
            ]
        },
        Definitions = [DefinitionRequest()]
    };

    private static ComposePetEffectsRequestDto ComposeRequest(string version) => new()
    {
        PolicyVersion = version,
        ConsumerModule = "M03",
        Contributions = [new PetEffectContributionDto
        {
            EffectCode = "LEARNING_XP_MULTIPLIER", SourceKey = "PET:1", Value = 1.1m
        }]
    };

    private static PetEffectCatalogRelease Release(string version, DateTime from, DateTime? until = null) => new()
    {
        Version = version,
        EffectiveFromUtc = from,
        EffectiveUntilUtc = until,
        Definitions = [Definition()]
    };

    private static UpsertPetEffectDefinitionDto DefinitionRequest() => new()
    {
        Code = " learning_xp_multiplier ",
        DisplayName = "XP multiplier",
        Description = "Bonus XP without changing academic correctness.",
        ConsumerModule = " m03 ",
        Unit = " multiplier ",
        MinimumValue = 1m,
        MaximumValue = 1.4m,
        ApplicationOrder = 100,
        MissingBehavior = " use_baseline ",
        MissingValue = 1m
    };

    private static PetEffectDefinition Definition() => new()
    {
        Code = "LEARNING_XP_MULTIPLIER",
        DisplayName = "XP multiplier",
        Description = "Test effect",
        ConsumerModule = "M03",
        Unit = "MULTIPLIER",
        MinimumValue = 1m,
        MaximumValue = 1.4m,
        ApplicationOrder = 100,
        MissingBehavior = "USE_BASELINE",
        MissingValue = 1m
    };

    private static PetEffectDefinition BattleDefinition(
        string code, string unit, decimal minimum, decimal maximum, int order) => new()
        {
            Code = code,
            DisplayName = code,
            Description = "Battle simulation effect",
            ConsumerModule = "M08",
            Unit = unit,
            MinimumValue = minimum,
            MaximumValue = maximum,
            ApplicationOrder = order,
            MissingBehavior = "NO_EFFECT"
        };

    private sealed class FixedTimeProvider(DateTime utcNow) : ITimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }
}
