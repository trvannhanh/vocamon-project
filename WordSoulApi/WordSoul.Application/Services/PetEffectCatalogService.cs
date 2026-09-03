using System.Globalization;
using System.Security.Cryptography;
using System.Text;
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
    public const string GovernanceContractVersion = "M06-PET-EFFECT-BALANCE-CHANGE-1.0";
    public const string AssetMutationPolicy = "NO_RETROACTIVE_ASSET_MUTATION";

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
        CreatePetEffectReleaseRequestDto request,
        int actorUserId,
        CancellationToken ct = default)
    {
        if (actorUserId <= 0) throw new UnauthorizedAccessException("An authenticated administrator is required.");
        var releases = await uow.PetEffect.GetReleasesAsync(ct);
        var version = NormalizeVersion(request.Version);
        var now = UtcNow();
        var issues = ValidateReleaseRequest(request, version, releases, now);
        var definitions = (request.Definitions ?? []).Select(FromRequest).ToList();
        issues.UnionWith(PetEffectCatalogPolicy.Validate(definitions));
        if (request.BalanceSimulation is not null)
            issues.UnionWith(ValidateSimulationCoverage(definitions, request.BalanceSimulation));
        if (issues.Count != 0) throw new PetEffectReleaseInvalidException(issues);

        var simulationRequest = request.BalanceSimulation!;
        var simulation = SimulateProposedRelease(definitions, simulationRequest, version, now);
        if (simulation.ReleaseDecision != "PASS")
            throw new PetEffectReleaseInvalidException(
                simulation.BlockReasons.Prepend("BALANCE_SIMULATION_BLOCKED"));

        var release = new PetEffectCatalogRelease
        {
            Version = version,
            EffectiveFromUtc = request.EffectiveFromUtc,
            EffectiveUntilUtc = request.EffectiveUntilUtc,
            CreatedAtUtc = now,
            GovernanceContractVersion = GovernanceContractVersion,
            BalanceSimulationPolicyVersion = simulation.ContractVersion,
            BalanceSimulationFingerprint = SimulationFingerprint(version, definitions, simulationRequest),
            BalanceSimulationDecision = simulation.ReleaseDecision,
            ApprovedByUserId = actorUserId,
            ApprovedAtUtc = now,
            ApprovalNote = request.ApprovalNote.Trim(),
            AssetMutationPolicy = AssetMutationPolicy,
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
        var approvalNote = (request.ApprovalNote ?? string.Empty).Trim();
        if (approvalNote.Length is < 10 or > 500) issues.Add("INVALID_APPROVAL_NOTE");
        if (request.BalanceSimulation is null) issues.Add("MISSING_BALANCE_SIMULATION");
        else if (!string.IsNullOrWhiteSpace(request.BalanceSimulation.PolicyVersion) &&
                 NormalizeVersion(request.BalanceSimulation.PolicyVersion) != version)
            issues.Add("SIMULATION_POLICY_VERSION_MISMATCH");
        return issues;
    }

    private static IEnumerable<string> ValidateSimulationCoverage(
        IReadOnlyCollection<PetEffectDefinition> definitions,
        PetEffectBalanceSimulationRequestDto request)
    {
        var requiredLearning = definitions.Where(x => x.Code is "LEARNING_XP_MULTIPLIER" or "CATCH_RATE_BONUS")
            .Select(x => x.Code);
        var requiredBattle = definitions.Where(x => x.Code is
                BattlePetEffectBoundaryPolicy.MaxHpMultiplier or
                BattlePetEffectBoundaryPolicy.DamageMultiplier or
                BattlePetEffectBoundaryPolicy.DamageReduction)
            .Select(x => x.Code);
        var learning = (request.LearningContributions ?? []).Select(x => NormalizeEffectCode(x.EffectCode)).ToHashSet();
        var pve = (request.PveContributions ?? []).Select(x => NormalizeEffectCode(x.EffectCode)).ToHashSet();
        var pvp = (request.PvpContributions ?? []).Select(x => NormalizeEffectCode(x.EffectCode)).ToHashSet();

        foreach (var code in requiredLearning.Where(code => !learning.Contains(code)))
            yield return $"SIMULATION_MISSING_LEARNING_{code}";
        foreach (var code in requiredBattle.Where(code => !pve.Contains(code)))
            yield return $"SIMULATION_MISSING_PVE_{code}";
        foreach (var code in requiredBattle.Where(code => !pvp.Contains(code)))
            yield return $"SIMULATION_MISSING_PVP_{code}";
    }

    private static PetEffectBalanceSimulationDto SimulateProposedRelease(
        IReadOnlyCollection<PetEffectDefinition> definitions,
        PetEffectBalanceSimulationRequestDto request,
        string version,
        DateTime evaluatedAtUtc)
    {
        var learning = ComposeProposed(definitions, "M03", request.LearningContributions, version, evaluatedAtUtc);
        var pve = ComposeProposed(definitions, "M08", request.PveContributions, version, evaluatedAtUtc);
        var pvp = ComposeProposed(definitions, "M08", request.PvpContributions, version, evaluatedAtUtc);
        return PetEffectBalanceSimulationPolicy.Evaluate(learning, pve, pvp);
    }

    private static PetEffectCompositionDto ComposeProposed(
        IReadOnlyCollection<PetEffectDefinition> definitions,
        string module,
        IReadOnlyList<PetEffectContributionDto> contributions,
        string version,
        DateTime evaluatedAtUtc)
    {
        var composition = PetEffectCombinationPolicy.Compose(definitions, new ComposePetEffectsRequestDto
        {
            ConsumerModule = module,
            PolicyVersion = version,
            Contributions = contributions ?? []
        });
        composition.PolicyVersion = version;
        composition.ResolvedAtUtc = evaluatedAtUtc;
        return composition;
    }

    private static string SimulationFingerprint(
        string version,
        IEnumerable<PetEffectDefinition> definitions,
        PetEffectBalanceSimulationRequestDto request)
    {
        var canonical = new StringBuilder(version);
        foreach (var definition in definitions.OrderBy(x => x.Code, StringComparer.Ordinal))
            canonical.Append('|').Append(definition.Code).Append(':').Append(definition.ConsumerModule)
                .Append(':').Append(definition.Unit).Append(':')
                .Append(definition.MinimumValue.ToString(CultureInfo.InvariantCulture)).Append(':')
                .Append(definition.MaximumValue.ToString(CultureInfo.InvariantCulture)).Append(':')
                .Append(definition.ApplicationOrder).Append(':').Append(definition.MissingBehavior).Append(':')
                .Append(definition.MissingValue?.ToString(CultureInfo.InvariantCulture) ?? "NULL");
        AppendContributions(canonical, "L", request.LearningContributions);
        AppendContributions(canonical, "E", request.PveContributions);
        AppendContributions(canonical, "P", request.PvpContributions);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical.ToString())));
    }

    private static void AppendContributions(
        StringBuilder canonical,
        string scenario,
        IEnumerable<PetEffectContributionDto> contributions)
    {
        foreach (var contribution in (contributions ?? []).OrderBy(x => x.EffectCode, StringComparer.Ordinal)
                     .ThenBy(x => x.SourceKey, StringComparer.Ordinal).ThenBy(x => x.Value))
            canonical.Append('|').Append(scenario).Append(':')
                .Append((contribution.EffectCode ?? string.Empty).Trim().ToUpperInvariant()).Append(':')
                .Append((contribution.SourceKey ?? string.Empty).Trim()).Append(':')
                .Append(contribution.Value.ToString(CultureInfo.InvariantCulture));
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
        GovernanceContractVersion = release.GovernanceContractVersion,
        BalanceSimulationPolicyVersion = release.BalanceSimulationPolicyVersion,
        BalanceSimulationFingerprint = release.BalanceSimulationFingerprint,
        BalanceSimulationDecision = release.BalanceSimulationDecision,
        ApprovedByUserId = release.ApprovedByUserId,
        ApprovedAtUtc = release.ApprovedAtUtc,
        ApprovalNote = release.ApprovalNote,
        AssetMutationPolicy = release.AssetMutationPolicy,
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
    private static string NormalizeEffectCode(string? value) => (value ?? string.Empty).Trim().ToUpperInvariant();

    private static Version? ParseVersion(string value) =>
        Version.TryParse(value.Replace("PET-EFFECTS-", string.Empty, StringComparison.Ordinal), out var version)
            ? version
            : null;

    [GeneratedRegex("^PET-EFFECTS-[1-9][0-9]*\\.[0-9]+\\.[0-9]+$", RegexOptions.CultureInvariant)]
    private static partial Regex VersionPattern();
}
