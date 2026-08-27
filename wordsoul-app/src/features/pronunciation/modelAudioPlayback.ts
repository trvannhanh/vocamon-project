export const MODEL_AUDIO_PLAYBACK_CONTRACT = 'M05-AUDIO-SAMPLE-PLAYBACK-1.1';
export type ModelPlaybackRate = 1 | 0.75;

export interface ModelPlaybackResult {
  cacheHit: boolean;
  startLatencyMs: number;
}

interface AudioElementLike {
  playbackRate: number;
  preservesPitch?: boolean;
  webkitPreservesPitch?: boolean;
  currentTime: number;
  play(): Promise<void>;
  pause(): void;
}

interface PlaybackDependencies {
  fetchAudio: (url: string) => Promise<Response>;
  createObjectUrl: (blob: Blob) => string;
  revokeObjectUrl: (url: string) => void;
  createAudio: (url: string) => AudioElementLike;
  now: () => number;
}

const browserDependencies = (): PlaybackDependencies => ({
  fetchAudio: url => fetch(url, { mode: 'cors', credentials: 'omit' }),
  createObjectUrl: blob => URL.createObjectURL(blob),
  revokeObjectUrl: url => URL.revokeObjectURL(url),
  createAudio: url => new Audio(url),
  now: () => performance.now(),
});

export class ModelAudioPlayback {
  private readonly cachedUrls = new Map<string, Promise<string>>();
  private activeAudio: AudioElementLike | null = null;
  private readonly dependencies: PlaybackDependencies;

  constructor(dependencies: PlaybackDependencies = browserDependencies()) {
    this.dependencies = dependencies;
  }

  preload(url: string): Promise<void> {
    return this.load(url).then(() => undefined);
  }

  async play(url: string, rate: ModelPlaybackRate): Promise<ModelPlaybackResult> {
    const cacheHit = this.cachedUrls.has(url);
    const startedAt = this.dependencies.now();
    const localUrl = await this.load(url);

    this.stop();
    const audio = this.dependencies.createAudio(localUrl);
    audio.playbackRate = rate;
    audio.preservesPitch = true;
    if ('webkitPreservesPitch' in audio) audio.webkitPreservesPitch = true;
    this.activeAudio = audio;
    await audio.play();

    return {
      cacheHit,
      startLatencyMs: Math.max(0, Math.round(this.dependencies.now() - startedAt)),
    };
  }

  stop(): void {
    if (!this.activeAudio) return;
    this.activeAudio.pause();
    this.activeAudio.currentTime = 0;
    this.activeAudio = null;
  }

  dispose(): void {
    this.stop();
    for (const cached of this.cachedUrls.values()) {
      void cached.then(url => this.dependencies.revokeObjectUrl(url)).catch(() => undefined);
    }
    this.cachedUrls.clear();
  }

  private load(url: string): Promise<string> {
    const existing = this.cachedUrls.get(url);
    if (existing) return existing;

    const pending = this.fetchAsObjectUrl(url).catch(error => {
      this.cachedUrls.delete(url);
      throw error;
    });
    this.cachedUrls.set(url, pending);
    return pending;
  }

  private async fetchAsObjectUrl(url: string): Promise<string> {
    try {
      const response = await this.dependencies.fetchAudio(url);
      if (!response.ok) throw new Error(`HTTP_${response.status}`);
      const blob = await response.blob();
      if (!blob.size) throw new Error('EMPTY_AUDIO');
      return this.dependencies.createObjectUrl(blob);
    } catch (error) {
      throw new Error('MODEL_AUDIO_LOAD_FAILED', { cause: error });
    }
  }
}
