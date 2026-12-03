using FluentAssertions;
using WordSoul.Domain.DomainServices;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Tests.Policies
{
    public class ThemePetTypePolicyTests
    {
        [Fact]
        public void EveryVocabularySetTheme_ShouldMapToExactlyThreeDistinctSoulkinTypes()
        {
            var allThemes = Enum.GetValues<VocabularySetTheme>();

            foreach (var theme in allThemes)
            {
                var allowed = ThemePetTypePolicy.GetAllowedPetTypes(theme);
                allowed.Should().HaveCount(3, because: $"Theme {theme} should draw from 3 complementary Soulkin types");
                allowed.Should().OnlyHaveUniqueItems();
            }
        }

        [Fact]
        public void EverySoulkinType_ShouldAppearAcrossMultipleBiomes()
        {
            var allTypes = Enum.GetValues<PetType>();

            allTypes.Should().HaveCount(10, because: "WordSoul defines 10 original Soulkin affinities");

            foreach (var petType in allTypes)
            {
                var themes = ThemePetTypePolicy.GetThemesForPetType(petType)
                    .Where(t => t != VocabularySetTheme.Custom)
                    .ToList();

                themes.Count.Should().BeGreaterThanOrEqualTo(3,
                    because: $"Soulkin type {petType} should inhabit multiple regions across the continent");
            }
        }

        [Fact]
        public void DailyLifeTheme_ShouldAllowHearthForgeAndPulse_AndMatchDualTypes()
        {
            var allowed = ThemePetTypePolicy.GetAllowedPetTypes(VocabularySetTheme.DailyLife);

            allowed.Should().ContainInOrder(PetType.Hearth, PetType.Forge, PetType.Pulse);
            ThemePetTypePolicy.IsPetTypeNativeToTheme(VocabularySetTheme.DailyLife, PetType.Hearth).Should().BeTrue();
            ThemePetTypePolicy.IsPetTypeNativeToTheme(VocabularySetTheme.DailyLife, PetType.Flora, PetType.Pulse).Should().BeTrue();
            ThemePetTypePolicy.IsPetTypeNativeToTheme(VocabularySetTheme.DailyLife, PetType.Umbra).Should().BeFalse();
        }

        [Fact]
        public void TypeEffectivenessCalculator_ShouldApplyBalancedSoulkinChart()
        {
            TypeEffectivenessCalculator.Calculate(PetType.Ember, PetType.Flora).Should().Be(2.0);
            TypeEffectivenessCalculator.Calculate(PetType.Tide, PetType.Ember).Should().Be(2.0);
            TypeEffectivenessCalculator.Calculate(PetType.Flora, PetType.Tide).Should().Be(2.0);
            TypeEffectivenessCalculator.Calculate(PetType.Aether, PetType.Umbra).Should().Be(2.0);
            TypeEffectivenessCalculator.Calculate(PetType.Hearth, PetType.Umbra).Should().Be(2.0);

            // Dual-type stacking: Ember vs (Flora + Forge) => 2.0 * 2.0 = 4.0
            TypeEffectivenessCalculator.Calculate(PetType.Ember, PetType.Flora, PetType.Forge).Should().Be(4.0);
            // Dual-type cancellation: Ember vs (Flora + Tide) => 2.0 * 0.5 = 1.0
            TypeEffectivenessCalculator.Calculate(PetType.Ember, PetType.Flora, PetType.Tide).Should().Be(1.0);
        }
    }
}
