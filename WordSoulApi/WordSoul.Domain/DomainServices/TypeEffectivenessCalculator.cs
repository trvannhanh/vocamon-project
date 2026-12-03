using WordSoul.Domain.Enums;

namespace WordSoul.Domain.DomainServices
{
    /// <summary>
    /// Bảng khắc chế 10 hệ Soulkin nguyên bản cho Đấu trường & Khảo hạch Thủ Hộ Vùng.
    /// Thiết kế cân bằng 2.0x / 0.5x trực quan (không còn phụ thuộc bảng 18 hệ Pokémon).
    /// </summary>
    public static class TypeEffectivenessCalculator
    {
        private static readonly Dictionary<PetType, Dictionary<PetType, double>> TypeChart = new()
        {
            [PetType.Hearth] = new()
            {
                [PetType.Umbra] = 2.0,
                [PetType.Forge] = 0.5,
                [PetType.Chrono] = 0.5
            },
            [PetType.Flora] = new()
            {
                [PetType.Tide] = 2.0,
                [PetType.Forge] = 2.0,
                [PetType.Ember] = 0.5,
                [PetType.Gale] = 0.5,
                [PetType.Flora] = 0.5
            },
            [PetType.Tide] = new()
            {
                [PetType.Ember] = 2.0,
                [PetType.Forge] = 2.0,
                [PetType.Flora] = 0.5,
                [PetType.Tide] = 0.5,
                [PetType.Chrono] = 0.5
            },
            [PetType.Ember] = new()
            {
                [PetType.Flora] = 2.0,
                [PetType.Forge] = 2.0,
                [PetType.Tide] = 0.5,
                [PetType.Ember] = 0.5,
                [PetType.Gale] = 0.5
            },
            [PetType.Gale] = new()
            {
                [PetType.Flora] = 2.0,
                [PetType.Pulse] = 2.0,
                [PetType.Forge] = 0.5,
                [PetType.Chrono] = 0.5,
                [PetType.Gale] = 0.5
            },
            [PetType.Aether] = new()
            {
                [PetType.Umbra] = 2.0,
                [PetType.Chrono] = 2.0,
                [PetType.Pulse] = 0.5,
                [PetType.Aether] = 0.5
            },
            [PetType.Forge] = new()
            {
                [PetType.Gale] = 2.0,
                [PetType.Chrono] = 2.0,
                [PetType.Ember] = 0.5,
                [PetType.Tide] = 0.5,
                [PetType.Forge] = 0.5
            },
            [PetType.Pulse] = new()
            {
                [PetType.Aether] = 2.0,
                [PetType.Hearth] = 2.0,
                [PetType.Gale] = 0.5,
                [PetType.Umbra] = 0.5,
                [PetType.Pulse] = 0.5
            },
            [PetType.Umbra] = new()
            {
                [PetType.Aether] = 2.0,
                [PetType.Pulse] = 2.0,
                [PetType.Hearth] = 0.5,
                [PetType.Umbra] = 0.5
            },
            [PetType.Chrono] = new()
            {
                [PetType.Tide] = 2.0,
                [PetType.Gale] = 2.0,
                [PetType.Hearth] = 2.0,
                [PetType.Aether] = 0.5,
                [PetType.Forge] = 0.5,
                [PetType.Chrono] = 0.5
            }
        };

        public static double Calculate(PetType attackType, PetType defendType1, PetType? defendType2 = null)
        {
            double multiplier = 1.0;

            if (TypeChart.TryGetValue(attackType, out var attackMatches))
            {
                if (attackMatches.TryGetValue(defendType1, out double m1))
                {
                    multiplier *= m1;
                }

                if (defendType2.HasValue && defendType2.Value != defendType1)
                {
                    if (attackMatches.TryGetValue(defendType2.Value, out double m2))
                    {
                        multiplier *= m2;
                    }
                }
            }

            return multiplier;
        }

        public static string GetEffectivenessText(double multiplier)
        {
            if (multiplier > 1.0) return "Super Effective!";
            if (multiplier < 1.0 && multiplier > 0) return "Not very effective...";
            if (multiplier == 0) return "No effect!";
            return "";
        }
    }
}
