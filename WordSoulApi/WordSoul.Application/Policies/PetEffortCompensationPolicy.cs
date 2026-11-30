using WordSoul.Domain.Enums;

namespace WordSoul.Application.Policies;

/// <summary>
/// Gamification Stage 2 policy: Effort Compensation (PetGrowthMaterial) and Per-Pet Pity Catch
/// when a learner completes a Learning session cleanly but misses a probabilistic Pet catch roll.
/// </summary>
public sealed class PetEffortCompensationPolicy
{
    public const string PolicyVersion = "m06-effort-pity-1.0";
    public const int DailyGrowthMaterialCap = 1000;
    public const double PityBonusPerMiss = 0.10;
    public const double MaxPityBonus = 0.50;
    public const int DefaultStreakFreezeCostGrowthMaterial = 30;
    public const int DefaultMaxStreakFreezes = 2;

    public int GetCompensationMaterialAmount(PetRarity rarity) => rarity switch
    {
        PetRarity.Common => 5,
        PetRarity.Uncommon => 8,
        PetRarity.Rare => 12,
        PetRarity.Epic => 15,
        PetRarity.Legendary => 20,
        _ => 5
    };

    public double CalculatePityBonus(int consecutiveMissedAttempts)
    {
        if (consecutiveMissedAttempts <= 0)
            return 0.0;

        return Math.Min(MaxPityBonus, Math.Round(consecutiveMissedAttempts * PityBonusPerMiss, 4));
    }
}
