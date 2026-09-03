using WordSoul.Domain.Entities;

namespace WordSoul.Application.Interfaces.Repositories;

public interface IPetEffectRepository
{
    Task<IReadOnlyList<PetEffectDefinition>> GetCatalogAsync(CancellationToken ct = default);
    Task AddAsync(PetEffectDefinition definition, CancellationToken ct = default);
}
