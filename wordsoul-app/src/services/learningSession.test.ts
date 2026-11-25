import { afterEach, describe, expect, it, vi } from 'vitest';
import { authApi, endpoints } from './api';
import {
  createLearningSession,
  fetchLearningSessionPreview,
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
      existingSessionId: null,
      targetWordCount: 5,
      totalUnlearnedCount: 10,
      remainingSwapCandidates: 5,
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
      remainingSwapCandidates: 4,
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

  it('createLearningSession omits body when vocabularyIds are not provided', async () => {
    const sessionDto = { id: 77, vocabularyIds: [1, 2], isCompleted: false };
    const postSpy = vi
      .spyOn(authApi, 'post')
      .mockResolvedValue({ data: sessionDto } as never);

    const result = await createLearningSession(12);

    expect(postSpy).toHaveBeenCalledWith(endpoints.learningSession(12), undefined);
    expect(result).toEqual(sessionDto);
  });

  it('createLearningSession passes vocabularyIds body when customized from preview', async () => {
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
});
