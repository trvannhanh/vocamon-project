import { authApi } from '../../../services/api';
import type { BattleStartedDto, MatchLifecycleDto, SubmitAnswerResultWrapper } from '../types';

export async function startPveMatch(sessionId: number): Promise<BattleStartedDto> {
    const response = await authApi.post<BattleStartedDto>(`/arena/battles/${sessionId}/start`);
    return response.data;
}

export async function submitPveAnswer(payload: {
    battleSessionId: number;
    roundIndex: number;
    vocabularyId: number;
    answer: string;
    elapsedMs: number;
}): Promise<SubmitAnswerResultWrapper> {
    const response = await authApi.post<SubmitAnswerResultWrapper>('/arena/battles/answers', payload);
    return response.data;
}

export async function pausePveMatch(sessionId: number): Promise<MatchLifecycleDto> {
    const response = await authApi.post<MatchLifecycleDto>(`/arena/battles/${sessionId}/pause`);
    return response.data;
}

export async function resumePveMatch(sessionId: number): Promise<MatchLifecycleDto> {
    const response = await authApi.post<MatchLifecycleDto>(`/arena/battles/${sessionId}/resume`);
    return response.data;
}
