using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Domain.Entities;

namespace WordSoul.Infrastructure.Persistence.Repositories;

public sealed class PetEffectRepository(WordSoulDbContext context) : IPetEffectRepository
{
    public async Task<IReadOnlyList<PetEffectCatalogRelease>> GetReleasesAsync(CancellationToken ct = default) =>
        await context.PetEffectCatalogReleases.AsNoTracking()
            .OrderBy(x => x.EffectiveFromUtc).ThenBy(x => x.Version).ToListAsync(ct);

    public Task<PetEffectCatalogRelease?> GetEffectiveCandidateAsync(
        DateTime atUtc, CancellationToken ct = default) =>
        context.PetEffectCatalogReleases.AsNoTracking().Include(x => x.Definitions)
            .Where(x => x.EffectiveFromUtc <= atUtc)
            .OrderByDescending(x => x.EffectiveFromUtc).ThenByDescending(x => x.Version)
            .FirstOrDefaultAsync(ct);

    public Task<PetEffectCatalogRelease?> GetReleaseByVersionAsync(
        string version, bool tracking, CancellationToken ct = default)
    {
        var query = context.PetEffectCatalogReleases.Include(x => x.Definitions).AsQueryable();
        if (!tracking) query = query.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Version == version, ct);
    }

    public async Task AddReleaseAsync(PetEffectCatalogRelease release, CancellationToken ct = default) =>
        await context.PetEffectCatalogReleases.AddAsync(release, ct);
}
