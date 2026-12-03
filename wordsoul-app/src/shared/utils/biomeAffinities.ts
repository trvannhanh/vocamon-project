/**
 * Many-to-many Biome (VocabularySetTheme) -> Soulkin Affinity (PetType) registry.
 * Mirrors WordSoul.Domain.Policies.ThemePetTypePolicy exactly.
 */

export type SoulkinAffinity =
  | 'Hearth'
  | 'Flora'
  | 'Tide'
  | 'Ember'
  | 'Gale'
  | 'Aether'
  | 'Forge'
  | 'Pulse'
  | 'Umbra'
  | 'Chrono';

export const ALL_SOULKIN_AFFINITIES: readonly SoulkinAffinity[] = [
  'Hearth',
  'Flora',
  'Tide',
  'Ember',
  'Gale',
  'Aether',
  'Forge',
  'Pulse',
  'Umbra',
  'Chrono',
] as const;

export const THEME_NATIVE_AFFINITIES: Record<string, readonly SoulkinAffinity[]> = {
  DailyLife: ['Hearth', 'Forge', 'Pulse'],
  Nature: ['Flora', 'Tide', 'Gale'],
  Food: ['Ember', 'Flora', 'Hearth'],
  Weather: ['Gale', 'Tide', 'Ember'],
  Technology: ['Forge', 'Aether', 'Chrono'],
  Travel: ['Gale', 'Tide', 'Flora'],
  Health: ['Flora', 'Hearth', 'Pulse'],
  Sports: ['Ember', 'Gale', 'Forge'],
  Business: ['Forge', 'Chrono', 'Aether'],
  Science: ['Aether', 'Forge', 'Tide'],
  Art: ['Pulse', 'Flora', 'Umbra'],
  Communication: ['Tide', 'Pulse', 'Gale'],
  Mystery: ['Umbra', 'Chrono', 'Aether'],
  Dark: ['Umbra', 'Ember', 'Forge'],
  Academic: ['Aether', 'Chrono', 'Umbra'],
  Challenge: ['Chrono', 'Ember', 'Forge'],
  TrapWords: ['Umbra', 'Pulse', 'Aether'],
  System: ['Chrono', 'Aether', 'Forge'],
  Custom: ['Hearth', 'Aether', 'Pulse'],
};

export function getNativeAffinitiesForTheme(theme?: string | null): readonly SoulkinAffinity[] {
  if (!theme) return THEME_NATIVE_AFFINITIES.Custom;
  return THEME_NATIVE_AFFINITIES[theme] ?? THEME_NATIVE_AFFINITIES.Custom;
}

export function getPrimaryAffinityForTheme(theme?: string | null): SoulkinAffinity {
  return getNativeAffinitiesForTheme(theme)[0] ?? 'Hearth';
}
