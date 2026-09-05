using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WordSoul.Application.Common;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Exceptions;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Policies;

namespace WordSoul.Infrastructure.Persistence;

public sealed class CombatRulesetCatalogService(
    WordSoulDbContext db,
    ITimeProvider timeProvider,
    ILogger<CombatRulesetCatalogService> logger) : ICombatRulesetCatalogService
{
    public async Task<CombatRulesetSnapshot> GetActiveSnapshotAsync(CancellationToken ct = default)
    {
        var active = await db.CombatRulesetVersions
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.IsActive, ct)
            ?? throw new CombatRulesetUnavailableException();
        return active.ReadVerifiedSnapshot();
    }

    public async Task<IReadOnlyList<CombatRulesetVersion>> GetVersionsAsync(CancellationToken ct = default) =>
        await db.CombatRulesetVersions
            .AsNoTracking()
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToListAsync(ct);

    public async Task<CombatRulesetVersion> PublishAsync(
        CombatRulesetSnapshot snapshot,
        string actor,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        if (await db.CombatRulesetVersions.AnyAsync(item => item.Version == snapshot.Version, ct))
            throw new InvalidOperationException($"Combat ruleset version '{snapshot.Version}' already exists.");

        var definition = CombatRulesetVersion.Publish(snapshot, actor, timeProvider.UtcNow);
        db.CombatRulesetVersions.Add(definition);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Combat ruleset {Version} published by {Actor}.", snapshot.Version, actor);
        return definition;
    }

    public async Task ActivateAsync(string version, string actor, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var versions = await db.CombatRulesetVersions.ToListAsync(ct);
        var target = versions.SingleOrDefault(item => item.Version == version)
            ?? throw new KeyNotFoundException($"Combat ruleset version '{version}' was not found.");
        target.ReadVerifiedSnapshot();

        if (!target.IsActive)
        {
            var nowUtc = timeProvider.UtcNow;
            foreach (var active in versions.Where(item => item.IsActive))
                active.Deactivate(nowUtc);
            target.Activate(nowUtc);
            await db.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);
        logger.LogWarning("Combat ruleset {Version} activated by {Actor}.", version, actor);
    }

    public async Task DisableNewMatchesAsync(string reason, string actor, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10)
            throw new ArgumentException("Emergency disable reason must contain at least 10 characters.", nameof(reason));

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var activeVersions = await db.CombatRulesetVersions
            .Where(item => item.IsActive)
            .ToListAsync(ct);
        var nowUtc = timeProvider.UtcNow;
        foreach (var active in activeVersions)
            active.Deactivate(nowUtc);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        logger.LogCritical(
            "New combat matches disabled by {Actor}; an administrative reason was supplied.",
            actor);
    }
}
