import { describe, expect, it, vi } from 'vitest';
import { ModelAudioPlayback } from './modelAudioPlayback';

const fixture = () => {
  const audio = { playbackRate: 1, preservesPitch: false, webkitPreservesPitch: false,
    currentTime: 0, play: vi.fn().mockResolvedValue(undefined), pause: vi.fn() };
  let now = 10;
  const dependencies = {
    fetchAudio: vi.fn().mockResolvedValue(new Response(new Blob(['OggS-audio'], { type: 'audio/ogg' }), { status: 200 })),
    createObjectUrl: vi.fn().mockReturnValue('blob:model-audio'),
    revokeObjectUrl: vi.fn(),
    createAudio: vi.fn().mockReturnValue(audio),
    now: vi.fn(() => (now += 4)),
  };
  return { audio, dependencies };
};

describe('model audio playback', () => {
  it('preloads once and starts normal playback from the in-memory cache', async () => {
    const { audio, dependencies } = fixture();
    const player = new ModelAudioPlayback(dependencies);

    await player.preload('https://cdn.example/model.ogg');
    const result = await player.play('https://cdn.example/model.ogg', 1);

    expect(result).toEqual({ cacheHit: true, startLatencyMs: 4 });
    expect(dependencies.fetchAudio).toHaveBeenCalledTimes(1);
    expect(audio.playbackRate).toBe(1);
    expect(audio.preservesPitch).toBe(true);
  });

  it('uses 0.75x with pitch preservation and never refetches on replay', async () => {
    const { audio, dependencies } = fixture();
    const player = new ModelAudioPlayback(dependencies);

    const first = await player.play('https://cdn.example/model.wav', .75);
    const second = await player.play('https://cdn.example/model.wav', .75);

    expect(first.cacheHit).toBe(false);
    expect(second.cacheHit).toBe(true);
    expect(dependencies.fetchAudio).toHaveBeenCalledTimes(1);
    expect(audio.playbackRate).toBe(.75);
    expect(audio.preservesPitch).toBe(true);
    expect(audio.webkitPreservesPitch).toBe(true);
  });

  it('exposes a stable retryable error and evicts the rejected cache entry', async () => {
    const { dependencies } = fixture();
    dependencies.fetchAudio.mockRejectedValueOnce(new Error('offline'));
    const player = new ModelAudioPlayback(dependencies);

    await expect(player.play('https://cdn.example/model.ogg', 1)).rejects.toThrow('MODEL_AUDIO_LOAD_FAILED');
    await player.play('https://cdn.example/model.ogg', 1);

    expect(dependencies.fetchAudio).toHaveBeenCalledTimes(2);
  });

  it('stops playback and revokes cached object URLs on disposal', async () => {
    const { audio, dependencies } = fixture();
    const player = new ModelAudioPlayback(dependencies);
    await player.play('https://cdn.example/model.ogg', 1);

    player.dispose();
    await Promise.resolve();

    expect(audio.pause).toHaveBeenCalledOnce();
    expect(audio.currentTime).toBe(0);
    expect(dependencies.revokeObjectUrl).toHaveBeenCalledWith('blob:model-audio');
  });
});
