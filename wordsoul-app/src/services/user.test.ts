import { afterEach, describe, expect, it, vi } from 'vitest';
import { authApi, endpoints } from './api';
import { getMyDueVocabularies, purchaseStreakFreeze } from './user';

describe('user service pre-deploy dashboard & streak freeze endpoints', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('getMyDueVocabularies calls GET /users/me/due-vocabularies with limit param', async () => {
    const sampleDue = [
      {
        vocabularyId: 101,
        word: 'lucid',
        meaning: 'ro rang',
        memoryState: 'Review',
        nextReviewDate: '2026-11-30T00:00:00Z',
        repetition: 3,
        retentionScore: 62,
        estimatedRetrievability: 0.72,
        daysOverdue: 1,
      },
    ];
    const getSpy = vi
      .spyOn(authApi, 'get')
      .mockResolvedValue({ data: sampleDue } as never);

    const result = await getMyDueVocabularies(5);

    expect(getSpy).toHaveBeenCalledWith(endpoints.myDueVocabularies, {
      params: { limit: 5 },
    });
    expect(result).toEqual(sampleDue);
  });

  it('purchaseStreakFreeze calls POST /users/me/streak-freeze/purchase', async () => {
    const dto = {
      streakFreezeCount: 1,
      maxStreakFreezes: 2,
      growthMaterialBalance: 15,
      costGrowthMaterial: 30,
    };
    const postSpy = vi
      .spyOn(authApi, 'post')
      .mockResolvedValue({ data: dto } as never);

    const result = await purchaseStreakFreeze();

    expect(postSpy).toHaveBeenCalledWith(endpoints.purchaseStreakFreeze);
    expect(result).toEqual(dto);
  });
});
