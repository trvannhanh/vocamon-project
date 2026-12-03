/**
 * Asset Readiness evaluation helpers aligned with WordSoulApi/docs/CONTENT_BIBLE.md.
 * Evaluates Data | Lore | Visual | Audio across Soulkins (Pets), Vocabulary Sets,
 * Realm Wardens (Gym Leaders), and Vocabulary Words.
 */

export type PillarStatus = 'ready' | 'warn' | 'missing' | 'na';

export interface PillarCheck {
  status: PillarStatus;
  detail: string;
}

export interface ReadinessRow {
  key: string;
  id: number;
  entityKind: 'soulkin' | 'set' | 'warden' | 'word';
  name: string;
  subtitle?: string;
  biome: string;
  biomes: string[];
  isActive: boolean;
  data: PillarCheck;
  lore: PillarCheck;
  visual: PillarCheck;
  audio: PillarCheck;
  overallReady: boolean;
  missingCount: number;
  editHref: string;
  actionLabel?: string;
}

export interface PetAssetRecord {
  id: number;
  name: string;
  description?: string;
  imageUrl?: string;
  avatarUrl?: string;
  visualAssets?: Record<string, { slot: string; url: string; rightsCleared?: boolean }>;
  rarity?: string;
  type?: string;
  secondaryType?: string;
  isActive?: boolean;
  imageRightsCleared?: boolean;
  imageSource?: string;
}

export interface VocabularySetAssetRecord {
  id: number;
  title: string;
  theme?: string;
  description?: string;
  imageUrl?: string;
  difficultyLevel?: string;
  isActive?: boolean;
  isPublic?: boolean;
  vocabularyIds?: number[];
  totalVocabularies?: number;
  rewardPoolStatus?: string;
}

export interface GymLeaderAssetRecord {
  id: number;
  gymOrder: number;
  name: string;
  title?: string;
  description?: string;
  badgeName?: string;
  avatarUrl?: string;
  badgeImageUrl?: string;
  theme?: string;
  requiredCefrLevel?: string;
  vocabThreshold?: number;
  isActive: boolean;
  gymLeaderPets?: Array<{ id: number; pet?: { id: number; name: string } }>;
}

export interface VocabularyAssetRecord {
  id: number;
  word: string;
  meaning?: string;
  imageUrl?: string;
  pronunciation?: string;
  pronunciationUrl?: string;
  partOfSpeech?: string;
  cefrLevel?: string;
  description?: string;
  exampleSentence?: string;
  rightsCleared?: boolean;
  retirementStatus?: string;
}

/**
 * Many-to-many mapping from VocabularySetTheme (Biome) -> native Soulkin PetTypes.
 * Mirrors WordSoul.Domain.Policies.ThemePetTypePolicy exactly.
 */
