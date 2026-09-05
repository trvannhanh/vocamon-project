using WordSoul.Domain.Entities;
using WordSoul.Domain.Policies;

namespace WordSoul.Application.Interfaces.Services;

public interface ICombatRulesetCatalogService
{
    Task<CombatRulesetSnapshot> GetActiveSnapshotAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CombatRulesetVersion>> GetVersionsAsync(CancellationToken ct = default);
    Task<CombatRulesetVersion> PublishAsync(
        CombatRulesetSnapshot snapshot,
        string actor,
        CancellationToken ct = default);
    Task ActivateAsync(string version, string actor, CancellationToken ct = default);
    Task DisableNewMatchesAsync(string reason, string actor, CancellationToken ct = default);
}
