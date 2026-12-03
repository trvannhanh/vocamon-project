/**
 * 7-Layer Soulkin Visual DNA Prompt Builder
 * Aligned with WordSoulApi/docs/CONTENT_BIBLE.md (§1.4 & §2) and ThemePetTypePolicy.cs.
 *
 * Synthesizes a consistent visual prompt from:
 *   1. Identity & Description (Name + Lore)
 *   2. Primary Affinity (Type) — core material & silhouette language
 *   3. Secondary Affinity (SecondaryType) — subtle accent modifier
 *   4. Rarity Tier — silhouette complexity, ornamentation, aura ceiling & grid floor
 *   5. Evolution Stage — anatomical proportions & continuity from Base Form
 *   6. Native Biome / VocabularySetTheme & Region Context — local props & atmosphere
 *   7. Grimoire 16-bit Pixel Art Lock — angle, lighting, outlines, background, original IP
 */

import { getBiomesForPetTypes } from '@/app/(admin)/asset-readiness/readiness';

export interface AffinityVisualSpec {
  primaryMaterial: string;
  secondaryAccent: string;
  paletteHint: string;
}

export interface RarityVisualSpec {
  silhouetteComplexity: string;
  ornamentation: string;
  recommendedGrid: '32x32' | '48x48' | '64x64';
}

export interface BiomeVisualProfile {
  regionNameEn: string;
  atmosphere: string;
  localProps: string;
}

export const AFFINITY_VISUAL_SPECS: Record<string, AffinityVisualSpec> = {
  Hearth: {
    primaryMaterial: 'warm cozy ceramic, woven linen, soft fur or vellum-parchment textures, gentle lantern-amber warmth',
    secondaryAccent: 'warm lantern glow flecks and hand-stitched cloth trim',
    paletteHint: 'warm cream, amber honey, terracotta brown',
  },
  Flora: {
    primaryMaterial: 'living leaves, soft forest moss, botanical petals, and carved warm oak textures',
    secondaryAccent: 'tiny sprouting leaf buds and herbal blossom markings',
    paletteHint: 'emerald leaf, sage moss, warm bark brown',
  },
  Tide: {
    primaryMaterial: 'translucent water-droplet crest, smooth river-stone scales, seafoam ribbons, and pearlescent shell accents',
    secondaryAccent: 'rippling aqua mist trails and pearlescent droplet beads',
    paletteHint: 'cerulean tide, seafoam teal, pearl cream',
  },
  Ember: {
    primaryMaterial: 'glowing hearth-coal core, heated copper plates, warm flame-tuft mane or tail',
    secondaryAccent: 'subtle warm ember sparks and burnished copper markings',
    paletteHint: 'terracotta crimson, burnt orange, golden ember',
  },
  Gale: {
    primaryMaterial: 'aerodynamic layered feathers, wispy cloud-tuft ruff, wind-swept cloth streamers',
    secondaryAccent: 'floating breeze wisps and feather-light wing motifs',
    paletteHint: 'sky blue, cloud ivory, soft slate',
  },
  Aether: {
    primaryMaterial: 'luminous ink-crystal prisms, floating ancient letter glyphs, scholarly brass lenses',
    secondaryAccent: 'tiny orbiting ink-light runes and crystal refraction glints',
    paletteHint: 'deep indigo, cyan ink-glow, antique parchment',
  },
  Forge: {
    primaryMaterial: 'crafted antique brass gears, neat clockwork joints, riveted slate-steel casing, leather straps',
    secondaryAccent: 'small brass clockwork filigree and precision rivets',
    paletteHint: 'burnished brass, iron slate, oiled leather brown',
  },
  Pulse: {
    primaryMaterial: 'expressive brush-stroke markings, resonant string or chime motifs, lively ribbon-like crest',
    secondaryAccent: 'delicate musical chime accents and vibrant pigment splashes',
    paletteHint: 'coral rose, plum violet, warm gold',
  },
  Umbra: {
    primaryMaterial: 'velvet ink-shadow wisps, mysterious carved porcelain mask or hood, pale moonlit trim',
    secondaryAccent: 'trailing dark-ink smoke and silver crescent glints',
    paletteHint: 'twilight plum, midnight ink, moonlit silver',
  },
  Chrono: {
    primaryMaterial: 'ancient hourglass sand-glass chambers, engraved sundial rings, weathered gold-leaf sigils',
    secondaryAccent: 'floating golden hourglass dust and antique wax-seal rings',
    paletteHint: 'antique gold, deep bronze, nocturnal navy',
  },
};

