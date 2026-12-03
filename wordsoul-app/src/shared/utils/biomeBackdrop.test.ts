import { describe, expect, it } from 'vitest';
import { BIOME_BACKDROPS, resolveBiomeBackdrop } from './biomeBackdrop';

describe('resolveBiomeBackdrop', () => {
  it('defines atmospheric fallback profiles for all 19 VocabularySetThemes', () => {
    expect(Object.keys(BIOME_BACKDROPS)).toHaveLength(19);
    for (const spec of Object.values(BIOME_BACKDROPS)) {
      expect(spec.regionVi.length).toBeGreaterThan(0);
      expect(spec.regionEn.length).toBeGreaterThan(0);
      expect(spec.fallbackGradient).toContain('linear-gradient');
    }
  });

  it('uses Tier 1 custom backgroundImageUrl when provided', () => {
    const result = resolveBiomeBackdrop('DailyLife', 'https://res.cloudinary.com/demo/image/upload/biome_dailylife_bg.webp');

    expect(result).not.toBeNull();
    expect(result?.hasCustomImage).toBe(true);
    expect(result?.imageUrl).toBe('https://res.cloudinary.com/demo/image/upload/biome_dailylife_bg.webp');
    expect(result?.regionVi).toBe('Phố Nhịp Sống');
  });

  it('falls back cleanly to Tier 2 Biome atmospheric backdrop when imageUrl is empty', () => {
    const result = resolveBiomeBackdrop('Nature', '   ');

    expect(result).not.toBeNull();
    expect(result?.hasCustomImage).toBe(false);
    expect(result?.imageUrl).toBeNull();
    expect(result?.regionEn).toBe('Verdant Hollow');
  });

  it('returns null for Review sessions with no theme and no custom image', () => {
    expect(resolveBiomeBackdrop(null, null)).toBeNull();
    expect(resolveBiomeBackdrop(undefined, '')).toBeNull();
  });
});
