using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Tests.Policies;

public sealed class BattleFormationPolicyTests
{
    [Theory]
    [InlineData(new int[] { 1, 2 })]
    [InlineData(new int[] { 1, 2, 3, 4 })]
    public void Formation_RequiresExactlyThreeSlots(int[] ids)
    {
        var result = BattleFormationPolicy.Validate(ids);

        Assert.False(result.IsValid);
        Assert.Equal(BattleFormationFailure.SlotCount, result.Failure);
    }

    [Fact]
    public void Formation_RejectsDuplicateCatalogPet()
    {
        var result = BattleFormationPolicy.Validate([7, 8, 7]);

        Assert.Equal(BattleFormationFailure.DuplicatePet, result.Failure);
        Assert.Equal([7], result.InvalidCatalogPetIds);
    }

    [Fact]
    public void Digest_IsDeterministicAndSlotSensitive()
    {
        BattleFormationMember[] formation =
        [
            new(101, 1, 5, 1, 1),
            new(102, 2, 4, 2, 1),
            new(103, 3, 3, 1, 1)
        ];

        var first = BattleFormationPolicy.ComputeDigest(BattleType.GymBattle, formation);
        var replay = BattleFormationPolicy.ComputeDigest(BattleType.GymBattle, formation);
        var reordered = BattleFormationPolicy.ComputeDigest(
            BattleType.GymBattle,
            [formation[1], formation[0], formation[2]]);

        Assert.Equal(64, first.Length);
        Assert.Equal(first, replay);
        Assert.NotEqual(first, reordered);
    }

    [Fact]
    public void Digest_ChangesWhenSnapshotInputChanges()
    {
        var baseline = BattleFormationPolicy.ComputeDigest(BattleType.PvP,
            [new(101, 1, 5, 1, 1), new(102, 2, 4, 2, 1), new(103, 3, 3, 1, 1)]);
        var evolved = BattleFormationPolicy.ComputeDigest(BattleType.PvP,
            [new(101, 1, 5, 2, 2), new(102, 2, 4, 2, 1), new(103, 3, 3, 1, 1)]);

        Assert.NotEqual(baseline, evolved);
    }
}