export const RARITY_VISUAL_SPECS: Record<string, RarityVisualSpec> = {
  Common: {
    silhouetteComplexity: 'compact, humble, instantly readable simple silhouette with approachable cozy posture',
    ornamentation: 'minimal accessories, zero magical aura or clutter',
    recommendedGrid: '32x32',
  },
  Uncommon: {
    silhouetteComplexity: 'clear expressive silhouette with one memorable distinguishing feature',
    ornamentation: 'one small practical regional prop (tiny scarf, charm, brass clasp, or leaf tag), no heavy aura',
    recommendedGrid: '32x32',
  },
  Rare: {
    silhouetteComplexity: 'refined, proud, well-proportioned silhouette with layered design craft',
    ornamentation: 'crafted brass or vellum crest details and a subtle signature glint',
    recommendedGrid: '48x48',
  },
  Epic: {
    silhouetteComplexity: 'intricate, commanding multi-layered silhouette with mythic storybook stature',
    ornamentation: 'ornate Grimoire pact-sigil motifs and rich elemental craftsmanship',
    recommendedGrid: '64x64',
  },
  Legendary: {
    silhouetteComplexity: 'sovereign ancient centerpiece silhouette, dignified and timeless',
    ornamentation: 'luminous Grimoire wax-seal rings, masterwork ceremonial relics, subtle sovereign glow without visual noise',
    recommendedGrid: '64x64',
  },
};

