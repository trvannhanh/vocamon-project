using WordSoul.Domain.Enums;

namespace WordSoul.Application.Policies;

public static class PetEvolutionPolicy
{
    public const string Version = "M06-PET-EVOLUTION-ELIGIBILITY-1.0";

    public static int RequiredMaterial(PetRarity targetRarity) => targetRarity switch
    {
        PetRarity.Common => 1,
        PetRarity.Uncommon => 2,
        PetRarity.Rare => 3,
        PetRarity.Epic => 5,
        PetRarity.Legendary => 8,
        _ => throw new ArgumentOutOfRangeException(nameof(targetRarity))
    };
}
