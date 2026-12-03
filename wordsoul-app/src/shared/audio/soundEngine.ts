import { useSyncExternalStore } from 'react';
import {
  AUDIO_PREFS_STORAGE_KEY,
  DEFAULT_AUDIO_PREFERENCES,
  computeComboPlaybackRate,
  getBgmAssetUrl,
  getSfxAssetUrl,
  normalizeAudioPreferences,
  resolveRouteAudioPolicy,
  type AudioPreferences,
  type BgmId,
  type RouteAudioPolicy,
  type SfxId,
} from './soundConfig';

export interface PlaySfxOptions {
  comboCount?: number;
  volumeScale?: number;
}

type PrefsListener = () => void;

function readStoredPrefs(): AudioPreferences {
  if (typeof window === 'undefined') return DEFAULT_AUDIO_PREFERENCES;
  try {
    const raw = window.localStorage.getItem(AUDIO_PREFS_STORAGE_KEY);
    if (!raw) return DEFAULT_AUDIO_PREFERENCES;
    return normalizeAudioPreferences(JSON.parse(raw) as Partial<AudioPreferences>);
  } catch {
    return DEFAULT_AUDIO_PREFERENCES;
  }
}

function writeStoredPrefs(prefs: AudioPreferences): void {
  if (typeof window === 'undefined') return;
  try {
    window.localStorage.setItem(AUDIO_PREFS_STORAGE_KEY, JSON.stringify(prefs));
  } catch {
    /* ignore storage quota or private mode errors */
  }
}

class WordSoulSoundEngine {
  private prefs: AudioPreferences = readStoredPrefs();
  private listeners = new Set<PrefsListener>();
  private ctx: AudioContext | null = null;
  private bufferCache = new Map<SfxId, AudioBuffer | null>();
  private loadingBuffers = new Map<SfxId, Promise<AudioBuffer | null>>();

  private bgmAudio: HTMLAudioElement | null = null;
  private activeBgmId: BgmId | null = null;
  private missingBgmIds = new Set<BgmId>();
  private routePolicy: RouteAudioPolicy = { bgm: null, duckingFactor: 0, muteBgm: true };
  private gestureUnlocked = false;

  public getPreferences = (): AudioPreferences => this.prefs;

  public subscribe = (listener: PrefsListener): (() => void) => {
    this.listeners.add(listener);
    return () => {
      this.listeners.delete(listener);
    };
  };

  public updatePreferences(patch: Partial<AudioPreferences>): void {
    this.prefs = normalizeAudioPreferences({ ...this.prefs, ...patch });
    writeStoredPrefs(this.prefs);
    this.applyBgmState();
    for (const listener of this.listeners) {
      listener();
    }
  }

  public toggleMute(): void {
    this.updatePreferences({ muted: !this.prefs.muted });
  }

  public getVoiceVolume(): number {
    return this.prefs.voiceVolume;
  }

  public unlockFromGesture(): void {
    this.gestureUnlocked = true;
    const ctx = this.ensureAudioContext();
    if (ctx && ctx.state === 'suspended') {
      ctx.resume().catch(() => { /* ignore autoplay lock */ });
    }
    this.applyBgmState();
  }

  public syncRoute(pathname: string): void {
    this.routePolicy = resolveRouteAudioPolicy(pathname);
    this.applyBgmState();
  }

  public playSfx(id: SfxId, options: PlaySfxOptions = {}): void {
    if (typeof window === 'undefined') return;
    if (this.prefs.muted || this.prefs.ambienceVolume <= 0) return;

    const ctx = this.ensureAudioContext();
    if (!ctx) return;
    if (ctx.state === 'suspended') {
      ctx.resume().catch(() => { /* ignore */ });
    }

    const gain = Math.min(1, this.prefs.ambienceVolume * (options.volumeScale ?? 1));
    const rate = id === 'sfx_learn_correct'
      ? computeComboPlaybackRate(options.comboCount ?? 1)
      : 1.0;

    // 1. Play cached real .ogg AudioBuffer if already loaded
    if (this.bufferCache.has(id)) {
      const cached = this.bufferCache.get(id);
      if (cached) {
        this.playBuffer(ctx, cached, gain, rate);
        return;
      }
      // Known absent file -> synthesize immediately with warm acoustic fallback
      this.synthesizeAcousticSfx(ctx, id, gain, rate);
      return;
    }

    // 2. First trigger: synthesize immediately for zero latency while attempting lazy .ogg load
    this.synthesizeAcousticSfx(ctx, id, gain, rate);
    void this.tryLoadSfxBuffer(ctx, id);
  }

  public playVictoryJingle(): void {
    this.playSfx('sfx_seal_unlock', { volumeScale: 1.05 });
  }

