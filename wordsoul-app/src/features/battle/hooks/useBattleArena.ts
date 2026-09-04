import { useCallback, useEffect, useRef, useState } from 'react';
import { startPveMatch, submitPveAnswer } from '../services/pveBattle';
import type {
    BattleEndedDto,
    BattleStartedDto,
    OpponentInfoDto,
    PetStateDto,
    RoundQuestionDto,
    RoundResultDto,
} from '../types';

type Phase = 'connecting' | 'battle' | 'roundResult' | 'ended' | 'error';

interface BattleState {
    phase: Phase;
    sessionId: number;
    totalRounds: number;
    currentQuestion: RoundQuestionDto | null;
    lastRoundResult: RoundResultDto | null;
    p1Pets: PetStateDto[];
    p2Pets: PetStateDto[];
    p1TotalScore: number;
    p2TotalScore: number;
    battleResult: BattleEndedDto | null;
    errorMsg: string;
    answered: boolean;
    opponent: OpponentInfoDto | null;
}

const initialState = (sessionId: number): BattleState => ({
    phase: 'connecting',
    sessionId,
    totalRounds: 0,
    currentQuestion: null,
    lastRoundResult: null,
    p1Pets: [],
    p2Pets: [],
    p1TotalScore: 0,
    p2TotalScore: 0,
    battleResult: null,
    errorMsg: '',
    answered: false,
    opponent: null,
});

export function useBattleArena(sessionId: number) {
    const mountedRef = useRef(true);
    const transitionTimerRef = useRef<number | null>(null);
    const [state, setState] = useState<BattleState>(() => initialState(sessionId));

    useEffect(() => {
        mountedRef.current = true;

        startPveMatch(sessionId)
            .then((data: BattleStartedDto) => {
                if (!mountedRef.current) return;
                setState(s => ({
                    ...s,
                    phase: 'battle',
                    totalRounds: data.totalRounds,
                    currentQuestion: data.firstQuestion,
                    p1Pets: data.p1Pets,
                    p2Pets: data.p2Pets,
                    answered: false,
                    opponent: data.opponent,
                }));
            })
            .catch(error => {
                if (!mountedRef.current) return;
                setState(s => ({ ...s, phase: 'error', errorMsg: String(error) }));
            });

        return () => {
            mountedRef.current = false;
            if (transitionTimerRef.current !== null) window.clearTimeout(transitionTimerRef.current);
        };
    }, [sessionId]);

    const submitAnswer = useCallback(async (answer: string, elapsedMs: number) => {
        const question = state.currentQuestion;
        if (!question || state.answered) return;

        setState(s => ({ ...s, answered: true }));

        try {
            const result = await submitPveAnswer({
                battleSessionId: sessionId,
                roundIndex: question.roundIndex,
                vocabularyId: question.vocabularyId,
                answer,
                elapsedMs,
            });

            if (!mountedRef.current || !result.roundResult) return;

            setState(s => ({
                ...s,
                phase: 'roundResult',
                lastRoundResult: result.roundResult ?? null,
                p1Pets: result.roundResult?.p1Pets ?? s.p1Pets,
                p2Pets: result.roundResult?.p2Pets ?? s.p2Pets,
                p1TotalScore: result.roundResult?.p1TotalScore ?? s.p1TotalScore,
                p2TotalScore: result.roundResult?.p2TotalScore ?? s.p2TotalScore,
                answered: true,
            }));

            transitionTimerRef.current = window.setTimeout(() => {
                if (!mountedRef.current) return;
                if (result.battleEnded) {
                    setState(s => ({ ...s, phase: 'ended', battleResult: result.battleEnded ?? null }));
                } else if (result.nextQuestion) {
                    setState(s => ({
                        ...s,
                        phase: 'battle',
                        currentQuestion: result.nextQuestion ?? null,
                        lastRoundResult: null,
                        answered: false,
                    }));
                }
            }, 2500);
        } catch (error) {
            if (!mountedRef.current) return;
            setState(s => ({ ...s, phase: 'error', errorMsg: String(error) }));
        }
    }, [sessionId, state.currentQuestion, state.answered]);

    return { state, submitAnswer };
}