export const BIOME_VISUAL_PROFILES: Record<string, BiomeVisualProfile> = {
  DailyLife: {
    regionNameEn: 'Hearthlane',
    atmosphere: 'sunlit cobblestone town, cozy domestic warmth, steady morning routines',
    localProps: 'porcelain teacup, brass pocket clock, warm lamp wick, folded vellum note',
  },
  Nature: {
    regionNameEn: 'Verdant Hollow',
    atmosphere: 'sun-dappled ancient forest glade, fresh morning dew, calm wildlife',
    localProps: 'acorn cap, mossy twig, dewdrop leaf, wildflower petal',
  },
  Food: {
    regionNameEn: 'Spicehearth Market',
    atmosphere: 'warm bustling hearth-kitchen, aromatic spices, copper cookware',
    localProps: 'copper kettle, spice pouch, cinnamon bark, warm hearth ember',
  },
  Weather: {
    regionNameEn: 'Cloudspire Ridge',
    atmosphere: 'high breezy cliffs, shifting rainclouds, clear sunlit gusts',
    localProps: 'weathervane fin, raindrop crystal, wind-ribbon scarf',
  },
  Technology: {
    regionNameEn: 'Clockwork Spire',
    atmosphere: 'inventive brass observatory, humming conduits, precision blueprints',
    localProps: 'brass gear halo, glowing glass filament, caliper clasp',
  },
  Travel: {
    regionNameEn: 'Wayfarer Crossings',
    atmosphere: 'open horizon trails, wooden compass posts, weathered satchels',
    localProps: 'tiny brass compass, map scroll, traveler satchel strap',
  },
  Health: {
    regionNameEn: 'Balmwood Sanctuary',
    atmosphere: 'serene herbal apothecary garden, gentle restorative warmth',
    localProps: 'herbal mortar, glass tonic vial, soothing chamomile blossom',
  },
  Sports: {
    regionNameEn: 'Vigor Grounds',
    atmosphere: 'energetic sunlit training courtyard, rhythmic motion, determination',
    localProps: 'woven headband, athletic bronze anklet, dynamic action stance',
  },
  Business: {
    regionNameEn: 'Gilded Exchange',
    atmosphere: 'orderly stone guildhall, ledger scales, disciplined craft',
    localProps: 'miniature balance scale, wax-sealed ledger, polished brass monocle',
  },
  Science: {
    regionNameEn: 'Aether Observatory',
    atmosphere: 'quiet astrolabe hall, glass prisms, curious analytical discovery',
    localProps: 'miniature astrolabe ring, glass prism lens, ink-quill antenna',
  },
  Art: {
    regionNameEn: 'Pigment Atelier',
    atmosphere: 'poetic sunlit studio, handcrafted textiles, expressive brushwork',
    localProps: 'ink-dipped brush tail, stitched tapestry ribbon, palette charm',
  },
  Communication: {
    regionNameEn: 'Echo Harbor',
    atmosphere: 'lively waterfront signal towers, carrier bells, flowing messages',
    localProps: 'brass signal bell, wax-sealed envelope, rippling wave crest',
  },
  Mystery: {
    regionNameEn: 'Veilmarsh Ruins',
    atmosphere: 'quiet moonlit lantern ruins, floating mist, unspoken legends',
    localProps: 'dim hooded lantern, veiled scroll fragment, pale mist wisp',
  },
  Dark: {
    regionNameEn: 'Duskward Alley',
    atmosphere: 'nocturnal stone arches, sharp watchful shadows, stern justice',
    localProps: 'iron lantern cage, tattered ink cloak, watchful amber eyes',
  },
  Academic: {
    regionNameEn: 'High Folio Archive',
    atmosphere: 'towering quiet library stacks, crisp parchment, disciplined intellect',
    localProps: 'bookmark ribbon, stacked miniature tomes, brass spectacles',
  },
  Challenge: {
    regionNameEn: 'Crucible Summit',
    atmosphere: 'wind-carved trial peak, ancient stone monoliths, resilient mastery',
    localProps: 'engraved trial crest, tempered armor plates, glowing wax seal',
  },
  TrapWords: {
    regionNameEn: 'Riddlemire',
    atmosphere: 'playful deceptive twilight maze, mirrored lanterns, clever wordplay',
    localProps: 'two-faced porcelain mask, tangled ink ribbon, mischievous grin',
  },
  System: {
    regionNameEn: 'Sovereign Axis',
    atmosphere: 'grand celestial hall of ancient linguistic laws and golden rings',
    localProps: 'interlocking golden law rings, ancient seal tablet, regal crest',
  },
  Custom: {
    regionNameEn: 'Open Folio',
    atmosphere: 'versatile scholarly field-journal companion ready for any topic',
    localProps: 'blank parchment charm, quill feather, brass bookmark',
  },
};

export interface SoulkinPromptInput {
  name?: string;
  description?: string;
  type?: string;
  secondaryType?: string;
  rarity?: string;
  baseFormId?: number;
  baseFormName?: string;
  nextEvolutionId?: number;
  requiredLevel?: number;
  primaryBiome?: string;
  vocabSetContext?: string;
  backgroundMode?: 'magenta' | 'parchment';
}

export interface SoulkinPromptResult {
  prompt: string;
  evolutionStage: 1 | 2 | 3;
  recommendedGrid: '32x32' | '48x48' | '64x64';
  resolvedBiome: string;
  nativeBiomes: string[];
}

export function resolveEvolutionStage(input: Pick<SoulkinPromptInput, 'baseFormId' | 'nextEvolutionId' | 'requiredLevel'>): 1 | 2 | 3 {
  if (!input.baseFormId) return 1;
  if (input.nextEvolutionId) return 2;
  if ((input.requiredLevel ?? 0) >= 20) return 3;
  return 2;
}

