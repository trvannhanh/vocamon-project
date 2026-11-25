import { afterEach, describe, expect, it, vi } from 'vitest';
import { authApi, endpoints } from './api';
import {
  createLearningSession,
  fetchLearningSessionById,
  fetchLearningSessionPreview,
  setLearningSessionListeningMode,
  swapPreviewVocabulary,
} from './learningSession';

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

  it('createLearningSession calls /custom endpoint when vocabularyIds are provided', async () => {
    const sessionDto = { id: 78, vocabularyIds: [1, 6, 3, 4, 5], isCompleted: false };
    const postSpy = vi
      .spyOn(authApi, 'post')
      .mockResolvedValue({ data: sessionDto } as never);

    const result = await createLearningSession(12, [1, 6, 3, 4, 5]);

    expect(postSpy).toHaveBeenCalledWith(endpoints.learningSessionCustom(12), {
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
});
