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
}

export interface PetAssetRecord {
  id: number;
  name: string;
  description?: string;
  imageUrl?: string;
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
  if (!pet.name?.trim()) dataIssues.push('Thiếu tên');
  if (!pet.rarity) dataIssues.push('Thiếu độ hiếm');
  if (!pet.type) dataIssues.push('Thiếu hệ PetType');
  if (!isActive) dataIssues.push('Đang tắt (Inactive)');

  const data: PillarCheck =
    dataIssues.length === 0
      ? { status: 'ready', detail: `${pet.rarity} · ${pet.type}${pet.secondaryType ? ` / ${pet.secondaryType}` : ''}` }
      : { status: !isActive && dataIssues.length === 1 ? 'warn' : 'missing', detail: dataIssues.join('; ') };

  const descLen = pet.description?.trim().length ?? 0;
  const lore: PillarCheck =
    descLen === 0
      ? { status: 'missing', detail: 'Chưa có mô tả hồ sơ Grimoire (15–25 từ)' }
      : descLen < 15
        ? { status: 'warn', detail: `Lore quá ngắn (${descLen} ký tự)` }
        : descLen > 300
          ? { status: 'warn', detail: `Vượt giới hạn 300 ký tự (${descLen})` }
          : { status: 'ready', detail: `Đạt chuẩn (${descLen} ký tự)` };

  const hasImage = Boolean(pet.imageUrl?.trim());
  const visual: PillarCheck = !hasImage
    ? { status: 'missing', detail: 'Chưa có Sprite (cần 32/48/64px)' }
    : pet.imageRightsCleared === true
      ? { status: 'ready', detail: `Đã có Sprite & xác nhận bản quyền${pet.imageSource ? ` (${pet.imageSource})` : ''}` }
      : { status: 'warn', detail: 'Đã có ảnh nhưng chưa đánh dấu ImageRightsCleared = true' };

  const audio: PillarCheck = {
    status: 'na',
    detail: 'Dùng bộ 18 Core SFX chung (CONTENT_BIBLE §3.2)',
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
    editHref: '/pets',
  };
}

export function evaluateVocabularySetReadiness(set: VocabularySetAssetRecord): ReadinessRow {
  const biome = set.theme || 'Custom';
  const isActive = set.isActive !== false;
  const wordCount = set.totalVocabularies ?? set.vocabularyIds?.length ?? 0;

  const dataIssues: string[] = [];
  if (!set.title?.trim()) dataIssues.push('Thiếu tiêu đề');
  if (!set.theme) dataIssues.push('Thiếu Biome/Theme');
  if (!set.difficultyLevel) dataIssues.push('Thiếu độ khó');
  if (wordCount === 0) dataIssues.push('Chưa có từ vựng nào');
  if (!isActive) dataIssues.push('Đang tắt (Inactive)');

  const data: PillarCheck =
    dataIssues.length === 0
      ? {
          status: 'ready',
          detail: `${wordCount} từ · ${set.difficultyLevel}${set.rewardPoolStatus ? ` · Pool: ${set.rewardPoolStatus}` : ''}`,
        }
      : { status: wordCount === 0 ? 'missing' : 'warn', detail: dataIssues.join('; ') };

  const descLen = set.description?.trim().length ?? 0;
  const lore: PillarCheck =
    descLen === 0
      ? { status: 'missing', detail: 'Chưa có mô tả ngữ cảnh cho bộ từ' }
      : descLen < 15
        ? { status: 'warn', detail: `Mô tả ngắn (${descLen} ký tự)` }
        : { status: 'ready', detail: `Đạt chuẩn (${descLen} ký tự)` };

  const visual: PillarCheck = set.imageUrl?.trim()
    ? { status: 'ready', detail: 'Đã có ảnh nền Biome / Cover (16:9) cho phiên học' }
    : { status: 'warn', detail: 'Chưa có ảnh nền Biome (16:9) — phiên học sẽ dùng nền khí quyển mặc định của Biome' };

  const audio: PillarCheck =
    wordCount > 0
      ? { status: 'na', detail: 'Kiểm tra chi tiết file TTS từng từ ở tab Words' }
      : { status: 'missing', detail: 'Bộ từ rỗng — chưa có từ để sinh TTS' };

  const pillars = [data, lore, visual, audio];
  return {
    key: `set-${set.id}`,
    id: set.id,
    entityKind: 'set',
    name: set.title || `Set #${set.id}`,
    subtitle: `${wordCount} từ · ${set.difficultyLevel ?? '—'}`,
    biome,
    biomes: [biome],
    isActive,
    data,
    lore,
    visual,
    audio,
    overallReady: isOverallReady(pillars),
    missingCount: countMissing(pillars),
    editHref: '/vocabularies',
  };
}

