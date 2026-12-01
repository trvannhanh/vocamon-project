import { afterEach, describe, expect, it, vi } from 'vitest';
import { authApi, endpoints } from './api';
import {
  consumeSessionHint,
  createLearningSession,
  fetchLearningSessionById,
  fetchLearningSessionPreview,
  setLearningSessionListeningMode,
  setLearningSessionSpeakingMode,
  submitSpeakingAnswer,
  swapPreviewVocabulary,
} from './learningSession';
import * as pronunciationAudio from './pronunciationAudio';

describe('learningSession preview & creation service', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('fetchLearningSessionPreview calls GET /learning-sessions/preview/:setId', async () => {
    const previewDto = {
      vocabularySetId: 12,
      hasActiveSession: false,
      canSwap: true,
      vocabularies: [{ id: 1, word: 'ephemeral', meaning: 'ngắn ngủi' }],
    };
    const getSpy = vi
      .spyOn(authApi, 'get')
      .mockResolvedValue({ data: previewDto } as never);

    const result = await fetchLearningSessionPreview(12);

    expect(getSpy).toHaveBeenCalledWith(endpoints.learningSessionPreview(12));
    expect(result).toEqual(previewDto);
  });

  it('swapPreviewVocabulary calls POST /learning-sessions/preview/:setId/swap with excludeVocabularyIds', async () => {
    const swapDto = {
      replacementVocabulary: { id: 6, word: 'lucid', meaning: 'minh bạch' },
      canSwap: true,
    };
    const postSpy = vi
      .spyOn(authApi, 'post')
      .mockResolvedValue({ data: swapDto } as never);

    const result = await swapPreviewVocabulary(12, [1, 2, 3, 4, 5]);

    expect(postSpy).toHaveBeenCalledWith(
      endpoints.learningSessionPreviewSwap(12),
      { excludeVocabularyIds: [1, 2, 3, 4, 5] },
    );
    expect(result).toEqual(swapDto);
  });

  it('createLearningSession calls legacy endpoint without body when vocabularyIds are omitted', async () => {
    const sessionDto = { id: 77, vocabularyIds: [1, 2], isCompleted: false };
    const postSpy = vi
      .spyOn(authApi, 'post')
      .mockResolvedValue({ data: sessionDto } as never);

    const result = await createLearningSession(12);

    expect(postSpy).toHaveBeenCalledWith(endpoints.learningSession(12));
    expect(result).toEqual(sessionDto);
  });

  it('createLearningSession calls POST /vocabulary-sets/:setId/learning-sessions when vocabularyIds are provided', async () => {
    const sessionDto = { id: 78, vocabularyIds: [1, 6, 3, 4, 5], isCompleted: false };
    const postSpy = vi
      .spyOn(authApi, 'post')
      .mockResolvedValue({ data: sessionDto } as never);

    const result = await createLearningSession(12, [1, 6, 3, 4, 5]);

    expect(postSpy).toHaveBeenCalledWith(endpoints.learningSession(12), {
      vocabularyIds: [1, 6, 3, 4, 5],
    });
    expect(result).toEqual(sessionDto);
  });

  it('setLearningSessionListeningMode calls PATCH /learning-sessions/:sessionId/listening-mode', async () => {
    const responseDto = {
      isListeningMuted: true,
      listeningMutedUntilUtc: '2026-11-25T09:30:00Z',
      questions: [],
    };
    const patchSpy = vi
      .spyOn(authApi, 'patch')
      .mockResolvedValue({ data: responseDto } as never);

    const result = await setLearningSessionListeningMode(88, true);

    expect(patchSpy).toHaveBeenCalledWith(endpoints.listeningMode(88), {
      isMuted: true,
    });
    expect(result).toEqual(responseDto);
  });

  it('fetchLearningSessionById calls GET /learning-sessions/:sessionId', async () => {
    const sessionDto = {
      id: 88,
      vocabularyIds: [1, 2],
      isCompleted: false,
      completedVocabularies: 1,
      totalVocabularies: 2,
      completedStageSteps: 5,
      totalStageSteps: 10,
      progressPercent: 50,
    };
    const getSpy = vi
      .spyOn(authApi, 'get')
      .mockResolvedValue({ data: sessionDto } as never);

    const result = await fetchLearningSessionById(88);

    expect(getSpy).toHaveBeenCalledWith(endpoints.learningSessionDetail(88));
    expect(result).toEqual(sessionDto);
  });

  it('setLearningSessionSpeakingMode calls PATCH /learning-sessions/:sessionId/speaking-mode', async () => {
    const responseDto = {
      isSpeakingMuted: true,
      speakingMutedUntilUtc: '2026-11-26T09:30:00Z',
      questions: [],
    };
    const patchSpy = vi
      .spyOn(authApi, 'patch')
      .mockResolvedValue({ data: responseDto } as never);

    const result = await setLearningSessionSpeakingMode(88, true);

    expect(patchSpy).toHaveBeenCalledWith(endpoints.speakingMode(88), {
      isMuted: true,
    });
    expect(result).toEqual(responseDto);
  });

  it('submitSpeakingAnswer normalizes WAV and posts FormData to /learning-sessions/:sessionId/speaking-answers', async () => {
    const wavBlob = new Blob([new Uint8Array(64)], { type: 'audio/wav' });
    vi.spyOn(pronunciationAudio, 'normalizePronunciationAudio').mockResolvedValue({
      audio: wavBlob,
      durationMs: 900,
    });
    const responseDto = {
      isCorrect: true,
      correctAnswer: 'ephemeral',
      attemptNumber: 1,
      newStageIndex: 6,
      isVocabularyCompleted: true,
      pronunciationScore: 88,
      petEffectBoundaryPolicyVersion: '1',
      appliedPetEffects: [],
    };
    const postSpy = vi
      .spyOn(authApi, 'post')
      .mockResolvedValue({ data: responseDto } as never);

    const result = await submitSpeakingAnswer(88, {
      submissionId: '11111111-1111-1111-1111-111111111111',
      vocabularyId: 10,
      audio: new Blob([new Uint8Array(16)], { type: 'audio/webm' }),
      responseTimeSeconds: 2.5,
      hintCount: 0,
    });

    expect(postSpy).toHaveBeenCalledWith(
      endpoints.speakingAnswer(88),
      expect.any(FormData),
    );
    const postedForm = postSpy.mock.calls[0][1] as FormData;
    expect(postedForm.get('vocabularyId')).toBe('10');
    expect(postedForm.get('submissionId')).toBe('11111111-1111-1111-1111-111111111111');
    expect(postedForm.get('targetAccent')).toBe('en-US');
    expect(result).toEqual(responseDto);
  });

  it('consumeSessionHint posts to /learning-sessions/:sessionId/hints/consume', async () => {
    const responseDto = {
      usedPetShield: true,
      petHintShieldConsumed: true,
      remainingHintBalance: 0,
      message: 'Used free companion hint shield.',
    };
    const postSpy = vi
      .spyOn(authApi, 'post')
      .mockResolvedValue({ data: responseDto } as never);

    const result = await consumeSessionHint(88);

    expect(postSpy).toHaveBeenCalledWith(endpoints.sessionConsumeHint(88));
    expect(result).toEqual(responseDto);
  });
});
