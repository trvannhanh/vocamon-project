import { beforeEach, describe, expect, it, vi } from 'vitest';

const api = vi.hoisted(() => ({ post: vi.fn() }));
vi.mock('../../../services/api', () => ({ authApi: api }));

import { pausePveMatch, resumePveMatch, startPveMatch, submitPveAnswer } from './pveBattle';

describe('PvE REST transport boundary', () => {
    beforeEach(() => vi.clearAllMocks());

    it('starts a PvE match without opening a realtime connection', async () => {
        api.post.mockResolvedValue({ data: { battleSessionId: 42 } });

        await startPveMatch(42);

        expect(api.post).toHaveBeenCalledWith('/arena/battles/42/start');
    });

    it('uses REST lifecycle endpoints for pause and resume', async () => {
        api.post.mockResolvedValue({ data: { battleSessionId: 42, lifecycleState: 'PAUSED' } });

        await pausePveMatch(42);
        await resumePveMatch(42);

        expect(api.post).toHaveBeenNthCalledWith(1, '/arena/battles/42/pause');
        expect(api.post).toHaveBeenNthCalledWith(2, '/arena/battles/42/resume');
    });

    it('submits a turn as one REST request and preserves server response', async () => {
        const payload = {
            battleSessionId: 42,
            roundIndex: 1,
            vocabularyId: 9,
            answer: 'answer',
            elapsedMs: 1250,
        };
        const serverResult = { roundResult: { roundIndex: 1 }, nextQuestion: { roundIndex: 2 } };
        api.post.mockResolvedValue({ data: serverResult });

        const result = await submitPveAnswer(payload);

        expect(api.post).toHaveBeenCalledWith('/arena/battles/answers', payload);
        expect(result).toBe(serverResult);
    });
});
