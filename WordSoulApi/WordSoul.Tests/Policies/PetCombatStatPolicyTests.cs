using WordSoul.Application.Policies;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Policies;

public sealed class PetCombatStatPolicyTests
{
    [Fact]
    public void HigherRarityLevelAndStar_ProduceMonotonicStats()
    {
        var commonHp = PetCombatStatPolicy.CalculateBaseMaxHp(PetRarity.Common, 1);
        var rareHp = PetCombatStatPolicy.CalculateBaseMaxHp(PetRarity.Rare, 10);
        var baseAttack = PetCombatStatPolicy.CalculateAttackPower(PetRarity.Common, 1, 1);
        var evolvedAttack = PetCombatStatPolicy.CalculateAttackPower(PetRarity.Rare, 10, 3);

        Assert.True(rareHp > commonHp);
        Assert.True(evolvedAttack > baseAttack);
    }
}