export function buildSoulkinImagePrompt(input: SoulkinPromptInput): SoulkinPromptResult {
  const name = input.name?.trim() || 'Unnamed Soulkin';
  const primaryType = input.type && AFFINITY_VISUAL_SPECS[input.type] ? input.type : 'Hearth';
  const secondaryType = input.secondaryType && AFFINITY_VISUAL_SPECS[input.secondaryType] && input.secondaryType !== primaryType
    ? input.secondaryType
    : undefined;
  const rarity = input.rarity && RARITY_VISUAL_SPECS[input.rarity] ? input.rarity : 'Common';

  const nativeBiomes = getBiomesForPetTypes(primaryType, secondaryType);
  const resolvedBiome = input.primaryBiome && BIOME_VISUAL_PROFILES[input.primaryBiome]
    ? input.primaryBiome
    : (nativeBiomes[0] ?? 'DailyLife');

  const evolutionStage = resolveEvolutionStage(input);
  const primarySpec = AFFINITY_VISUAL_SPECS[primaryType];
  const secondarySpec = secondaryType ? AFFINITY_VISUAL_SPECS[secondaryType] : undefined;
  const raritySpec = RARITY_VISUAL_SPECS[rarity];
  const biomeProfile = BIOME_VISUAL_PROFILES[resolvedBiome] ?? BIOME_VISUAL_PROFILES.DailyLife;

  const gridFloor: '32x32' | '48x48' | '64x64' =
    evolutionStage === 3 || rarity === 'Epic' || rarity === 'Legendary'
      ? '64x64'
      : evolutionStage === 2 || rarity === 'Rare'
        ? '48x48'
        : raritySpec.recommendedGrid;

  const stageDirection =
    evolutionStage === 1
      ? 'Stage 1 base form: juvenile cute proportions, slightly larger expressive eyes, compact soft silhouette'
      : evolutionStage === 2
        ? `Stage 2 mid evolution${input.baseFormName ? ` (evolving from ${input.baseFormName})` : ''}: adolescent balanced proportions, sharper silhouette, emerging craft details while preserving base form identity and palette`
        : `Stage 3 final evolution${input.baseFormName ? ` (final form of ${input.baseFormName} line)` : ''}: mature commanding posture, fully realized crest and craftsmanship while clearly echoing base form silhouette DNA`;

  const bgDirection =
    input.backgroundMode === 'parchment'
      ? 'clean solid warm light cream background (#FBF7ED)'
      : 'solid flat bright magenta background (#FF00FF) for automated pixel background removal';

  const parts: string[] = [
    `16-bit pixel art original fantasy creature sprite "${name}" (WordSoul Soulkin, ${gridFloor} target density)`,
    input.description?.trim() ? `Concept & behavior: ${input.description.trim()}` : '',
    `Primary affinity (${primaryType}): ${primarySpec.primaryMaterial}; palette tones: ${primarySpec.paletteHint}`,
    secondarySpec ? `Secondary affinity accent (${secondaryType}): ${secondarySpec.secondaryAccent}` : '',
    `Rarity tier (${rarity}): ${raritySpec.silhouetteComplexity}; ${raritySpec.ornamentation}`,
    stageDirection,
    `Native region (${biomeProfile.regionNameEn} / ${resolvedBiome}): inspired by ${biomeProfile.atmosphere}; subtle regional motif cues such as ${biomeProfile.localProps}`,
    input.vocabSetContext?.trim() ? `Vocabulary theme nuance: ${input.vocabSetContext.trim()}` : '',
    `Art direction lock: three-quarter front view facing slightly left, single centered full-body creature, warm parchment-friendly Endesga-style palette, top-left directional light, crisp hue-shifted dark colored pixel outlines (no pure black), ${bgDirection}, zero text, zero UI frame, zero ground shadow, 100% original non-Pokemon bestiary design`,
  ].filter(Boolean);

  return {
    prompt: parts.join('. '),
    evolutionStage,
    recommendedGrid: gridFloor,
    resolvedBiome,
    nativeBiomes,
  };
}

