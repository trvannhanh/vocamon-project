using WordSoul.Domain.Enums;

namespace WordSoul.Application.Policies;

public static class PetCombatStatPolicy
{
    public const string Version = "M06-PET-COMBAT-STATS-1.0";

    public static int CalculateBaseMaxHp(PetRarity rarity, int level)
    {
        var (baseValue, perLevel) = rarity switch
        {
            PetRarity.Common => (80, 4),
            PetRarity.Uncommon => (100, 5),
            PetRarity.Rare => (120, 6),
            PetRarity.Epic => (150, 7),
            PetRarity.Legendary => (180, 9),
            _ => (100, 5)
        };
        return baseValue + Math.Max(1, level) * perLevel;
    }

    public static int CalculateAttackPower(PetRarity rarity, int level, int starLevel)
    {
        var baseValue = rarity switch
        {
            PetRarity.Common => 20,
            PetRarity.Uncommon => 25,
            PetRarity.Rare => 30,
            PetRarity.Epic => 38,
            PetRarity.Legendary => 45,
            _ => 20
        };
        return baseValue + Math.Max(1, level) * 2 + (Math.Max(1, starLevel) - 1) * 5;
    }
}
