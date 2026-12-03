/**
 * WordSoul Audio Configuration & Route Policy
 * Canonical registry of the 18 Core SFX (Modern UI Acoustic) and 3 BGM tracks
 * defined in WordSoulApi/docs/CONTENT_BIBLE.md (§3.2 – §3.3).
 */

export const CORE_SFX_IDS = [
  // Grimoire UI (4)
  'sfx_book_open',
  'sfx_book_page_flip',
  'sfx_ui_tap',
  'sfx_ui_tab',
  // Learning (5)
  'sfx_learn_correct',
  'sfx_learn_wrong',
  'sfx_learn_nearmiss',
  'sfx_learn_bonus',
  'sfx_learn_complete',
  // Gamification (6)
  'sfx_xp_tick',
  'sfx_level_up',
  'sfx_pact_success',
  'sfx_pact_miss',
  'sfx_evolve',
  'sfx_berry_feed',
  // Arena & Trials (3)
  'sfx_battle_start',
  'sfx_battle_hit',
  'sfx_seal_unlock',
] as const;

export type SfxId = (typeof CORE_SFX_IDS)[number];

export const BGM_IDS = [
  'bgm_grimoire_sanctuary',
  'bgm_trial_arena',
  'bgm_pact_victory',
] as const;

export type BgmId = (typeof BGM_IDS)[number];

export interface AudioPreferences {
  /** Quick mute for BGM & SFX (never mutes academic vocabulary voice). */
  muted: boolean;
  /** Toggle for looping background music while keeping UI/study SFX active. */
  bgmEnabled: boolean;
  /** Dedicated slider for English vocabulary & example pronunciation audio (0..1). */
  voiceVolume: number;
  /** Dedicated slider for SFX & BGM ambience (0..1). */
  ambienceVolume: number;
}

export const DEFAULT_AUDIO_PREFERENCES: AudioPreferences = {
  muted: false,
  bgmEnabled: true,
  voiceVolume: 1.0,
  ambienceVolume: 0.55,
};

export const AUDIO_PREFS_STORAGE_KEY = 'wordsoul_audio_prefs_v1';

export interface RouteAudioPolicy {
  bgm: BgmId | null;
  /** Effective BGM gain multiplier (0 = silent, <= 0.10 = ducked for study, 1.0 = full). */
  duckingFactor: number;
  /** True when BGM must be muted/paused to protect pronunciation audio or microphone capture. */
  muteBgm: boolean;
}

export function clampVolume(value: number, fallback: number): number {
  if (!Number.isFinite(value)) return fallback;
  return Math.min(1, Math.max(0, Math.round(value * 100) / 100));
}

export function normalizeAudioPreferences(
  raw: Partial<AudioPreferences> | null | undefined,
): AudioPreferences {
  return {
    muted: Boolean(raw?.muted ?? DEFAULT_AUDIO_PREFERENCES.muted),
    bgmEnabled:
      typeof raw?.bgmEnabled === 'boolean'
        ? raw.bgmEnabled
        : DEFAULT_AUDIO_PREFERENCES.bgmEnabled,
    voiceVolume: clampVolume(
      raw?.voiceVolume ?? DEFAULT_AUDIO_PREFERENCES.voiceVolume,
      DEFAULT_AUDIO_PREFERENCES.voiceVolume,
    ),
    ambienceVolume: clampVolume(
      raw?.ambienceVolume ?? DEFAULT_AUDIO_PREFERENCES.ambienceVolume,
      DEFAULT_AUDIO_PREFERENCES.ambienceVolume,
    ),
  };
}

/**
 * Escalates chime pitch gently across consecutive correct answers (1.00x -> 1.40x cap)
 * so one acoustic chime file produces a rewarding streak feel without harshness.
 */
export function computeComboPlaybackRate(comboCount = 1): number {
  const step = Math.min(Math.max(Math.floor(comboCount) - 1, 0), 8);
  return Math.round((1.0 + step * 0.05) * 100) / 100;
}

/**
 * Enforces CONTENT_BIBLE §3.3 audio boundaries:
 * - Pronunciation sessions: strict silence for microphone clarity.
 * - Learning sessions: BGM auto-muted/ducked so English TTS is always clear.
 * - Battle arenas: Arena BGM loop.
 * - Grimoire Book OS (Layer 1): Calm Sanctuary BGM loop.
 * - Layer 0 (Landing / Auth): Silent until user enters the Grimoire.
 */
export function resolveRouteAudioPolicy(pathname: string): RouteAudioPolicy {
  const path = pathname.toLowerCase();

  if (path.startsWith('/pronunciation')) {
    return { bgm: null, duckingFactor: 0, muteBgm: true };
  }

  if (path.startsWith('/learningsession')) {
    return { bgm: 'bgm_grimoire_sanctuary', duckingFactor: 0.08, muteBgm: true };
  }

  if (
    path.startsWith('/arena/') ||
    path.startsWith('/pvp/arena/')
  ) {
    if (path.endsWith('/result')) {
      return { bgm: null, duckingFactor: 0, muteBgm: true };
    }
    return { bgm: 'bgm_trial_arena', duckingFactor: 1.0, muteBgm: false };
  }

  if (
    path === '/' ||
    path.startsWith('/login') ||
    path.startsWith('/register') ||
    path.startsWith('/auth/')
  ) {
    return { bgm: null, duckingFactor: 0, muteBgm: true };
  }

  // Layer 1: Grimoire Book OS
  return { bgm: 'bgm_grimoire_sanctuary', duckingFactor: 1.0, muteBgm: false };
}

export function getSfxAssetUrl(id: SfxId): string {
  return `/audio/sfx/${id}.ogg`;
}

export function getBgmAssetUrl(id: BgmId): string {
  return `/audio/bgm/${id}.ogg`;
}
