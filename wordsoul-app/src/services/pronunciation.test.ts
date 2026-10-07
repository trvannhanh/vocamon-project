import { beforeEach, describe, expect, it, vi } from 'vitest';

const api = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn(), delete: vi.fn() }));
vi.mock('./api', () => ({ authApi: api, endpoints: {
  pronunciationWords: '/pronunciation-attempts/practice-vocabularies',
  pronunciationAssess: '/pronunciation-attempts',
  pronunciationModelPlayback: '/pronunciation-attempts/model-playbacks',
  pronunciationHistory: (id: number) => `/pronunciation-attempts/vocabularies/${id}`,
  pronunciationStats: '/pronunciation-attempts/stats',
  pronunciationTrend: '/pronunciation-attempts/stats/trend',
} }));
vi.mock('./pronunciationAudio', () => ({ normalizePronunciationAudio: async (audio: Blob) => {
  if (audio.size > 2 * 1024 * 1024) throw new Error('AUDIO_TOO_LARGE');
  return { audio: new Blob(['normalized PCM fixture'], { type: 'audio/wav' }), durationMs: 1000 };
} }));

import { analyzeAudioSamples, assessPronunciation, fetchPronunciationHistory, fetchPronunciationStats, fetchPronunciationTrend, fetchPronunciationWords, grantVoiceConsent, recordPronunciationModelPlayback, withdrawVoiceConsent } from './pronunciation';

describe('pronunciation transport boundary', () => {
  beforeEach(() => vi.clearAllMocks());

  it('keeps the attempt id and sends normalized WAV and sample duration', async () => {
    api.post.mockResolvedValue({ data: { status: 'Completed' } });
    const blob = new Blob(['OggS-fixture'], { type: 'audio/ogg;codecs=opus' });
    await assessPronunciation(blob, 12, '7cd27286-0958-4be9-90d7-77b337b87b49', 1500);
    const body = api.post.mock.calls[0][1] as FormData;
    expect(body.get('audioAttemptId')).toBe('7cd27286-0958-4be9-90d7-77b337b87b49');
    expect((body.get('audio') as File).name).toBe('recording.wav');
    expect((body.get('audio') as File).type).toBe('audio/wav');
    expect(body.get('durationMs')).toBe('1000');
    expect(body.get('targetAccent')).toBe('en-US');
    expect(body.get('word')).toBeNull();
  });

  it('sends the explicitly selected accent with the attempt', async () => {
    api.post.mockResolvedValue({ data: { status: 'Completed', targetAccent: 'en-GB' } });

    await assessPronunciation(new Blob(['RIFF-fixture'], { type: 'audio/wav' }), 12,
      crypto.randomUUID(), 1000, 'en-GB');

    const body = api.post.mock.calls[0][1] as FormData;
    expect(body.get('targetAccent')).toBe('en-GB');
  });

  it('rejects an oversized blob before network upload', async () => {
    await expect(assessPronunciation(new Blob([new Uint8Array(2 * 1024 * 1024 + 1)]), 1, crypto.randomUUID(), 1000))
      .rejects.toThrow('AUDIO_TOO_LARGE');
    expect(api.post).not.toHaveBeenCalled();
  });

  it('uses explicit grant and withdraw endpoints', async () => {
    api.post.mockResolvedValue({ data: { granted: true } }); api.delete.mockResolvedValue({ data: { granted: false } });
    await grantVoiceConsent(); await withdrawVoiceConsent();
    expect(api.post).toHaveBeenCalledWith('/pronunciation-attempts/consent');
    expect(api.delete).toHaveBeenCalledWith('/pronunciation-attempts/consent');
  });

  it('records model playback on a separate endpoint without creating an attempt', async () => {
    api.post.mockResolvedValue({ status: 202 });
    const event = { playbackEventId: crypto.randomUUID(), vocabularyId: 12,
      playbackRate: .75 as const, cacheHit: true, startLatencyMs: 7 };

    await recordPronunciationModelPlayback(event);

    expect(api.post).toHaveBeenCalledWith('/pronunciation-attempts/model-playbacks', event);
    expect(api.post).not.toHaveBeenCalledWith('/pronunciation-attempts', expect.anything());
  });

  it('sends explicit history pagination and result kind', async () => {
    api.get.mockResolvedValue({ data: { items: [], totalCount: 0 } });

    await fetchPronunciationHistory(12, 2, 5, 'TechnicalFailure');

    expect(api.get).toHaveBeenCalledWith('/pronunciation-attempts/vocabularies/12', {
      params: { page: 2, pageSize: 5, kind: 'TechnicalFailure' },
    });
  });

  it('sends bounded practice pagination and preserves the opaque cursor', async () => {
    api.get.mockResolvedValue({ data: { items: [], hasMore: false } });

    await fetchPronunciationWords(10, 'opaque-cursor');

    expect(api.get).toHaveBeenCalledWith('/pronunciation-attempts/practice-vocabularies', {
      params: { pageSize: 10, cursor: 'opaque-cursor' },
    });
  });

  it('fetches owner-scoped pronunciation statistics', async () => {
    api.get.mockResolvedValue({ data: { sampleState: 'NoData', selectedCohort: null, cohorts: [] } });

    await fetchPronunciationStats();

    expect(api.get).toHaveBeenCalledWith('/pronunciation-attempts/stats');
  });

  it('requests a bounded pronunciation trend window', async () => {
    api.get.mockResolvedValue({ data: { segments: [], boundaries: [] } });

    await fetchPronunciationTrend(60);

    expect(api.get).toHaveBeenCalledWith('/pronunciation-attempts/stats/trend', {
      params: { windowDays: 60 },
    });
  });

  it('rejects deterministic silent and clipped fixtures', () => {
    expect(() => analyzeAudioSamples(new Float32Array(1000))).toThrow('AUDIO_SILENT');
    expect(() => analyzeAudioSamples(Float32Array.from({ length: 1000 }, (_, i) => i < 20 ? 1 : .2)))
      .toThrow('AUDIO_CLIPPED');
  });
});
