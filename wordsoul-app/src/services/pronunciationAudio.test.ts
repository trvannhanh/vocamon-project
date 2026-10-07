import { describe, expect, it, vi } from 'vitest';
import { encodePronunciationWav, normalizePronunciationAudio } from './pronunciationAudio';

describe('pronunciation PCM transport', () => {
  it('encodes the exact mono PCM16 format and duration the server validates', () => {
    const samples = new Float32Array(16000);
    samples.set([-2, -0.5, 0, 0.5, 2]);
    const bytes = encodePronunciationWav(samples);
    const view = new DataView(bytes);
    expect(bytes.byteLength).toBe(32044);
    expect(view.getUint32(4, true)).toBe(32036);
    expect(view.getUint16(20, true)).toBe(1);
    expect(view.getUint16(22, true)).toBe(1);
    expect(view.getUint32(24, true)).toBe(16000);
    expect(view.getUint32(28, true)).toBe(32000);
    expect(view.getUint32(40, true)).toBe(32000);
    expect(Array.from({ length: 5 }, (_, i) => view.getInt16(44 + i * 2, true)))
      .toEqual([-32768, -16384, 0, 16384, 32767]);
  });

  it('rejects empty, nonfinite or overlong samples before encoding', () => {
    for (const samples of [new Float32Array(), new Float32Array([NaN]), new Float32Array(240001)])
      expect(() => encodePronunciationWav(samples)).toThrow('AUDIO_DURATION_INVALID');
  });

  it('decodes compressed capture, resamples, closes resources and reuses bytes on retry', async () => {
    const close = vi.fn().mockResolvedValue(undefined);
    const decode = vi.fn().mockResolvedValue({ length: 48000, duration: 1, numberOfChannels: 2 });
    const render = vi.fn().mockResolvedValue({ getChannelData: () => new Float32Array(16000) });
    vi.stubGlobal('AudioContext', class { decodeAudioData = decode; close = close; });
    vi.stubGlobal('OfflineAudioContext', class {
      destination = {};
      constructor(channels: number, length: number, rate: number) {
        expect([channels, length, rate]).toEqual([1, 16000, 16000]);
      }
      createBufferSource() { return { buffer: null, connect: vi.fn(), start: vi.fn() }; }
      startRendering = render;
    });
    try {
      const capture = new Blob(['synthetic capture'], { type: 'audio/webm' });
      const first = await normalizePronunciationAudio(capture);
      const replay = await normalizePronunciationAudio(capture);
      expect(first).toBe(replay);
      expect(first.audio.type).toBe('audio/wav');
      expect(first.audio.size).toBe(32044);
      expect(first.durationMs).toBe(1000);
      expect(decode).toHaveBeenCalledTimes(1);
      expect(close).toHaveBeenCalledTimes(1);
    } finally { vi.unstubAllGlobals(); }
  });
});
