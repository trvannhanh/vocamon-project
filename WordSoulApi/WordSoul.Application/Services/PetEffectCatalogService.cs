using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Application.Services;

public sealed class PetEffectCatalogService(IUnitOfWork uow) : IPetEffectCatalogService
{
    public async Task<IReadOnlyList<PetEffectDefinitionDto>> GetCatalogAsync(CancellationToken ct = default) =>
        (await LoadValidCatalogAsync(ct)).Select(Map).ToList();

    public async Task<PetEffectDefinitionDto> GetByCodeAsync(string code, CancellationToken ct = default)
    {
        var normalized = code.Trim().ToUpperInvariant();
        var effect = (await LoadValidCatalogAsync(ct))
            .SingleOrDefault(x => x.Code == normalized)
            ?? throw new KeyNotFoundException("Pet effect definition was not found.");
        return Map(effect);
    }

    public async Task<PetEffectDefinitionDto> CreateAsync(
        UpsertPetEffectDefinitionDto request, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var effect = FromRequest(request);
        effect.CreatedAtUtc = now;
        effect.UpdatedAtUtc = now;
        var catalog = (await uow.PetEffect.GetCatalogAsync(ct)).ToList();
        catalog.Add(effect);
        EnsureValid(catalog);
        await uow.PetEffect.AddAsync(effect, ct);
        await uow.SaveChangesAsync(ct);
        return Map(effect);
    }

    public async Task<PetEffectCompositionDto> ComposeAsync(
        ComposePetEffectsRequestDto request, CancellationToken ct = default) =>
        PetEffectCombinationPolicy.Compose(await LoadValidCatalogAsync(ct), request);

    private static void EnsureValid(IReadOnlyCollection<PetEffectDefinition> catalog)
    {
        var issues = PetEffectCatalogPolicy.Validate(catalog);
        if (issues.Count != 0) throw new PetEffectCatalogInvalidException(issues);
    }

    private async Task<IReadOnlyList<PetEffectDefinition>> LoadValidCatalogAsync(CancellationToken ct)
    {
        var catalog = await uow.PetEffect.GetCatalogAsync(ct);
        EnsureValid(catalog);
        return catalog;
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
}
