import { afterEach, describe, expect, it, vi } from 'vitest';
import { authApi, endpoints } from './api';
import { resolvePetDuplicateClaim } from './pet';

describe('pet service duplicate resolution', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('resolvePetDuplicateClaim calls POST /pets/duplicate-claims/:claimId/resolve with idempotency key', async () => {
    const resolutionDto = {
      claimId: 'claim-123',
      resolutionOperationId: 'op-456',
      action: 'STAR_PROGRESS',
      unitCode: 'PET_STAR_PROGRESS',
      amount: 3,
      beforeValue: 1,
      afterValue: 4,
      starLevelBefore: 1,
      starLevelAfter: 2,
      policyVersion: 'v1',
      resolvedAtUtc: '2026-11-26T10:00:00Z',
    };
    const postSpy = vi
      .spyOn(authApi, 'post')
      .mockResolvedValue({ data: resolutionDto } as never);

    const result = await resolvePetDuplicateClaim('claim-123', 'STAR_PROGRESS', 'op-456');

    expect(postSpy).toHaveBeenCalledWith(
      endpoints.petDuplicateClaimResolve('claim-123'),
      { resolutionOperationId: 'op-456', action: 'STAR_PROGRESS' },
    );
    expect(result).toEqual(resolutionDto);
  });
});
