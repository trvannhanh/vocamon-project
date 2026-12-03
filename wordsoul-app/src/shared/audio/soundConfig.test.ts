import { describe, expect, it } from 'vitest';
import {
  BGM_IDS,
  CORE_SFX_IDS,
  DEFAULT_AUDIO_PREFERENCES,
  computeComboPlaybackRate,
  getBgmAssetUrl,
  getSfxAssetUrl,
  normalizeAudioPreferences,
  resolveRouteAudioPolicy,
} from './soundConfig';

describe('soundConfig', () => {
  it('registers the exact 18 Core SFX and 3 BGM tracks from CONTENT_BIBLE', () => {
    expect(CORE_SFX_IDS).toHaveLength(18);
    expect(new Set(CORE_SFX_IDS).size).toBe(18);
    expect(BGM_IDS).toEqual([
      'bgm_grimoire_sanctuary',
      'bgm_trial_arena',
      'bgm_pact_victory',
    ]);
    expect(getSfxAssetUrl('sfx_book_page_flip')).toBe('/audio/sfx/sfx_book_page_flip.ogg');
    expect(getBgmAssetUrl('bgm_grimoire_sanctuary')).toBe('/audio/bgm/bgm_grimoire_sanctuary.ogg');
  });

  it('auto-mutes/ducks BGM during LearningSession and Pronunciation to protect English voice', () => {
    const learning = resolveRouteAudioPolicy('/learningSession/42');
    expect(learning.muteBgm).toBe(true);
    expect(learning.duckingFactor).toBeLessThanOrEqual(0.1);

    const pronunciation = resolveRouteAudioPolicy('/pronunciation/session');
    expect(pronunciation.muteBgm).toBe(true);
    expect(pronunciation.bgm).toBeNull();
    expect(pronunciation.duckingFactor).toBe(0);
  });

  it('assigns Sanctuary BGM in Grimoire Book OS and Arena BGM during battles', () => {
    expect(resolveRouteAudioPolicy('/home')).toEqual({
      bgm: 'bgm_grimoire_sanctuary',
      duckingFactor: 1.0,
      muteBgm: false,
    });
    expect(resolveRouteAudioPolicy('/pets/7')).toEqual({
      bgm: 'bgm_grimoire_sanctuary',
      duckingFactor: 1.0,
      muteBgm: false,
    });
    expect(resolveRouteAudioPolicy('/arena/12')).toEqual({
      bgm: 'bgm_trial_arena',
      duckingFactor: 1.0,
      muteBgm: false,
    });
    expect(resolveRouteAudioPolicy('/pvp/arena/99')).toEqual({
      bgm: 'bgm_trial_arena',
      duckingFactor: 1.0,
      muteBgm: false,
    });
    expect(resolveRouteAudioPolicy('/login').muteBgm).toBe(true);
  });

  it('escalates combo playbackRate gently and caps at 1.40x', () => {
    expect(computeComboPlaybackRate(0)).toBe(1.0);
    expect(computeComboPlaybackRate(1)).toBe(1.0);
    expect(computeComboPlaybackRate(2)).toBe(1.05);
    expect(computeComboPlaybackRate(5)).toBe(1.2);
    expect(computeComboPlaybackRate(9)).toBe(1.4);
    expect(computeComboPlaybackRate(25)).toBe(1.4);
  });

  it('clamps and normalizes persisted audio preferences safely', () => {
    expect(normalizeAudioPreferences(undefined)).toEqual(DEFAULT_AUDIO_PREFERENCES);
    expect(
      normalizeAudioPreferences({
        muted: true,
        bgmEnabled: false,
        voiceVolume: 2.5,
        ambienceVolume: -0.4,
      }),
    ).toEqual({
      muted: true,
      bgmEnabled: false,
      voiceVolume: 1,
      ambienceVolume: 0,
    });
  });
});
