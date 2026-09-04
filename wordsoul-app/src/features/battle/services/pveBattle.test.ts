import { beforeEach, describe, expect, it, vi } from 'vitest';

const api = vi.hoisted(() => ({ post: vi.fn() }));
vi.mock('../../../services/api', () => ({ authApi: api }));

import { startPveMatch, submitPveAnswer } from './pveBattle';

describe('PvE REST transport boundary', () => {
    beforeEach(() => vi.clearAllMocks());

    it('starts a PvE match without opening a realtime connection', async () => {
        api.post.mockResolvedValue({ data: { battleSessionId: 42 } });

        await startPveMatch(42);

        expect(api.post).toHaveBeenCalledWith('/arena/42/start');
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

        expect(api.post).toHaveBeenCalledWith('/arena/answer', payload);
        expect(result).toBe(serverResult);
    });
});
