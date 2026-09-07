using WordSoul.Application.DTOs.Pet;

namespace WordSoul.Application.Interfaces.Services;

/// <summary>Read-only M06 boundary used by M08 before creating a battle snapshot.</summary>
public interface IPetCombatAssetVerifier
{
    Task<PetCombatAssetVerificationResult> VerifyAsync(
        VerifyPetCombatAssetsRequest request,
        CancellationToken ct = default);
}