  private ensureAudioContext(): AudioContext | null {
    if (typeof window === 'undefined') return null;
    if (this.ctx) return this.ctx;
    const AudioCtx = window.AudioContext || (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
    if (!AudioCtx) return null;
    try {
      this.ctx = new AudioCtx();
    } catch {
      return null;
    }
    return this.ctx;
  }

  private playBuffer(ctx: AudioContext, buffer: AudioBuffer, volume: number, playbackRate: number): void {
    const source = ctx.createBufferSource();
    const gainNode = ctx.createGain();
    source.buffer = buffer;
    source.playbackRate.value = playbackRate;
    gainNode.gain.value = volume;
    source.connect(gainNode);
    gainNode.connect(ctx.destination);
    source.start();
  }

  private async tryLoadSfxBuffer(ctx: AudioContext, id: SfxId): Promise<AudioBuffer | null> {
    if (this.loadingBuffers.has(id)) {
      return this.loadingBuffers.get(id)!;
    }

    const loader = (async () => {
      try {
        const res = await fetch(getSfxAssetUrl(id));
        if (!res.ok) {
          this.bufferCache.set(id, null);
          return null;
        }
        const contentType = res.headers.get('content-type') ?? '';
        if (contentType.includes('text/html')) {
          // SPA fallback returned index.html -> asset file not dropped in yet
          this.bufferCache.set(id, null);
          return null;
        }
        const arr = await res.arrayBuffer();
        const decoded = await ctx.decodeAudioData(arr);
        this.bufferCache.set(id, decoded);
        return decoded;
      } catch {
        this.bufferCache.set(id, null);
        return null;
      } finally {
        this.loadingBuffers.delete(id);
      }
    })();

    this.loadingBuffers.set(id, loader);
    return loader;
  }

  private applyBgmState(): void {
    if (typeof window === 'undefined') return;
    const { bgm, duckingFactor, muteBgm } = this.routePolicy;
    const shouldPlay =
      this.gestureUnlocked &&
      !this.prefs.muted &&
      this.prefs.bgmEnabled &&
      this.prefs.ambienceVolume > 0 &&
      !muteBgm &&
      bgm !== null &&
      !this.missingBgmIds.has(bgm);

    if (!shouldPlay || !bgm) {
      if (this.bgmAudio && !this.bgmAudio.paused) {
        this.bgmAudio.pause();
      }
      return;
    }

    const effectiveVolume = Math.min(0.45, this.prefs.ambienceVolume * 0.35 * duckingFactor);

    if (this.activeBgmId !== bgm || !this.bgmAudio) {
      if (this.bgmAudio) {
        this.bgmAudio.pause();
      }
      const audio = new Audio(getBgmAssetUrl(bgm));
      audio.loop = bgm !== 'bgm_pact_victory';
      audio.volume = effectiveVolume;
      audio.onerror = () => {
        // Real .ogg BGM file not dropped into public/audio/bgm yet -> fail silently
        this.missingBgmIds.add(bgm);
        audio.pause();
      };
      this.bgmAudio = audio;
      this.activeBgmId = bgm;
    } else {
      this.bgmAudio.volume = effectiveVolume;
    }

    if (this.bgmAudio.paused) {
      this.bgmAudio.play().catch(() => { /* autoplay blocked until gesture */ });
    }
  }

  /**
   * Warm Modern UI Acoustic fallback synth (wood marimba, soft felt chimes, filtered paper brush).
   * Intentionally avoids harsh 8-bit square waves to keep long study sessions calm and pleasant.
   */
  private synthesizeAcousticSfx(ctx: AudioContext, id: SfxId, volume: number, rate: number): void {
    const now = ctx.currentTime;
    const baseGain = Math.min(0.32, volume * 0.28);

    const playTone = (
      freq: number,
      startOffset: number,
      duration: number,
      type: OscillatorType = 'sine',
      gainMult = 1.0,
      endFreq?: number,
    ) => {
      const osc = ctx.createOscillator();
      const g = ctx.createGain();
      osc.type = type;
      osc.frequency.setValueAtTime(freq * rate, now + startOffset);
      if (endFreq) {
        osc.frequency.exponentialRampToValueAtTime(Math.max(40, endFreq * rate), now + startOffset + duration);
      }
      g.gain.setValueAtTime(0.0001, now + startOffset);
      g.gain.linearRampToValueAtTime(baseGain * gainMult, now + startOffset + 0.012);
      g.gain.exponentialRampToValueAtTime(0.0001, now + startOffset + duration);
      osc.connect(g);
      g.connect(ctx.destination);
      osc.start(now + startOffset);
      osc.stop(now + startOffset + duration + 0.02);
    };

    const playPaperBrush = (startOffset: number, duration: number, centerHz = 1100, gainMult = 0.45) => {
      const frameCount = Math.max(1, Math.floor(ctx.sampleRate * duration));
      const buffer = ctx.createBuffer(1, frameCount, ctx.sampleRate);
      const data = buffer.getChannelData(0);
      for (let i = 0; i < frameCount; i++) {
        data[i] = (Math.random() * 2 - 1) * Math.sin((i / frameCount) * Math.PI);
      }
      const src = ctx.createBufferSource();
      src.buffer = buffer;

      const filter = ctx.createBiquadFilter();
      filter.type = 'bandpass';
      filter.frequency.setValueAtTime(centerHz, now + startOffset);
      filter.Q.setValueAtTime(1.4, now + startOffset);

      const g = ctx.createGain();
      g.gain.setValueAtTime(baseGain * gainMult, now + startOffset);
      g.gain.exponentialRampToValueAtTime(0.0001, now + startOffset + duration);

      src.connect(filter);
      filter.connect(g);
      g.connect(ctx.destination);
      src.start(now + startOffset);
    };

    switch (id) {
      case 'sfx_book_open':
        playTone(420, 0, 0.07, 'triangle', 0.55, 290); // Brass clasp click
        playPaperBrush(0.05, 0.16, 950, 0.55);
        break;
      case 'sfx_book_page_flip':
        playPaperBrush(0, 0.14, 1300, 0.5);
        break;
      case 'sfx_ui_tap':
        playTone(320, 0, 0.05, 'triangle', 0.45, 210);
        break;
      case 'sfx_ui_tab':
        playPaperBrush(0, 0.08, 1600, 0.35);
        playTone(460, 0.01, 0.06, 'sine', 0.3);
        break;
      case 'sfx_learn_correct':
        // Warm wooden marimba two-note chime (scales with comboCount via rate)
        playTone(523.25, 0, 0.14, 'sine', 0.85);
        playTone(659.25, 0.065, 0.22, 'triangle', 0.7);
        break;
      case 'sfx_learn_wrong':
        // Gentle low wooden thud — non-punishing
        playTone(210, 0, 0.14, 'triangle', 0.6, 155);
        break;
      case 'sfx_learn_nearmiss':
        playTone(392, 0, 0.09, 'sine', 0.55);
        playTone(440, 0.08, 0.12, 'sine', 0.5);
        break;
      case 'sfx_learn_bonus':
        playTone(587.33, 0, 0.12, 'sine', 0.75);
        playTone(739.99, 0.06, 0.14, 'sine', 0.75);
        playTone(880.0, 0.12, 0.28, 'triangle', 0.75);
        break;
      case 'sfx_learn_complete':
        playTone(440, 0, 0.2, 'sine', 0.75);
        playTone(554.37, 0.09, 0.22, 'sine', 0.75);
        playTone(659.25, 0.18, 0.26, 'sine', 0.8);
        playTone(880, 0.28, 0.42, 'triangle', 0.7);
        break;
      case 'sfx_xp_tick':
        playTone(640, 0, 0.05, 'sine', 0.45, 760);
        break;
      case 'sfx_level_up':
        playTone(523.25, 0, 0.16, 'triangle', 0.75);
        playTone(659.25, 0.08, 0.18, 'triangle', 0.75);
        playTone(783.99, 0.16, 0.22, 'sine', 0.8);
        playTone(1046.5, 0.25, 0.4, 'sine', 0.85);
        break;
      case 'sfx_pact_success':
        // Wax-seal press + warm resonant major chord
        playTone(190, 0, 0.09, 'triangle', 0.6, 120);
        playTone(523.25, 0.07, 0.35, 'sine', 0.7);
        playTone(659.25, 0.13, 0.38, 'sine', 0.65);
        playTone(783.99, 0.19, 0.45, 'triangle', 0.65);
        break;
      case 'sfx_pact_miss':
        playPaperBrush(0, 0.15, 780, 0.4);
        playTone(310, 0.04, 0.18, 'sine', 0.4, 240);
        break;
      case 'sfx_evolve':
        playTone(392, 0, 0.18, 'sine', 0.65);
        playTone(493.88, 0.1, 0.2, 'sine', 0.7);
        playTone(587.33, 0.2, 0.22, 'triangle', 0.75);
        playTone(783.99, 0.3, 0.48, 'sine', 0.85);
        break;
      case 'sfx_berry_feed':
        playTone(480, 0, 0.07, 'triangle', 0.55, 620);
        playTone(660, 0.07, 0.1, 'sine', 0.55, 780);
        break;
      case 'sfx_battle_start':
        playTone(145, 0, 0.22, 'triangle', 0.85, 95);
        playTone(440, 0.12, 0.28, 'sine', 0.65);
        break;
      case 'sfx_battle_hit':
        playTone(260, 0, 0.09, 'triangle', 0.8, 120);
        break;
      case 'sfx_seal_unlock':
        playTone(180, 0, 0.09, 'triangle', 0.65, 110);
        playTone(440, 0.08, 0.24, 'sine', 0.7);
        playTone(659.25, 0.16, 0.3, 'sine', 0.75);
        playTone(880, 0.26, 0.5, 'triangle', 0.8);
        break;
    }
  }
}

export const soundEngine = new WordSoulSoundEngine();

export function useAudioPreferences(): AudioPreferences {
  return useSyncExternalStore(
    soundEngine.subscribe,
    soundEngine.getPreferences,
    () => DEFAULT_AUDIO_PREFERENCES,
  );
}
