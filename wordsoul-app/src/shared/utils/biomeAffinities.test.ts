import { describe, expect, it } from 'vitest';
import {
  ALL_SOULKIN_AFFINITIES,
  THEME_NATIVE_AFFINITIES,
  getNativeAffinitiesForTheme,
  getPrimaryAffinityForTheme,
} from './biomeAffinities';

describe('biomeAffinities', () => {
  it('maps all 19 VocabularySetThemes to 3 distinct Soulkin affinities', () => {
    const entries = Object.entries(THEME_NATIVE_AFFINITIES);
    expect(entries).toHaveLength(19);
    for (const [, affinities] of entries) {
      expect(affinities).toHaveLength(3);
      expect(new Set(affinities).size).toBe(3);
    }
  });

  it('places every Soulkin affinity across at least 3 non-Custom Biomes', () => {
    for (const affinity of ALL_SOULKIN_AFFINITIES) {
      const biomes = Object.entries(THEME_NATIVE_AFFINITIES)
        .filter(([theme, list]) => theme !== 'Custom' && list.includes(affinity))
        .map(([theme]) => theme);
      expect(biomes.length).toBeGreaterThanOrEqual(3);
    }
  });

  it('resolves DailyLife to Hearth / Forge / Pulse and falls back safely', () => {
    expect(getNativeAffinitiesForTheme('DailyLife')).toEqual(['Hearth', 'Forge', 'Pulse']);
    expect(getPrimaryAffinityForTheme('DailyLife')).toBe('Hearth');
    expect(getPrimaryAffinityForTheme('Unknown')).toBe('Hearth');
  });
});