export function evaluateWardenReadiness(gym: GymLeaderAssetRecord): ReadinessRow {
  const biome = gym.theme || 'Custom';
  const petCount = gym.gymLeaderPets?.length ?? 0;

  const dataIssues: string[] = [];
  if (!gym.theme) dataIssues.push('Thiếu Biome/Theme');
  if (!gym.requiredCefrLevel) dataIssues.push('Thiếu mốc CEFR');
  if (petCount < 3) dataIssues.push(`Mới gắn ${petCount}/3 Soulkin đội hình`);
  if (!gym.vocabThreshold || gym.vocabThreshold <= 0) dataIssues.push('Chưa đặt ngưỡng số từ mở khảo hạch');

  const data: PillarCheck =
    dataIssues.length === 0
      ? {
          status: gym.isActive ? 'ready' : 'warn',
          detail: gym.isActive
            ? `Order #${gym.gymOrder} · ${gym.requiredCefrLevel} · ${petCount} Soulkin · Ngưỡng ${gym.vocabThreshold} từ`
            : `Đủ cấu hình nhưng đang ẩn (IsActive = false)`,
        }
      : { status: 'missing', detail: dataIssues.join('; ') };

  const loreIssues: string[] = [];
  if (!gym.title?.trim()) loreIssues.push('Thiếu chức danh');
  if (!gym.badgeName?.trim()) loreIssues.push('Thiếu tên Ấn Ký');
  if ((gym.description?.trim().length ?? 0) < 20) loreIssues.push('Tiểu sử quá ngắn hoặc trống');

  const lore: PillarCheck =
    loreIssues.length === 0
      ? { status: 'ready', detail: `${gym.title} · Ấn Ký: ${gym.badgeName}` }
      : { status: 'missing', detail: loreIssues.join('; ') };

  const hasAvatar = Boolean(gym.avatarUrl?.trim());
  const hasBadge = Boolean(gym.badgeImageUrl?.trim());
  const visual: PillarCheck =
    hasAvatar && hasBadge
      ? { status: 'ready', detail: 'Đủ chân dung (64×64) & ảnh Ấn Ký' }
      : hasAvatar || hasBadge
        ? { status: 'warn', detail: hasAvatar ? 'Thiếu ảnh Ấn Ký (seal_*.png)' : 'Thiếu chân dung Thủ Hộ Vùng (64×64)' }
        : { status: 'missing', detail: 'Thiếu cả chân dung lẫn ảnh Ấn Ký' };

  const audio: PillarCheck = {
    status: 'na',
    detail: 'Dùng bgm_trial_arena & sfx_seal_unlock chung',
  };

  const pillars = [data, lore, visual, audio];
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
    editHref: '/gyms',
  };
}

export function evaluateWordReadiness(word: VocabularyAssetRecord): ReadinessRow {
  const isActive = (word.retirementStatus ?? 'Active') === 'Active';

  const dataIssues: string[] = [];
  if (!word.word?.trim()) dataIssues.push('Thiếu từ tiếng Anh');
  if (!word.meaning?.trim()) dataIssues.push('Thiếu nghĩa tiếng Việt');
  if (!word.partOfSpeech) dataIssues.push('Thiếu từ loại');
  if (!word.cefrLevel) dataIssues.push('Thiếu CEFR');

  const data: PillarCheck =
    dataIssues.length === 0
      ? { status: 'ready', detail: `${word.partOfSpeech} · ${word.cefrLevel} · ${word.pronunciation ?? 'no IPA'}` }
      : { status: 'missing', detail: dataIssues.join('; ') };

  const hasExample = Boolean(word.exampleSentence?.trim());
  const hasDesc = Boolean(word.description?.trim());
  const lore: PillarCheck =
    hasExample && hasDesc
      ? { status: 'ready', detail: 'Đủ mô tả & câu ví dụ ngữ cảnh' }
      : hasExample || hasDesc
        ? { status: 'warn', detail: hasExample ? 'Thiếu mô tả giải nghĩa' : 'Thiếu câu ví dụ' }
        : { status: 'missing', detail: 'Thiếu cả mô tả lẫn câu ví dụ' };

  // Per CONTENT_BIBLE §2.3: images are only required for concrete visual words, optional for abstract words
  const visual: PillarCheck = word.imageUrl?.trim()
    ? { status: 'ready', detail: 'Đã có ảnh minh họa LearningAsset' }
    : { status: 'na', detail: 'Tùy chọn (chỉ bắt buộc với từ cụ thể theo Content Bible)' };

  const audio: PillarCheck = word.pronunciationUrl?.trim()
    ? { status: 'ready', detail: 'Đã cache file phát âm TTS (en-US)' }
    : { status: 'missing', detail: 'Chưa có file phát âm PronunciationUrl' };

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
    editHref: '/words',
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
