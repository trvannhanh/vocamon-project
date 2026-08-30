using WordSoul.Domain.Enums;

namespace WordSoul.Application.Policies;

public static class PetLevelPolicy
{
    public const string Version = "M06-PET-LEVEL-1.0";
    public const int MaximumLevel = 100;

    public static int ExperienceRequired(int currentLevel, PetRarity rarity)
    {
        if (currentLevel < 1 || currentLevel >= MaximumLevel)
            throw new ArgumentOutOfRangeException(nameof(currentLevel));

        var baseRequirement = 100 + (25 * (currentLevel - 1));
        var multiplier = rarity switch
        {
            PetRarity.Common => 1.00m,
            PetRarity.Uncommon => 1.10m,
            PetRarity.Rare => 1.25m,
            PetRarity.Epic => 1.50m,
            PetRarity.Legendary => 2.00m,
            _ => throw new ArgumentOutOfRangeException(nameof(rarity))
        };

        return decimal.ToInt32(decimal.Ceiling(baseRequirement * multiplier));
    }
}
