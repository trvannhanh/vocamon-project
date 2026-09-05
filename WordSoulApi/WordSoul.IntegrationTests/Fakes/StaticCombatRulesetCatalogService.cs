using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Policies;

namespace WordSoul.IntegrationTests.Fakes;

internal sealed class StaticCombatRulesetCatalogService(
    CombatRulesetSnapshot? snapshot = null) : ICombatRulesetCatalogService
{
    private readonly CombatRulesetSnapshot _snapshot = snapshot ?? CombatRulesetSnapshot.Standard;

    public Task<CombatRulesetSnapshot> GetActiveSnapshotAsync(CancellationToken ct = default) =>
        Task.FromResult(_snapshot);

    public Task<IReadOnlyList<CombatRulesetVersion>> GetVersionsAsync(CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<CombatRulesetVersion> PublishAsync(
        CombatRulesetSnapshot snapshot,
        string actor,
        CancellationToken ct = default) => throw new NotSupportedException();

    public Task ActivateAsync(string version, string actor, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task DisableNewMatchesAsync(string reason, string actor, CancellationToken ct = default) =>
        throw new NotSupportedException();
}
