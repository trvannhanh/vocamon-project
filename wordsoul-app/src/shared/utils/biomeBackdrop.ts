export interface BiomeBackdropSpec {
  themeKey: string;
  regionVi: string;
  regionEn: string;
  accentColor: string;
  fallbackGradient: string;
}

export interface ResolvedBiomeBackdrop extends BiomeBackdropSpec {
  imageUrl: string | null;
  hasCustomImage: boolean;
}

export const BIOME_BACKDROPS: Record<string, BiomeBackdropSpec> = {
  DailyLife: {
    themeKey: 'DailyLife',
    regionVi: 'Phố Nhịp Sống',
    regionEn: 'Hearthlane',
    accentColor: '#b45309',
    fallbackGradient: 'radial-gradient(circle at 22% 18%, rgba(254, 215, 140, 0.34), transparent 55%), linear-gradient(180deg, #5e4431 0%, #3a2a1f 100%)',
  },
  Nature: {
    themeKey: 'Nature',
    regionVi: 'Thung Lũng Thảo Mộc',
    regionEn: 'Verdant Hollow',
    accentColor: '#047857',
    fallbackGradient: 'radial-gradient(circle at 25% 20%, rgba(110, 199, 120, 0.28), transparent 55%), linear-gradient(180deg, #274432 0%, #172a20 100%)',
  },
  Food: {
    themeKey: 'Food',
    regionVi: 'Bếp Lửa Hương Vị',
    regionEn: 'Spicehearth Market',
    accentColor: '#c2410c',
    fallbackGradient: 'radial-gradient(circle at 20% 20%, rgba(247, 130, 50, 0.32), transparent 55%), linear-gradient(180deg, #5c2d1f 0%, #321811 100%)',
  },
  Weather: {
    themeKey: 'Weather',
    regionVi: 'Đỉnh Gió Mây',
    regionEn: 'Cloudspire Ridge',
    accentColor: '#0369a1',
    fallbackGradient: 'radial-gradient(circle at 75% 18%, rgba(147, 197, 253, 0.28), transparent 55%), linear-gradient(180deg, #2d4b66 0%, #1a2d40 100%)',
  },
  Technology: {
    themeKey: 'Technology',
    regionVi: 'Tháp Cơ Khí',
    regionEn: 'Clockwork Spire',
    accentColor: '#475569',
    fallbackGradient: 'radial-gradient(circle at 25% 20%, rgba(251, 191, 36, 0.24), transparent 52%), linear-gradient(180deg, #2b3545 0%, #171e29 100%)',
  },
  Travel: {
    themeKey: 'Travel',
    regionVi: 'Cảng Viễn Du',
    regionEn: 'Wayfarer Crossings',
    accentColor: '#0e7490',
    fallbackGradient: 'radial-gradient(circle at 70% 22%, rgba(234, 212, 170, 0.28), transparent 54%), linear-gradient(180deg, #2e4e58 0%, #1c3138 100%)',
  },
  Health: {
    themeKey: 'Health',
    regionVi: 'Vườn Dưỡng Linh',
    regionEn: 'Balmwood Sanctuary',
    accentColor: '#059669',
    fallbackGradient: 'radial-gradient(circle at 30% 20%, rgba(167, 243, 208, 0.26), transparent 55%), linear-gradient(180deg, #2d4c43 0%, #1a2f2a 100%)',
  },
  Sports: {
    themeKey: 'Sports',
    regionVi: 'Bãi Rèn Ý Chí',
    regionEn: 'Vigor Grounds',
    accentColor: '#b91c1c',
    fallbackGradient: 'radial-gradient(circle at 25% 20%, rgba(251, 146, 60, 0.28), transparent 55%), linear-gradient(180deg, #523026 0%, #2d1a14 100%)',
  },
  Business: {
    themeKey: 'Business',
    regionVi: 'Phố Thương Hội',
    regionEn: 'Gilded Exchange',
    accentColor: '#92400e',
    fallbackGradient: 'radial-gradient(circle at 25% 20%, rgba(217, 169, 98, 0.26), transparent 55%), linear-gradient(180deg, #3c352d 0%, #231f1a 100%)',
  },
  Science: {
    themeKey: 'Science',
    regionVi: 'Đài Nghiên Cứu',
    regionEn: 'Aether Observatory',
    accentColor: '#1d4ed8',
    fallbackGradient: 'radial-gradient(circle at 30% 20%, rgba(56, 189, 248, 0.24), transparent 55%), linear-gradient(180deg, #1f3352 0%, #111c30 100%)',
  },
  Art: {
    themeKey: 'Art',
    regionVi: 'Xưởng Sắc Màu',
    regionEn: 'Pigment Atelier',
    accentColor: '#be185d',
    fallbackGradient: 'radial-gradient(circle at 28% 20%, rgba(244, 114, 182, 0.24), transparent 55%), linear-gradient(180deg, #4b2d3c 0%, #2b1822 100%)',
  },
  Communication: {
    themeKey: 'Communication',
    regionVi: 'Bến Sóng Tin',
    regionEn: 'Echo Harbor',
    accentColor: '#0284c7',
    fallbackGradient: 'radial-gradient(circle at 70% 20%, rgba(34, 211, 238, 0.24), transparent 55%), linear-gradient(180deg, #1d4057 0%, #112636 100%)',
  },
  Mystery: {
    themeKey: 'Mystery',
    regionVi: 'Đầm Sương Cổ',
    regionEn: 'Veilmarsh Ruins',
    accentColor: '#6d28d9',
    fallbackGradient: 'radial-gradient(circle at 30% 20%, rgba(167, 139, 250, 0.22), transparent 55%), linear-gradient(180deg, #2d2342 0%, #171224 100%)',
  },
  Dark: {
    themeKey: 'Dark',
    regionVi: 'Hẻm Bóng Trầm',
    regionEn: 'Duskward Alley',
    accentColor: '#4c1d95',
    fallbackGradient: 'radial-gradient(circle at 25% 20%, rgba(245, 158, 11, 0.16), transparent 50%), linear-gradient(180deg, #231d29 0%, #120f17 100%)',
  },
  Academic: {
    themeKey: 'Academic',
    regionVi: 'Thư Viện Tầng Cao',
    regionEn: 'High Folio Archive',
    accentColor: '#3730a3',
    fallbackGradient: 'radial-gradient(circle at 25% 20%, rgba(224, 200, 154, 0.22), transparent 55%), linear-gradient(180deg, #2b2c44 0%, #181929 100%)',
  },
  Challenge: {
    themeKey: 'Challenge',
    regionVi: 'Đỉnh Khảo Hạch',
    regionEn: 'Crucible Summit',
    accentColor: '#b45309',
    fallbackGradient: 'radial-gradient(circle at 50% 15%, rgba(251, 191, 36, 0.24), transparent 55%), linear-gradient(180deg, #472e24 0%, #241712 100%)',
  },
  TrapWords: {
    themeKey: 'TrapWords',
    regionVi: 'Mê Cung Ngữ Nghĩa',
    regionEn: 'Riddlemire',
    accentColor: '#7e22ce',
    fallbackGradient: 'radial-gradient(circle at 70% 25%, rgba(192, 132, 252, 0.22), transparent 55%), linear-gradient(180deg, #352142 0%, #1c1124 100%)',
  },
  System: {
    themeKey: 'System',
    regionVi: 'Điện Luật Cổ',
    regionEn: 'Sovereign Axis',
    accentColor: '#a16207',
    fallbackGradient: 'radial-gradient(circle at 50% 18%, rgba(250, 204, 21, 0.24), transparent 55%), linear-gradient(180deg, #2b293c 0%, #141422 100%)',
  },
  Custom: {
    themeKey: 'Custom',
    regionVi: 'Trang Sổ Tự Do',
    regionEn: 'Open Folio',
    accentColor: '#8c7258',
    fallbackGradient: 'radial-gradient(circle at 25% 20%, rgba(223, 209, 181, 0.24), transparent 55%), linear-gradient(180deg, #4b3b2c 0%, #2b2118 100%)',
  },
};

function sanitizeBackdropUrl(url?: string | null): string | null {
  const trimmed = url?.trim();
  if (!trimmed) return null;
  if (trimmed.endsWith('pet-default.svg')) return null;
  return trimmed;
}

/**
 * 2-tier Biome backdrop resolver for LearningSession & Set headers:
 * - Tier 1: Custom set Biome background (VocabularySet.ImageUrl -> LearningSessionDto.backgroundImageUrl)
 * - Tier 2: Biome atmospheric palette & region identity by VocabularySetTheme
 */
export function resolveBiomeBackdrop(
  theme?: string | null,
  backgroundImageUrl?: string | null,
): ResolvedBiomeBackdrop | null {
  const cleanUrl = sanitizeBackdropUrl(backgroundImageUrl);
  const spec = theme ? BIOME_BACKDROPS[theme] : undefined;

  if (!spec && !cleanUrl) {
    return null;
  }

  const base = spec ?? BIOME_BACKDROPS.Custom;
  return {
    ...base,
    imageUrl: cleanUrl,
    hasCustomImage: Boolean(cleanUrl),
  };
}
