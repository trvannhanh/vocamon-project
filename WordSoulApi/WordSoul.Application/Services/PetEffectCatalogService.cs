using System.Text.RegularExpressions;
using WordSoul.Application.Common;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;

namespace WordSoul.Application.Services;

public sealed partial class PetEffectCatalogService(IUnitOfWork uow, ITimeProvider timeProvider)
    : IPetEffectCatalogService
{
    public async Task<IReadOnlyList<PetEffectDefinitionDto>> GetCatalogAsync(CancellationToken ct = default)
    {
        var release = await ResolveCurrentReleaseAsync(ct);
        if (release.IsEmergencyDisabled) throw new PetEffectPolicyUnavailableException("EMERGENCY_DISABLED");
        EnsureValidCatalog(release.Definitions.ToList());
        return release.Definitions.Select(Map).ToList();
    }

    public async Task<PetEffectDefinitionDto> GetByCodeAsync(string code, CancellationToken ct = default)
    {
        var release = await ResolveCurrentReleaseAsync(ct);
        if (release.IsEmergencyDisabled) throw new PetEffectPolicyUnavailableException("EMERGENCY_DISABLED");
        EnsureValidCatalog(release.Definitions.ToList());
        var normalized = code.Trim().ToUpperInvariant();
        return release.Definitions.SingleOrDefault(x => x.Code == normalized) is { } effect
            ? Map(effect)
            : throw new KeyNotFoundException("Pet effect definition was not found.");
    }

    public async Task<PetEffectCatalogReleaseDto> GetReleaseAsync(
        string version, CancellationToken ct = default)
    {
        var release = await uow.PetEffect.GetReleaseByVersionAsync(NormalizeVersion(version), false, ct)
            ?? throw new KeyNotFoundException("Pet effect catalog release was not found.");
        EnsureValidCatalog(release.Definitions.ToList());
        return MapRelease(release, UtcNow());
    }

    public async Task<PetEffectCatalogReleaseDto> CreateReleaseAsync(
        CreatePetEffectReleaseRequestDto request, CancellationToken ct = default)
    {
        var releases = await uow.PetEffect.GetReleasesAsync(ct);
        var version = NormalizeVersion(request.Version);
        var now = UtcNow();
        var issues = ValidateReleaseRequest(request, version, releases, now);
        var definitions = (request.Definitions ?? []).Select(FromRequest).ToList();
        issues.UnionWith(PetEffectCatalogPolicy.Validate(definitions));
        if (issues.Count != 0) throw new PetEffectReleaseInvalidException(issues);

        var release = new PetEffectCatalogRelease
        {
            Version = version,
            EffectiveFromUtc = request.EffectiveFromUtc,
            EffectiveUntilUtc = request.EffectiveUntilUtc,
            CreatedAtUtc = now,
            Definitions = definitions
        };
        foreach (var definition in definitions)
        {
            definition.CreatedAtUtc = now;
            definition.UpdatedAtUtc = now;
        }

        await uow.PetEffect.AddReleaseAsync(release, ct);
        await uow.SaveChangesAsync(ct);
        return MapRelease(release, now);
    }

    public async Task<PetEffectCatalogReleaseDto> EmergencyDisableAsync(
        string version,
        EmergencyDisablePetEffectReleaseRequestDto request,
        int actorUserId,
        CancellationToken ct = default)
    {
        if (actorUserId <= 0) throw new UnauthorizedAccessException("An authenticated administrator is required.");
        var reason = (request.Reason ?? string.Empty).Trim();
        if (reason.Length is < 10 or > 500)
            throw new PetEffectReleaseInvalidException(["INVALID_EMERGENCY_DISABLE_REASON"]);

        var release = await uow.PetEffect.GetReleaseByVersionAsync(NormalizeVersion(version), true, ct)
            ?? throw new KeyNotFoundException("Pet effect catalog release was not found.");
        if (!release.IsEmergencyDisabled)
        {
            release.IsEmergencyDisabled = true;
            release.EmergencyDisabledAtUtc = UtcNow();
            release.EmergencyDisabledByUserId = actorUserId;
            release.EmergencyDisableReason = reason;
            await uow.SaveChangesAsync(ct);
        }
        return MapRelease(release, UtcNow());
    }

    public async Task<PetEffectCompositionDto> ComposeAsync(
        ComposePetEffectsRequestDto request, CancellationToken ct = default)
    {
        var now = UtcNow();
        var release = string.IsNullOrWhiteSpace(request.PolicyVersion)
            ? await ResolveCurrentReleaseAsync(ct)
            : await uow.PetEffect.GetReleaseByVersionAsync(NormalizeVersion(request.PolicyVersion), false, ct)
                ?? throw new KeyNotFoundException("Pet effect catalog release was not found.");
        if (release.IsEmergencyDisabled)
        {
            return new PetEffectCompositionDto
            {
                ContractVersion = PetEffectCombinationPolicy.ContractVersion,
                PolicyVersion = release.Version,
                ResolvedAtUtc = now,
                IsEmergencyDisabled = true,
                ConsumerModule = (request.ConsumerModule ?? string.Empty).Trim().ToUpperInvariant(),
                Effects = []
            };
        }
        EnsureValidCatalog(release.Definitions.ToList());

        var result = PetEffectCombinationPolicy.Compose(release.Definitions.ToList(), request);
        result.PolicyVersion = release.Version;
        result.ResolvedAtUtc = now;
        return result;
    }

    public async Task<PetEffectBalanceSimulationDto> SimulateBalanceAsync(
        PetEffectBalanceSimulationRequestDto request,
        CancellationToken ct = default)
    {
        var learning = await ComposeAsync(SimulationRequest("M03", request.PolicyVersion, request.LearningContributions), ct);
        var pve = await ComposeAsync(SimulationRequest("M08", request.PolicyVersion, request.PveContributions), ct);
        var pvp = await ComposeAsync(SimulationRequest("M08", request.PolicyVersion, request.PvpContributions), ct);
        return PetEffectBalanceSimulationPolicy.Evaluate(learning, pve, pvp);
    }

    private static ComposePetEffectsRequestDto SimulationRequest(
        string module, string? version, IReadOnlyList<PetEffectContributionDto> contributions) => new()
        {
            ConsumerModule = module,
            PolicyVersion = version,
            Contributions = contributions
        };

    private async Task<PetEffectCatalogRelease> ResolveCurrentReleaseAsync(CancellationToken ct)
    {
        var now = UtcNow();
        var release = await uow.PetEffect.GetEffectiveCandidateAsync(now, ct)
            ?? throw new PetEffectPolicyUnavailableException("NO_EFFECTIVE_RELEASE");
        if (release.EffectiveUntilUtc is { } until && until <= now)
            throw new PetEffectPolicyUnavailableException("LATEST_RELEASE_EXPIRED");
        return release;
    }

    private static HashSet<string> ValidateReleaseRequest(
        CreatePetEffectReleaseRequestDto request,
        string version,
        IReadOnlyList<PetEffectCatalogRelease> releases,
        DateTime now)
    {
        var issues = new HashSet<string>(StringComparer.Ordinal);
        if (!VersionPattern().IsMatch(version)) issues.Add("INVALID_POLICY_VERSION");
        if (releases.Any(x => x.Version == version)) issues.Add("DUPLICATE_POLICY_VERSION");
        if (request.EffectiveFromUtc.Kind != DateTimeKind.Utc) issues.Add("EFFECTIVE_FROM_NOT_UTC");
        if (request.EffectiveUntilUtc is { Kind: not DateTimeKind.Utc }) issues.Add("EFFECTIVE_UNTIL_NOT_UTC");
        if (request.EffectiveFromUtc < now) issues.Add("RETROACTIVE_EFFECTIVE_TIME");
        if (request.EffectiveUntilUtc is { } until && until <= request.EffectiveFromUtc)
            issues.Add("INVALID_EFFECTIVE_WINDOW");
        if (releases.Count != 0 && request.EffectiveFromUtc <= releases.Max(x => x.EffectiveFromUtc))
            issues.Add("NON_MONOTONIC_EFFECTIVE_TIME");
        if (releases.Select(x => ParseVersion(x.Version)).Where(x => x is not null).Max() is { } latest &&
            ParseVersion(version) is { } proposed && proposed <= latest)
            issues.Add("NON_MONOTONIC_POLICY_VERSION");
        if (request.Definitions is null || request.Definitions.Count == 0)
            issues.Add("EMPTY_EFFECT_CATALOG");
        return issues;
    }

    private static void EnsureValidCatalog(IReadOnlyCollection<PetEffectDefinition> catalog)
    {
        var issues = PetEffectCatalogPolicy.Validate(catalog);
        if (issues.Count != 0) throw new PetEffectCatalogInvalidException(issues);
    }

    private static PetEffectDefinition FromRequest(UpsertPetEffectDefinitionDto request)
    {
        var effect = new PetEffectDefinition
        {
            Code = request.Code ?? string.Empty,
            DisplayName = request.DisplayName ?? string.Empty,
            Description = request.Description ?? string.Empty,
            ConsumerModule = request.ConsumerModule ?? string.Empty,
            Unit = request.Unit ?? string.Empty,
            MinimumValue = request.MinimumValue,
            MaximumValue = request.MaximumValue,
            ApplicationOrder = request.ApplicationOrder,
            MissingBehavior = request.MissingBehavior ?? string.Empty,
            MissingValue = request.MissingValue
        };
        PetEffectCatalogPolicy.Normalize(effect);
        return effect;
    }

    private static PetEffectCatalogReleaseDto MapRelease(PetEffectCatalogRelease release, DateTime now) => new()
    {
        Version = release.Version,
        EffectiveFromUtc = release.EffectiveFromUtc,
        EffectiveUntilUtc = release.EffectiveUntilUtc,
        IsEffective = release.EffectiveFromUtc <= now &&
                      (release.EffectiveUntilUtc is null || release.EffectiveUntilUtc > now),
        IsEmergencyDisabled = release.IsEmergencyDisabled,
        EmergencyDisabledAtUtc = release.EmergencyDisabledAtUtc,
        EmergencyDisableReason = release.EmergencyDisableReason,
        Definitions = release.Definitions.OrderBy(x => x.ConsumerModule)
            .ThenBy(x => x.ApplicationOrder).ThenBy(x => x.Code).Select(Map).ToList()
    };

    private static PetEffectDefinitionDto Map(PetEffectDefinition x) => new()
    {
        Id = x.Id,
        Code = x.Code,
        DisplayName = x.DisplayName,
        Description = x.Description,
        ConsumerModule = x.ConsumerModule,
        Unit = x.Unit,
        MinimumValue = x.MinimumValue,
        MaximumValue = x.MaximumValue,
        ApplicationOrder = x.ApplicationOrder,
        MissingBehavior = x.MissingBehavior,
        MissingValue = x.MissingValue
    };

    private DateTime UtcNow() => timeProvider.UtcNow;
    private static string NormalizeVersion(string? value) => (value ?? string.Empty).Trim().ToUpperInvariant();

    private static Version? ParseVersion(string value) =>
        Version.TryParse(value.Replace("PET-EFFECTS-", string.Empty, StringComparison.Ordinal), out var version)
            ? version
            : null;

    [GeneratedRegex("^PET-EFFECTS-[1-9][0-9]*\\.[0-9]+\\.[0-9]+$", RegexOptions.CultureInvariant)]
    private static partial Regex VersionPattern();
}