export const THEME_TO_PET_TYPES: Record<string, string[]> = {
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

export function getBiomesForPetTypes(primaryType?: string, secondaryType?: string): string[] {
  const matched = new Set<string>();
  for (const [theme, types] of Object.entries(THEME_TO_PET_TYPES)) {
    if (theme === 'Custom') continue;
    if ((primaryType && types.includes(primaryType)) || (secondaryType && types.includes(secondaryType))) {
      matched.add(theme);
    }
  }
  return matched.size > 0 ? Array.from(matched) : ['Custom'];
}

export const BIOME_OPTIONS: string[] = [
  'DailyLife',
  'Nature',
  'Food',
  'Weather',
  'Technology',
  'Travel',
  'Health',
  'Sports',
  'Business',
  'Science',
  'Art',
  'Communication',
  'Mystery',
  'Dark',
  'Academic',
  'Challenge',
  'TrapWords',
  'System',
  'Custom',
];

function countMissing(pillars: PillarCheck[]): number {
  return pillars.filter(p => p.status === 'missing' || p.status === 'warn').length;
}

function isOverallReady(pillars: PillarCheck[]): boolean {
  return pillars.every(p => p.status === 'ready' || p.status === 'na');
}

export function evaluateSoulkinReadiness(pet: PetAssetRecord): ReadinessRow {
  const biomes = getBiomesForPetTypes(pet.type, pet.secondaryType);
  const biome = biomes[0] ?? 'Custom';
  const isActive = pet.isActive !== false;

  const dataIssues: string[] = [];
  if (!pet.name?.trim()) dataIssues.push('Missing name');
  if (!pet.rarity) dataIssues.push('Missing rarity');
  if (!pet.type) dataIssues.push('Missing PetType affinity');
  if (!isActive) dataIssues.push('Inactive');

  const data: PillarCheck =
    dataIssues.length === 0
      ? { status: 'ready', detail: `${pet.rarity} · ${pet.type}${pet.secondaryType ? ` / ${pet.secondaryType}` : ''}` }
      : { status: !isActive && dataIssues.length === 1 ? 'warn' : 'missing', detail: dataIssues.join('; ') };

  const descLen = pet.description?.trim().length ?? 0;
  const lore: PillarCheck =
    descLen === 0
      ? { status: 'missing', detail: 'Missing Grimoire lore description (15-25 words recommended)' }
      : descLen < 15
        ? { status: 'warn', detail: `Lore too short (${descLen} chars)` }
        : descLen > 300
          ? { status: 'warn', detail: `Exceeds 300-char limit (${descLen} chars)` }
          : { status: 'ready', detail: `Ready (${descLen} chars)` };

  const imageUrl = pet.imageUrl?.trim() ?? '';
  const isDefaultPlaceholder = imageUrl === '' || imageUrl.toLowerCase() === '/assets/pet-default.svg';
  const hasAvatarSlot = Boolean(pet.visualAssets?.Avatar || pet.avatarUrl);
  const hasIdleSlot = Boolean(pet.visualAssets?.IdleSprite);
  const slotSummary = `Slots: Base ${!isDefaultPlaceholder ? '✓' : '—'} · Avatar ${hasAvatarSlot ? '✓' : '—'} · IdleSprite ${hasIdleSlot ? '✓' : '—'}`;
  const visual: PillarCheck = !imageUrl
    ? { status: 'missing', detail: `Missing sprite (needs 32/48/64px pixel sprite). ${slotSummary}` }
    : isDefaultPlaceholder
      ? { status: 'warn', detail: `Using default placeholder (/assets/pet-default.svg) — upload or generate a sprite. ${slotSummary}` }
      : pet.imageRightsCleared === true
        ? {
            status: 'ready',
            detail: `Sprite uploaded & rights cleared${pet.imageSource ? ` (${pet.imageSource})` : ''} · ${slotSummary}`,
          }
        : { status: 'warn', detail: `Sprite uploaded but ImageRightsCleared is false · ${slotSummary}` };

  const audio: PillarCheck = {
    status: 'na',
    detail: 'Uses shared 18 Core SFX set (CONTENT_BIBLE §3.2)',
  };

  const pillars = [data, lore, visual, audio];
  return {
    key: `soulkin-${pet.id}`,
    id: pet.id,
    entityKind: 'soulkin',
    name: pet.name || `Pet #${pet.id}`,
    subtitle: `${pet.rarity ?? '—'} · ${pet.type ?? '—'}${pet.secondaryType ? ` / ${pet.secondaryType}` : ''}`,
    biome,
    biomes,
    isActive,
    data,
    lore,
    visual,
    audio,
    overallReady: isOverallReady(pillars),
    missingCount: countMissing(pillars),
    editHref: `/pets?editId=${pet.id}`,
    actionLabel: 'Edit',
  };
}

export function evaluateVocabularySetReadiness(set: VocabularySetAssetRecord): ReadinessRow {
  const biome = set.theme || 'Custom';
  const isActive = set.isActive !== false;
  const wordCount = set.totalVocabularies ?? set.vocabularyIds?.length ?? 0;

  const dataIssues: string[] = [];
  if (!set.title?.trim()) dataIssues.push('Missing title');
  if (!set.theme) dataIssues.push('Missing Biome/Theme');
  if (!set.difficultyLevel) dataIssues.push('Missing difficulty level');
  if (wordCount === 0) dataIssues.push('No vocabulary words attached');
  if (!isActive) dataIssues.push('Inactive');

  const data: PillarCheck =
    dataIssues.length === 0
      ? {
          status: 'ready',
          detail: `${wordCount} words · ${set.difficultyLevel}${set.rewardPoolStatus ? ` · Pool: ${set.rewardPoolStatus}` : ''}`,
        }
      : { status: wordCount === 0 ? 'missing' : 'warn', detail: dataIssues.join('; ') };

  const descLen = set.description?.trim().length ?? 0;
  const lore: PillarCheck =
    descLen === 0
      ? { status: 'missing', detail: 'Missing context description for vocabulary set' }
      : descLen < 15
        ? { status: 'warn', detail: `Short description (${descLen} chars)` }
        : { status: 'ready', detail: `Ready (${descLen} chars)` };

  const visual: PillarCheck = set.imageUrl?.trim()
    ? { status: 'ready', detail: 'Biome background / cover (16:9) configured for learning sessions' }
    : { status: 'warn', detail: 'Missing Biome background (16:9) — sessions will fall back to atmospheric default' };

  const audio: PillarCheck =
    wordCount > 0
      ? { status: 'na', detail: 'Inspect word-level TTS audio in the Words tab' }
      : { status: 'missing', detail: 'Empty set — attach words to generate TTS audio' };

  const pillars = [data, lore, visual, audio];
  const needsSetMetadataEdit = wordCount > 0 && (lore.status !== 'ready' || visual.status !== 'ready' || !isActive);

  return {
    key: `set-${set.id}`,
    id: set.id,
    entityKind: 'set',
    name: set.title || `Set #${set.id}`,
    subtitle: `${wordCount} words · ${set.difficultyLevel ?? '—'}`,
    biome,
    biomes: [biome],
    isActive,
    data,
    lore,
    visual,
    audio,
    overallReady: isOverallReady(pillars),
    missingCount: countMissing(pillars),
    editHref: needsSetMetadataEdit ? `/vocabularies/${set.id}?edit=1` : `/vocabularies/${set.id}`,
    actionLabel: wordCount === 0 ? 'Manage' : 'Edit',
  };
}

export function evaluateWardenReadiness(gym: GymLeaderAssetRecord): ReadinessRow {
  const biome = gym.theme || 'Custom';
  const petCount = gym.gymLeaderPets?.length ?? 0;

  const dataIssues: string[] = [];
  if (!gym.theme) dataIssues.push('Missing Biome/Theme');
  if (!gym.requiredCefrLevel) dataIssues.push('Missing CEFR level');
  if (petCount < 3) dataIssues.push(`Only ${petCount}/3 boss Soulkins assigned`);
  if (!gym.vocabThreshold || gym.vocabThreshold <= 0) dataIssues.push('Missing vocabulary unlock threshold');

  const data: PillarCheck =
    dataIssues.length === 0
      ? {
          status: gym.isActive ? 'ready' : 'warn',
          detail: gym.isActive
            ? `Order #${gym.gymOrder} · ${gym.requiredCefrLevel} · ${petCount} Soulkins · Threshold ${gym.vocabThreshold} words`
            : 'Fully configured but currently paused (IsActive = false)',
        }
      : { status: 'missing', detail: dataIssues.join('; ') };

  const loreIssues: string[] = [];
  if (!gym.title?.trim()) loreIssues.push('Missing title');
  if (!gym.badgeName?.trim()) loreIssues.push('Missing seal / badge name');
  if ((gym.description?.trim().length ?? 0) < 20) loreIssues.push('Bio too short or empty');

  const lore: PillarCheck =
    loreIssues.length === 0
      ? { status: 'ready', detail: `${gym.title} · Seal: ${gym.badgeName}` }
      : { status: 'missing', detail: loreIssues.join('; ') };

  const hasAvatar = Boolean(gym.avatarUrl?.trim());
  const hasBadge = Boolean(gym.badgeImageUrl?.trim());
  const visual: PillarCheck =
    hasAvatar && hasBadge
      ? { status: 'ready', detail: 'Portrait (64x64) & Seal icon configured' }
      : hasAvatar || hasBadge
        ? { status: 'warn', detail: hasAvatar ? 'Missing Seal icon (seal_*.png)' : 'Missing Warden portrait (64x64)' }
        : { status: 'missing', detail: 'Missing both Warden portrait and Seal icon' };

  const audio: PillarCheck = {
    status: 'na',
    detail: 'Uses shared bgm_trial_arena & sfx_seal_unlock',
  };

  const pillars = [data, lore, visual, audio];
  const onlyMissingBossPets = petCount < 3 && lore.status === 'ready' && visual.status === 'ready';

  return {
    key: `warden-${gym.id}`,
    id: gym.id,
    entityKind: 'warden',
    name: gym.name || `Warden #${gym.id}`,
    subtitle: gym.title || `Gym #${gym.gymOrder}`,
    biome,
    biomes: [biome],
    isActive: gym.isActive,
    data,
    lore,
    visual,
    audio,
    overallReady: isOverallReady(pillars),
    missingCount: countMissing(pillars),
    editHref: onlyMissingBossPets ? `/gyms?editPetsId=${gym.id}` : `/gyms?editId=${gym.id}`,
    actionLabel: onlyMissingBossPets ? '3 Pets' : 'Edit',
  };
}

export function evaluateWordReadiness(word: VocabularyAssetRecord): ReadinessRow {
  const isActive = (word.retirementStatus ?? 'Active') === 'Active';

  const dataIssues: string[] = [];
  if (!word.word?.trim()) dataIssues.push('Missing English word');
  if (!word.meaning?.trim()) dataIssues.push('Missing meaning');
  if (!word.partOfSpeech) dataIssues.push('Missing part of speech');
  if (!word.cefrLevel) dataIssues.push('Missing CEFR level');

  const data: PillarCheck =
    dataIssues.length === 0
      ? { status: 'ready', detail: `${word.partOfSpeech} · ${word.cefrLevel} · ${word.pronunciation ?? 'no IPA'}` }
      : { status: 'missing', detail: dataIssues.join('; ') };

  const hasExample = Boolean(word.exampleSentence?.trim());
  const hasDesc = Boolean(word.description?.trim());
  const lore: PillarCheck =
    hasExample && hasDesc
      ? { status: 'ready', detail: 'Description & context example sentence ready' }
      : hasExample || hasDesc
        ? { status: 'warn', detail: hasExample ? 'Missing usage description' : 'Missing example sentence' }
        : { status: 'missing', detail: 'Missing both description and example sentence' };

  // Per CONTENT_BIBLE §2.3: images are only required for concrete visual words, optional for abstract words
  const visual: PillarCheck = word.imageUrl?.trim()
    ? { status: 'ready', detail: 'LearningAsset illustration uploaded' }
    : { status: 'na', detail: 'Optional (required only for concrete visual nouns per Content Bible)' };

  const audio: PillarCheck = word.pronunciationUrl?.trim()
    ? { status: 'ready', detail: 'Cached TTS pronunciation audio (en-US)' }
    : { status: 'missing', detail: 'Missing PronunciationUrl audio' };

  const pillars = [data, lore, visual, audio];
  return {
    key: `word-${word.id}`,
    id: word.id,
    entityKind: 'word',
    name: word.word,
    subtitle: word.meaning,
    biome: 'All',
    biomes: ['All'],
    isActive,
    data,
    lore,
    visual,
    audio,
    overallReady: isOverallReady(pillars),
    missingCount: countMissing(pillars),
    editHref: `/words?editId=${word.id}&word=${encodeURIComponent(word.word)}`,
    actionLabel: 'Edit',
  };
}

export interface ReadinessSummary {
  total: number;
  readyCount: number;
  readyPercent: number;
  visualClearedCount: number;
  loreReadyCount: number;
  incompleteCount: number;
}

export function computeSummary(rows: ReadinessRow[]): ReadinessSummary {
  const total = rows.length;
  const readyCount = rows.filter(r => r.overallReady).length;
  const visualClearedCount = rows.filter(r => r.visual.status === 'ready').length;
  const loreReadyCount = rows.filter(r => r.lore.status === 'ready').length;
  const incompleteCount = total - readyCount;
  return {
    total,
    readyCount,
    readyPercent: total === 0 ? 0 : Math.round((readyCount / total) * 100),
    visualClearedCount,
    loreReadyCount,
    incompleteCount,
  };
}
