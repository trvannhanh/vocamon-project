using FluentAssertions;
using Moq;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services
{
    /// <summary>
    /// Unit tests cho PetBuffService.GetActivePetBuffAsync với 10 hệ Soulkin nguyên bản.
    ///
    /// Công thức buff:
    ///   rarityMult: Common=1.0 | Uncommon=1.2 | Rare=1.4 | Epic=1.7 | Legendary=2.0
    ///   XP types   : Ember → 1.0 + 0.10×rarity | Chrono → 1.0 + 0.20×rarity | Pulse → 1.0 + 0.10×rarity
    ///                Hearth (default) → 1.0 + 0.05×rarity
    ///   Catch types: Tide / Flora → 0.05×rarity | Gale → 0.06×rarity | Umbra → 0.08×rarity | Pulse → 0.05×rarity
    ///   Flags      : Aether → HasHintShield=true | Forge → ReducePenalty=true
    ///   Dual type  : XpBonus cộng dồn, CatchBonus cộng dồn, flags OR
    /// </summary>
    public class PetBuffServiceTests
    {
        private static (PetBuffService service, Mock<IUserOwnedPetRepository> repoMock)
            CreateService()
        {
            var uowMock = new Mock<IUnitOfWork>();
            var repoMock = new Mock<IUserOwnedPetRepository>();
            uowMock.SetupGet(x => x.UserOwnedPet).Returns(repoMock.Object);
            var service = new PetBuffService(uowMock.Object);
            return (service, repoMock);
        }

        private static Pet MakePet(
            PetType type,
            PetRarity rarity,
            PetType? secondaryType = null,
            int id = 1)
            => new()
            {
                Id = id,
                Name = $"TestSoulkin_{type}",
                Type = type,
                Rarity = rarity,
                SecondaryType = secondaryType,
            };

        [Fact]
        public async Task GetActivePetBuffAsync_WhenNoPetActive_ShouldReturnNull()
        {
            var (service, repoMock) = CreateService();
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Pet?)null);

            var result = await service.GetActivePetBuffAsync(userId: 1);

            result.Should().BeNull();
        }

        [Fact]
        public async Task GetActivePetBuffAsync_WhenCatalogPetIsInactive_ShouldReturnNull()
        {
            var (service, repoMock) = CreateService();
            var inactivePet = MakePet(PetType.Ember, PetRarity.Common);
            inactivePet.IsActive = false;
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(1, default))
                .ReturnsAsync(inactivePet);

            var result = await service.GetActivePetBuffAsync(userId: 1);

            result.Should().BeNull();
        }

        [Fact]
        public async Task GetActivePetBuffAsync_EmberType_Common_ShouldApplyXpMultiplier1_1()
        {
            var (service, repoMock) = CreateService();
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(1, default))
                .ReturnsAsync(MakePet(PetType.Ember, PetRarity.Common));

            var buff = await service.GetActivePetBuffAsync(userId: 1);

            buff.Should().NotBeNull();
            buff!.XpMultiplier.Should().BeApproximately(1.10, 0.0001);
            buff.CatchRateBonus.Should().BeApproximately(0.0, 0.0001);
            buff.HasHintShield.Should().BeFalse();
            buff.ReducePenalty.Should().BeFalse();
            buff.PetId.Should().Be(1);
        }

        [Fact]
        public async Task GetActivePetBuffAsync_ChronoType_Common_ShouldApplyHighXpMultiplier1_2()
        {
            var (service, repoMock) = CreateService();
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(1, default))
                .ReturnsAsync(MakePet(PetType.Chrono, PetRarity.Common));

            var buff = await service.GetActivePetBuffAsync(userId: 1);

            buff.Should().NotBeNull();
            buff!.XpMultiplier.Should().BeApproximately(1.20, 0.0001,
                because: "Chrono gives +20% XP at Common rarity");
            buff.CatchRateBonus.Should().BeApproximately(0.0, 0.0001);
        }

        [Fact]
        public async Task GetActivePetBuffAsync_TideType_ShouldApplyCatchRateBonus_NotXp()
        {
            var (service, repoMock) = CreateService();
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(1, default))
                .ReturnsAsync(MakePet(PetType.Tide, PetRarity.Common));

            var buff = await service.GetActivePetBuffAsync(userId: 1);

            buff.Should().NotBeNull();
            buff!.XpMultiplier.Should().BeApproximately(1.0, 0.0001);
            buff.CatchRateBonus.Should().BeApproximately(0.05, 0.0001);
        }

        [Fact]
        public async Task GetActivePetBuffAsync_UmbraType_ShouldApplyHigherCatchRateThanTide()
        {
            var (service, repoMock) = CreateService();
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(1, default))
                .ReturnsAsync(MakePet(PetType.Umbra, PetRarity.Common));

            var buff = await service.GetActivePetBuffAsync(userId: 1);

            buff.Should().NotBeNull();
            buff!.CatchRateBonus.Should().BeApproximately(0.08, 0.0001);
            buff.XpMultiplier.Should().BeApproximately(1.0, 0.0001);
        }

        [Fact]
        public async Task GetActivePetBuffAsync_GaleType_ShouldApplyCatchRateBonus0_06()
        {
            var (service, repoMock) = CreateService();
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(1, default))
                .ReturnsAsync(MakePet(PetType.Gale, PetRarity.Common));

            var buff = await service.GetActivePetBuffAsync(userId: 1);

            buff.Should().NotBeNull();
            buff!.CatchRateBonus.Should().BeApproximately(0.06, 0.0001);
            buff.XpMultiplier.Should().BeApproximately(1.0, 0.0001);
        }

        [Fact]
        public async Task GetActivePetBuffAsync_FloraType_ShouldApplySameCatchRateAsTide()
        {
            var (service, repoMock) = CreateService();
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(1, default))
                .ReturnsAsync(MakePet(PetType.Flora, PetRarity.Common));

            var buff = await service.GetActivePetBuffAsync(userId: 1);

            buff!.CatchRateBonus.Should().BeApproximately(0.05, 0.0001);
            buff.XpMultiplier.Should().BeApproximately(1.0, 0.0001);
        }

        [Fact]
        public async Task GetActivePetBuffAsync_AetherType_ShouldEnableHintShield()
        {
            var (service, repoMock) = CreateService();
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(1, default))
                .ReturnsAsync(MakePet(PetType.Aether, PetRarity.Common));

            var buff = await service.GetActivePetBuffAsync(userId: 1);

            buff.Should().NotBeNull();
            buff!.HasHintShield.Should().BeTrue();
            buff.ReducePenalty.Should().BeFalse();
            buff.XpMultiplier.Should().BeApproximately(1.0, 0.0001);
            buff.CatchRateBonus.Should().BeApproximately(0.0, 0.0001);
        }

        [Fact]
        public async Task GetActivePetBuffAsync_ForgeType_ShouldEnableReducePenalty()
        {
            var (service, repoMock) = CreateService();
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(1, default))
                .ReturnsAsync(MakePet(PetType.Forge, PetRarity.Common));

            var buff = await service.GetActivePetBuffAsync(userId: 1);

            buff.Should().NotBeNull();
            buff!.ReducePenalty.Should().BeTrue();
            buff.HasHintShield.Should().BeFalse();
            buff.XpMultiplier.Should().BeApproximately(1.0, 0.0001);
        }

        [Fact]
        public async Task GetActivePetBuffAsync_PulseType_ShouldApplyBothXpAndCatchRateBuff()
        {
            var (service, repoMock) = CreateService();
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(1, default))
                .ReturnsAsync(MakePet(PetType.Pulse, PetRarity.Common));

            var buff = await service.GetActivePetBuffAsync(userId: 1);

            buff.Should().NotBeNull();
            buff!.XpMultiplier.Should().BeApproximately(1.10, 0.0001);
            buff.CatchRateBonus.Should().BeApproximately(0.05, 0.0001);
        }

        [Fact]
        public async Task GetActivePetBuffAsync_HearthType_ShouldApplySmallXpBonus()
        {
            var (service, repoMock) = CreateService();
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(1, default))
                .ReturnsAsync(MakePet(PetType.Hearth, PetRarity.Common));

            var buff = await service.GetActivePetBuffAsync(userId: 1);

            buff.Should().NotBeNull();
            buff!.XpMultiplier.Should().BeApproximately(1.05, 0.0001);
            buff.CatchRateBonus.Should().BeApproximately(0.0, 0.0001);
            buff.HasHintShield.Should().BeFalse();
            buff.ReducePenalty.Should().BeFalse();
        }

        [Theory]
        [InlineData(PetRarity.Common,    1.10)]
        [InlineData(PetRarity.Uncommon,  1.12)]
        [InlineData(PetRarity.Rare,      1.14)]
        [InlineData(PetRarity.Epic,      1.17)]
        [InlineData(PetRarity.Legendary, 1.20)]
        public async Task GetActivePetBuffAsync_EmberType_AllRarities_ShouldScaleXpMultiplierCorrectly(
            PetRarity rarity, double expectedXpMult)
        {
            var (service, repoMock) = CreateService();
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(1, default))
                .ReturnsAsync(MakePet(PetType.Ember, rarity));

            var buff = await service.GetActivePetBuffAsync(userId: 1);

            buff.Should().NotBeNull();
            buff!.XpMultiplier.Should().BeApproximately(expectedXpMult, 0.0001);
        }

        [Fact]
        public async Task GetActivePetBuffAsync_DualType_EmberAndTide_ShouldMergeXpAndCatchRate()
        {
            var (service, repoMock) = CreateService();
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(1, default))
                .ReturnsAsync(MakePet(PetType.Ember, PetRarity.Common, secondaryType: PetType.Tide));

            var buff = await service.GetActivePetBuffAsync(userId: 1);

            buff.Should().NotBeNull();
            buff!.XpMultiplier.Should().BeApproximately(1.10, 0.0001);
            buff.CatchRateBonus.Should().BeApproximately(0.05, 0.0001);
            buff.BuffName.Should().Contain("Ignite").And.Contain("Current");
        }

        [Fact]
        public async Task GetActivePetBuffAsync_DualType_AetherAndForge_ShouldGrantBothFlags()
        {
            var (service, repoMock) = CreateService();
            repoMock
                .Setup(r => r.GetActivePetByUserIdAsync(1, default))
                .ReturnsAsync(MakePet(PetType.Aether, PetRarity.Common, secondaryType: PetType.Forge));

            var buff = await service.GetActivePetBuffAsync(userId: 1);

            buff.Should().NotBeNull();
            buff!.HasHintShield.Should().BeTrue();
            buff.ReducePenalty.Should().BeTrue();
            buff.XpMultiplier.Should().BeApproximately(1.0, 0.0001);
        }
    }
}
