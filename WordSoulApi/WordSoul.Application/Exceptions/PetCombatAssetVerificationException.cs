using WordSoul.Application.DTOs.Pet;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Exceptions;

public sealed class PetCombatAssetVerificationException(
    BattleType mode,
    IReadOnlyList<PetCombatAssetFailure> failures)
    : WordSoulException("One or more selected pet assets are not eligible for this battle.")
{
    public override string Code => ErrorCodes.PetNotEligible;
    public BattleType Mode { get; } = mode;
    public IReadOnlyList<PetCombatAssetFailure> Failures { get; } = failures;
}
