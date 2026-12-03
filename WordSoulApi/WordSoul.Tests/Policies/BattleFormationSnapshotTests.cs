using FluentAssertions;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Tests.Policies;

public sealed class BattleFormationSnapshotTests
{
    private static readonly DateTime CapturedAtUtc =
        new(2026, 9, 7, 5, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void CanonicalSnapshot_IsOrderedAndHasStableDigest()
    {
        var snapshot = Snapshot(Units().Reverse().ToArray());

        var json = snapshot.ToCanonicalJson();
        var replay = BattleFormationSnapshot.FromJson(json).ToCanonicalJson();

        replay.Should().Be(json);
        BattleFormationSnapshot.ComputeDigest(json).Should().HaveLength(64);
        BattleFormationSnapshot.FromJson(json).Units
            .Select(unit => (unit.PlayerIndex, unit.SlotIndex))
            .Should().Equal((1, 0), (1, 1), (1, 2), (2, 0), (2, 1), (2, 2));
    }

    [Fact]
    public void BattleSession_PinsCompleteFormationExactlyOnce()
    {
        var session = new BattleSession();
        var snapshot = Snapshot(Units());
        session.PinFormationSnapshot(snapshot);

        session.ReadVerifiedFormationSnapshot().Should().BeEquivalentTo(snapshot);
        session.FormationSnapshottedAtUtc.Should().Be(CapturedAtUtc);

        var repin = () => session.PinFormationSnapshot(snapshot);
        repin.Should().Throw<InvalidOperationException>().WithMessage("*immutable*");
    }

    [Fact]
    public void ModifiedSnapshotPayload_FailsDigestVerification()
    {
        var session = new BattleSession();
        session.PinFormationSnapshot(Snapshot(Units()));
        var property = typeof(BattleSession).GetProperty(nameof(BattleSession.FormationSnapshotJson))!;
        property.SetValue(session, session.FormationSnapshotJson.Replace("\"level\":10", "\"level\":99"));

        var read = session.ReadVerifiedFormationSnapshot;

        read.Should().Throw<InvalidOperationException>().WithMessage("*digest verification*");
    }

    [Fact]
    public void Snapshot_RequiresBothCompleteOrderedSides()
    {
        var incomplete = Snapshot(Units().Take(5).ToArray());

        var serialize = incomplete.ToCanonicalJson;

        serialize.Should().Throw<InvalidOperationException>().WithMessage("*exactly six*");
    }

    private static BattleFormationSnapshot Snapshot(IReadOnlyList<BattleFormationSnapshotUnit> units) =>
        new(BattleFormationSnapshot.CurrentVersion, CapturedAtUtc, BattleType.PvP, units);

    private static BattleFormationSnapshotUnit[] Units() =>
        Enumerable.Range(0, 6).Select(index => new BattleFormationSnapshotUnit(
            PlayerIndex: index / 3 + 1,
            SlotIndex: index % 3,
            SourceKind: "USER_OWNED",
            SourceRecordId: 100 + index,
            CatalogPetId: 200 + index,
            AssetVersion: 3,
            AssetStatus: "AVAILABLE",
            CombatEligibleUntilUtc: null,
            Level: 10,
            StarLevel: 2,
            Rarity: "RARE",
            PetType: PetType.Ember,
            SecondaryPetType: null,
            DisplayName: $"Pet {index}",
            ImageUrl: null,
            ImageAssetVersion: 1,
            BaseMaxHp: 150,
            MaxHp: 165,
            AttackPower: 30,
            SnapshotPolicyVersion: PetContextSnapshotPolicy.Version,
            StatPolicyVersion: PetCombatStatPolicy.Version,
            AssetVerificationContractVersion: "M08-ASSET-VERIFICATION-CONTRACT-1.1",
            AssetVerifiedAtUtc: CapturedAtUtc.AddSeconds(-1),
            AssetVerificationValidUntilUtc: CapturedAtUtc.AddSeconds(29),
            EffectPolicyVersion: "PET-EFFECTS-1.0.0",
            EffectCompositionVersion: "M06-PET-EFFECT-COMBINATION-1.0",
            EffectBoundaryPolicyVersion: BattlePetEffectBoundaryPolicy.ContractVersion,
            EffectSnapshotJson: "[]",
            EffectsEmergencyDisabled: false)).ToArray();
}
