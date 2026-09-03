using WordSoul.Domain.Entities;

namespace WordSoul.Application.Interfaces.Repositories;

public interface IPetEffectRepository
{
    Task<IReadOnlyList<PetEffectCatalogRelease>> GetReleasesAsync(CancellationToken ct = default);
    Task<PetEffectCatalogRelease?> GetEffectiveCandidateAsync(DateTime atUtc, CancellationToken ct = default);
    Task<PetEffectCatalogRelease?> GetReleaseByVersionAsync(string version, bool tracking, CancellationToken ct = default);
    Task AddReleaseAsync(PetEffectCatalogRelease release, CancellationToken ct = default);
}