/**
 * Generates a close-up headshot portrait prompt for the Pet's Avatar slot
 * (used in HUD badges, dialogue corners, and compact collection rows).
 */
export function buildSoulkinAvatarPrompt(input: SoulkinPromptInput): string {
  const name = input.name?.trim() || 'Original Soulkin';
  const primaryType = input.type && AFFINITY_VISUAL_SPECS[input.type] ? input.type : 'Hearth';
  const primarySpec = AFFINITY_VISUAL_SPECS[primaryType];
  const secondarySpec =
    input.secondaryType && input.secondaryType !== primaryType
      ? AFFINITY_VISUAL_SPECS[input.secondaryType]
      : undefined;

  const bgDirection =
    input.backgroundMode === 'parchment'
      ? 'soft warm parchment cream background (#F4ECE1)'
      : 'solid flat bright magenta background (#FF00FF) for clean chroma-key transparency';

  const parts = [
    `16-bit pixel art close-up headshot portrait icon of original fantasy Soulkin companion "${name}"`,
    input.description?.trim() ? `Character identity: ${input.description.trim()}` : '',
    `Material & palette cues: ${primarySpec.primaryMaterial} (${primarySpec.paletteHint})`,
    secondarySpec ? `Subtle accent: ${secondarySpec.secondaryAccent}` : '',
    `Composition lock: tight bust/face close-up framed cleanly for a 32x32 or 64x64 square avatar badge, expressive readable eyes, three-quarter angle facing slightly left, crisp hue-shifted dark colored pixel outlines (no pure black), ${bgDirection}, zero text, zero frame, 100% original design`,
  ].filter(Boolean);

  return parts.join('. ');
}

export interface BiomeBackgroundPromptInput {
  theme?: string;
  title?: string;
  description?: string;
  difficultyLevel?: string;
  timeOfDay?: 'daylight' | 'twilight';
}

/**
 * Generates a 16:9 atmospheric Biome scenery prompt for VocabularySet.ImageUrl,
 * used both as set cover and as the LearningSession backdrop (with readability scrim).
 */
export function buildBiomeBackgroundPrompt(input: BiomeBackgroundPromptInput): string {
  const resolvedTheme = input.theme && BIOME_VISUAL_PROFILES[input.theme] ? input.theme : 'DailyLife';
  const profile = BIOME_VISUAL_PROFILES[resolvedTheme];
  const lighting =
    input.timeOfDay === 'twilight'
      ? 'soft twilight lantern glow and warm dusk sky, Midnight Grimoire atmosphere'
      : 'soft golden morning sunlight filtering across the scene, warm Daylight Parchment atmosphere';
  const difficultyTone =
    input.difficultyLevel === 'Hard'
      ? 'majestic deeper horizon with slightly richer architectural depth'
      : input.difficultyLevel === 'Medium'
        ? 'balanced layered mid-ground with inviting scholarly depth'
        : 'open, calm, welcoming foreground with gentle depth';

  const parts = [
    `16-bit pixel art scenic landscape background of "${profile.regionNameEn}" (${resolvedTheme} biome in WordSoul parallel realm)`,
    `Environment atmosphere: ${profile.atmosphere}`,
    `Subtle environmental landmarks and props: ${profile.localProps}`,
    input.title?.trim() ? `Set theme nuance ("${input.title.trim()}")${input.description?.trim() ? `: ${input.description.trim()}` : ''}` : '',
    `Lighting & mood: ${lighting}; ${difficultyTone}`,
    'Composition lock: wide 16:9 establishing vista with calm uncluttered center area suitable as a study session backdrop behind UI cards, cohesive warm Endesga-32 inspired palette, crisp pixel art scenery, zero characters, zero creatures, zero text, zero UI borders',
  ].filter(Boolean);

  return parts.join('. ');
}

