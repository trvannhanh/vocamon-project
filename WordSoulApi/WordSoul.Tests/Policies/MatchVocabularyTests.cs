using FluentAssertions;
using WordSoul.Application.DTOs.Admin;
using WordSoul.Application.DTOs.Battle;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Tests.Policies;

public class MatchVocabularyTests
{
    [Fact]
    public void ContractId_MatchesApprovedM08Dictionary()
    {
        MatchVocabulary.ContractId.Should().Be("M08-MATCH-DICT-1.0");
    }

    [Theory]
    [InlineData(BattleType.GymBattle, MatchMode.PvESolo, "PVE_SOLO")]
    [InlineData(BattleType.PvP, MatchMode.PvPRealtime, "PVP_REALTIME")]
    public void PersistedBattleType_MapsToOneCanonicalMode(
        BattleType persistedType,
        MatchMode expectedMode,
        string expectedCode)
    {
        MatchVocabulary.ToMatchMode(persistedType).Should().Be(expectedMode);
        MatchVocabulary.ToModeCode(persistedType).Should().Be(expectedCode);
    }

    [Theory]
    [InlineData(BattleStatus.MatchInit, "MATCH_INIT")]
    [InlineData(BattleStatus.InProgress, "IN_PROGRESS")]
    [InlineData(BattleStatus.Paused, "PAUSED")]
    [InlineData(BattleStatus.Victory, "VICTORY")]
    [InlineData(BattleStatus.Defeat, "DEFEAT")]
    [InlineData(BattleStatus.Draw, "DRAW")]
    [InlineData(BattleStatus.Abandoned, "ABANDONED")]
    [InlineData(BattleStatus.Expired, "EXPIRED")]
    public void PersistedBattleStatus_MapsToOneCanonicalLifecycleCode(
        BattleStatus persistedStatus,
        string expectedCode)
    {
        MatchVocabulary.ToLifecycleCode(persistedStatus).Should().Be(expectedCode);
    }

    [Fact]
    public void UnknownPersistedValues_AreRejectedInsteadOfLeakingAdHocStrings()
    {
        var mapMode = () => MatchVocabulary.ToModeCode((BattleType)999);
        var mapStatus = () => MatchVocabulary.ToLifecycleCode((BattleStatus)999);

        mapMode.Should().Throw<ArgumentOutOfRangeException>();
        mapStatus.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void EveryCanonicalMode_HasOneUniqueWireCode()
    {
        var codes = Enum.GetValues<MatchMode>()
            .Select(MatchVocabulary.ToModeCode)
            .ToArray();

        codes.Should().OnlyHaveUniqueItems();
        codes.Should().BeEquivalentTo("PVE_SOLO", "PVP_REALTIME", "PVP_RANKED");
    }

    [Theory]
    [InlineData(typeof(BattleHistoryEntryDto))]
    [InlineData(typeof(BattleHistoryDetailDto))]
    [InlineData(typeof(BattleSessionSummaryDto))]
    public void MatchDtos_ExposeExplicitModeAndLifecycleNames(Type dtoType)
    {
        dtoType.GetProperty("MatchMode").Should().NotBeNull();
        dtoType.GetProperty("LifecycleState").Should().NotBeNull();
        dtoType.GetProperty("Type").Should().BeNull();
        dtoType.GetProperty("Status").Should().BeNull();
    }
}
