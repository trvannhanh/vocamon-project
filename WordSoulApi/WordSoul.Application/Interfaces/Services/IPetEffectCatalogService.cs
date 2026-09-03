using WordSoul.Application.DTOs.Pet;

namespace WordSoul.Application.Interfaces.Services;

public interface IPetEffectCatalogService
{
    Task<IReadOnlyList<PetEffectDefinitionDto>> GetCatalogAsync(CancellationToken ct = default);
    Task<PetEffectDefinitionDto> GetByCodeAsync(string code, CancellationToken ct = default);
    Task<PetEffectCatalogReleaseDto> GetReleaseAsync(string version, CancellationToken ct = default);
    Task<PetEffectCatalogReleaseDto> CreateReleaseAsync(
        CreatePetEffectReleaseRequestDto request, int actorUserId, CancellationToken ct = default);
    Task<PetEffectCatalogReleaseDto> EmergencyDisableAsync(
        string version, EmergencyDisablePetEffectReleaseRequestDto request, int actorUserId, CancellationToken ct = default);
    Task<PetEffectCompositionDto> ComposeAsync(ComposePetEffectsRequestDto request, CancellationToken ct = default);
    Task<PetEffectBalanceSimulationDto> SimulateBalanceAsync(
        PetEffectBalanceSimulationRequestDto request, CancellationToken ct = default);
}
