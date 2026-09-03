using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Domain.Entities;

namespace WordSoul.Infrastructure.Persistence.Repositories;

public sealed class PetEffectRepository(WordSoulDbContext context) : IPetEffectRepository
{
    public async Task<IReadOnlyList<PetEffectDefinition>> GetCatalogAsync(CancellationToken ct = default) =>
        await context.PetEffectDefinitions.AsNoTracking()
            .OrderBy(x => x.ConsumerModule).ThenBy(x => x.ApplicationOrder).ThenBy(x => x.Code)
            .ToListAsync(ct);

    public async Task AddAsync(PetEffectDefinition definition, CancellationToken ct = default) =>
        await context.PetEffectDefinitions.AddAsync(definition, ct);
}
