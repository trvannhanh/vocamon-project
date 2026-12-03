using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Policies
{
    /// <summary>
    /// Nguồn chân lý duy nhất quy định quan hệ nhiều-nhiều giữa Biome (VocabularySetTheme)
    /// và các hệ sinh vật Soulkin (PetType) xuất hiện khi tạo bộ từ vựng.
    /// - Mỗi Theme ưu tiên bốc sinh vật từ 3 hệ tương thích.
    /// - Mỗi hệ Soulkin xuất hiện tự nhiên ở nhiều vùng (3–8 Biomes).
    /// </summary>
    public static class ThemePetTypePolicy
    {
        private static readonly IReadOnlyDictionary<VocabularySetTheme, IReadOnlyList<PetType>> ThemeToPetTypes =
            new Dictionary<VocabularySetTheme, IReadOnlyList<PetType>>
            {
                // ── BASIC ──────────────────────────────────────────────────────
                [VocabularySetTheme.DailyLife]     = [PetType.Hearth, PetType.Forge,  PetType.Pulse],
                [VocabularySetTheme.Nature]        = [PetType.Flora,  PetType.Tide,   PetType.Gale],
                [VocabularySetTheme.Food]          = [PetType.Ember,  PetType.Flora,  PetType.Hearth],
                [VocabularySetTheme.Weather]       = [PetType.Gale,   PetType.Tide,   PetType.Ember],

                // ── INTERMEDIATE ───────────────────────────────────────────────
                [VocabularySetTheme.Technology]    = [PetType.Forge,  PetType.Aether, PetType.Chrono],
                [VocabularySetTheme.Travel]        = [PetType.Gale,   PetType.Tide,   PetType.Flora],
                [VocabularySetTheme.Health]        = [PetType.Flora,  PetType.Hearth, PetType.Pulse],
                [VocabularySetTheme.Sports]        = [PetType.Ember,  PetType.Gale,   PetType.Forge],

                // ── ADVANCED / SPECIALIZED ─────────────────────────────────────
                [VocabularySetTheme.Business]      = [PetType.Forge,  PetType.Chrono, PetType.Aether],
                [VocabularySetTheme.Science]       = [PetType.Aether, PetType.Forge,  PetType.Tide],
                [VocabularySetTheme.Art]           = [PetType.Pulse,  PetType.Flora,  PetType.Umbra],
                [VocabularySetTheme.Communication] = [PetType.Tide,   PetType.Pulse,  PetType.Gale],

                // ── ABSTRACT ───────────────────────────────────────────────────
                [VocabularySetTheme.Mystery]       = [PetType.Umbra,  PetType.Chrono, PetType.Aether],
                [VocabularySetTheme.Dark]          = [PetType.Umbra,  PetType.Ember,  PetType.Forge],
                [VocabularySetTheme.Academic]      = [PetType.Aether, PetType.Chrono, PetType.Umbra],

                // ── SPECIAL ────────────────────────────────────────────────────
                [VocabularySetTheme.Challenge]     = [PetType.Chrono, PetType.Ember,  PetType.Forge],
                [VocabularySetTheme.TrapWords]     = [PetType.Umbra,  PetType.Pulse,  PetType.Aether],
                [VocabularySetTheme.System]        = [PetType.Chrono, PetType.Aether, PetType.Forge],

                // ── ARTIFICIAL / USER CUSTOM ───────────────────────────────────
                [VocabularySetTheme.Custom]        = [PetType.Hearth, PetType.Aether, PetType.Pulse],
            };

        public static IReadOnlyDictionary<VocabularySetTheme, IReadOnlyList<PetType>> AllMappings => ThemeToPetTypes;

        /// <summary>Trả về danh sách các hệ Soulkin được ưu tiên xuất hiện trong Theme.</summary>
        public static IReadOnlyList<PetType> GetAllowedPetTypes(VocabularySetTheme theme)
            => ThemeToPetTypes.TryGetValue(theme, out var types)
                ? types
                : [PetType.Hearth, PetType.Aether, PetType.Pulse];

        /// <summary>Trả về toàn bộ các vùng (Theme) nơi một hệ Soulkin có thể xuất hiện.</summary>
        public static IReadOnlyList<VocabularySetTheme> GetThemesForPetType(PetType petType)
            => ThemeToPetTypes
                .Where(kvp => kvp.Value.Contains(petType))
                .Select(kvp => kvp.Key)
                .ToList();

        /// <summary>Kiểm tra một sinh vật (hệ chính hoặc hệ phụ) có thuộc hệ sinh thái của Theme hay không.</summary>
        public static bool IsPetTypeNativeToTheme(VocabularySetTheme theme, PetType primaryType, PetType? secondaryType = null)
        {
            var allowed = GetAllowedPetTypes(theme);
            return allowed.Contains(primaryType) || (secondaryType.HasValue && allowed.Contains(secondaryType.Value));
        }
    }
}
