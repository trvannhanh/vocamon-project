import { useEffect, useRef, useState, useCallback } from 'react';
import { useParams, useNavigate, useSearchParams } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { usePvpBattle } from './hooks/usePvpBattle';
import { useAuth } from '../../hooks/Auth/useAuth';
import type { PetStateDto } from './types';
import battleBg from '../../assets/battle-background.png';

import {
    Nameplate,
    PokemonSprite,
    TrainerSprite,
    PartyBalls,
    ScoreTimer,
    RoundResultOverlay,
    BattleIntroOverlay,
    FillInBlankInput,
} from './components';
import type { SpriteState } from './components';
import { PixelAntennaIcon } from '../../shared/components/pixel-icons/PixelIcons';

export default function PvpBattleArena() {
    const { t } = useTranslation('pvp');
    const { sessionId: sessionIdStr } = useParams<{ sessionId: string }>();
    const [searchParams] = useSearchParams();
    const roomCode = searchParams.get('code') || '';
    const navigate = useNavigate();
    const sessionId = Number(sessionIdStr);

    const { state, submitAnswer } = usePvpBattle(sessionId);
    const { user } = useAuth();
    
    const [showOverlay, setShowOverlay] = useState(false);
    const [showIntro, setShowIntro] = useState(true);
    const [p1SpriteState, setP1SpriteState] = useState<SpriteState>('idle');
    const [p2SpriteState, setP2SpriteState] = useState<SpriteState>('idle');
    const [trainerHidden, setTrainerHidden] = useState(false);
    const questionStartRef = useRef(Date.now());

    // Hide trainer after intro, trigger pokemon enter
    const handleIntroDone = useCallback(() => {
        setShowIntro(false);
        setTrainerHidden(true);
        setP1SpriteState('enter');
        setP2SpriteState('enter');
        setTimeout(() => {
            setP1SpriteState('idle');
            setP2SpriteState('idle');
        }, 600);
    }, []);

    // Round result → attack animations
    useEffect(() => {
        if (state.phase !== 'roundResult' || !state.lastRoundResult) return;
        const r = state.lastRoundResult;
        if (r.damagedPlayer === 2) {
            setP1SpriteState('attack');
            setTimeout(() => { setP2SpriteState('hit'); }, 300);
            setTimeout(() => { setP1SpriteState('idle'); setP2SpriteState('idle'); }, 700);
        } else if (r.damagedPlayer === 1) {
            setP2SpriteState('attack');
            setTimeout(() => { setP1SpriteState('hit'); }, 300);
            setTimeout(() => { setP1SpriteState('idle'); setP2SpriteState('idle'); }, 700);
        }
        setShowOverlay(true);
    }, [state.phase, state.lastRoundResult]);

    // Navigate to result
    useEffect(() => {
        if ((state.phase === 'ended' || state.phase === 'opponentLeft') && state.battleResult) {
            navigate(`/pvp/arena/${sessionId}/result`, {
                state: { result: state.battleResult }
            });
        }
    }, [state.phase, state.battleResult, navigate, sessionId]);

    // Track question start time
    useEffect(() => {
        if (state.phase === 'battle') questionStartRef.current = Date.now();
    }, [state.currentQuestion, state.phase]);

    const handleTimeup = (ms: number) => submitAnswer('', ms);
    const handleChoice = (choice: string) =>
        submitAnswer(choice, Date.now() - questionStartRef.current);

    const activePet = (pets: PetStateDto[]) =>
        pets.find(p => !p.isFainted) ?? pets[0];

    // ── Connecting / Interstitial states ────────────────────────────────────────

    if (state.phase === 'connecting') {
        return (
            <div className="h-[100dvh] w-full desk-bg overflow-hidden flex items-center justify-center p-4">
                <div className="double-ink px-8 py-7 text-center max-w-sm w-full">
                    <div className="flex justify-center mb-4">
                        <PixelAntennaIcon size={36} className="animate-pulse" style={{ color: 'var(--ws-soul)' }} />
                    </div>
                    <p className="font-pixel text-xs animate-pulse" style={{ color: 'var(--ws-ink)' }}>
                        {t('arena.connecting')}
                    </p>
                </div>
            </div>
        );
    }

    if (state.phase === 'error') {
        return (
            <div className="h-[100dvh] w-full desk-bg overflow-hidden flex items-center justify-center p-4">
                <div className="double-ink p-7 text-center max-w-sm w-full">
                    <p className="font-noto font-semibold text-sm mb-5" style={{ color: 'var(--ws-crimson)' }}>
                        {state.errorMsg}
                    </p>
                    <button
                        onClick={() => navigate('/pvp')}
                        className="desk-tool font-pixel text-xs font-bold px-4 py-2 cursor-pointer"
                    >
                        {t('arena.back_to_lobby')}
                    </button>
                </div>
            </div>
        );
    }
    
    if (state.phase === 'waiting' && state.totalRounds === 0) {
        return (
            <div className="h-[100dvh] w-full desk-bg overflow-hidden flex flex-col items-center justify-center p-4">
                <div className="double-ink p-7 sm:p-9 max-w-md w-full text-center space-y-6">
                    <h1 className="font-pixel text-lg sm:text-xl" style={{ color: 'var(--ws-soul)' }}>
                        {t('arena.waiting_title')}
                    </h1>
                    
                    {roomCode && (
                        <div className="ledger-box border-2 p-6" style={{ borderColor: 'var(--ws-soul)' }}>
                            <p className="font-pixel text-xs mb-3 uppercase tracking-wider" style={{ color: 'var(--ws-ink-muted)' }}>
                                {t('arena.room_code_label')}
                            </p>
                            <p className="font-pixel text-3xl sm:text-4xl tracking-[0.2em] mb-2" style={{ color: 'var(--ws-brass)' }}>
                                {roomCode}
                            </p>
                            <p className="font-noto text-xs mt-3" style={{ color: 'var(--ws-ink-muted)' }}>
                                {t('arena.room_code_hint')}
                            </p>
                        </div>
                    )}
                    
                    <div className="flex gap-2 items-center justify-center font-pixel text-xs animate-pulse" style={{ color: 'var(--ws-ink-muted)' }}>
                        <div className="w-2 h-2" style={{ backgroundColor: 'var(--ws-soul)' }} />
                        <span>{state.waitingMessage}</span>
                    </div>
                    
                    <button
                        onClick={() => navigate('/pvp')}
                        className="desk-tool px-5 py-2 font-pixel text-xs font-bold cursor-pointer"
                    >
                        {t('arena.cancel_leave')}
                    </button>
                </div>
            </div>
        );
    }

    const q = state.currentQuestion;
    const p1Active = state.p1Pets.length ? activePet(state.p1Pets) : null;
    const p2Active = state.p2Pets.length ? activePet(state.p2Pets) : null;

    // ── Main render ─────────────────────────────────────────────────────────────

    return (
        <div className="h-[100dvh] w-full desk-bg flex items-center justify-center p-2 sm:p-4 overflow-hidden">
            {/* Battle Intro */}
            {showIntro && state.phase !== 'waiting' && (
                <BattleIntroOverlay
                    p1Avatar={user?.avatarUrl}
                    p2Avatar={state.opponent?.avatarUrl}
                    p2Name={state.opponent?.name || t('arena.opponent_fallback')}
                    onDone={handleIntroDone}
                />
            )}

            <div className="double-ink relative w-full max-w-[1680px] h-full overflow-hidden flex flex-col">
                {/* ── BATTLEFIELD (Top Scenic Viewport) ─────────────────────────────── */}
                <div
                    className="relative flex-1 min-h-[240px] w-full overflow-hidden border-b-2"
                    style={{
                        backgroundImage: `url(${battleBg})`,
                        backgroundSize: 'cover',
                        backgroundPosition: 'center bottom',
                        backgroundRepeat: 'no-repeat',
                        filter: 'hue-rotate(-20deg) saturate(1.15)',
                        borderColor: 'var(--ws-border)',
                    }}
                >
                    {/* P2: Nameplate top-left + Sprite top-right */}
                    <div className="absolute top-3 left-3 sm:top-4 sm:left-5 z-10">
                        {p2Active && <Nameplate pet={p2Active} />}
                        <div className="mt-1.5 flex flex-col gap-1">
                            <PartyBalls pets={state.p2Pets} />
                            {state.opponent && (
                                <div className="bg-black/60 border border-white/25 px-2.5 py-0.5 mt-0.5 inline-block w-fit">
                                    <span className="font-pixel text-xs font-bold text-white">{state.opponent.name}</span>
                                </div>
                            )}
                        </div>
                    </div>

                    <div
                        className="absolute z-10 flex flex-col items-center"
                        style={{ right: '8%', top: '8%' }}
                    >
                        {!trainerHidden && (
                            <TrainerSprite avatarUrl={state.opponent?.avatarUrl} flipped hidden={trainerHidden} />
                        )}
                        {(trainerHidden && p2Active) && (
                            <PokemonSprite pet={p2Active} state={p2SpriteState} />
                        )}
                    </div>

                    {/* P1: Nameplate bottom-right + Sprite bottom-left */}
                    <div className="absolute bottom-3 right-3 sm:bottom-4 sm:right-5 z-10">
                        {p1Active && <Nameplate pet={p1Active} flipped />}
                        <div className="mt-1.5 flex flex-col items-end gap-1">
                            <PartyBalls pets={state.p1Pets} flipped />
                            <div className="bg-black/60 border border-white/25 px-2.5 py-0.5 mt-0.5 inline-block">
                                <span className="font-pixel text-xs text-white">{user?.username || t('arena.you_fallback')}</span>
                            </div>
                        </div>
                    </div>

                    <div
                        className="absolute z-10 flex flex-col items-center"
                        style={{ left: '8%', bottom: '6%' }}
                    >
                        {!trainerHidden && (
                            <TrainerSprite avatarUrl={user?.avatarUrl} hidden={trainerHidden} />
                        )}
                        {(trainerHidden && p1Active) && (
                            <PokemonSprite pet={p1Active} back state={p1SpriteState} />
                        )}
                    </div>
                </div>

                {/* ── BATTLE COMMAND DECK (Bottom Parchment Folio) ──────────────────── */}
                <div className="shrink-0 p-3 sm:p-4" style={{ backgroundColor: 'var(--ws-paper)' }}>
                    {/* Score/timer row */}
                    {q && (
                        <div className="flex items-center gap-3 sm:gap-4 mb-3">
                            <div className="flex-1">
                                <ScoreTimer
                                    key={q.roundIndex}
                                    timeLimitMs={q.timeLimitMs}
                                    onElapsed={handleTimeup}
                                    answered={state.answered || state.phase === 'waiting'}
                                />
                            </div>
                            <div
                                className={`shrink-0 px-2.5 py-1 border font-pixel text-xs font-bold ${(q.roundIndex ?? 0) >= 9 ? 'animate-pulse' : ''}`}
                                style={
                                    (q.roundIndex ?? 0) >= 9
                                        ? {
                                            borderColor: 'var(--ws-crimson)',
                                            backgroundColor: 'var(--ws-paper-alt)',
                                            color: 'var(--ws-crimson)',
                                        }
                                        : {
                                            borderColor: 'var(--ws-soul)',
                                            backgroundColor: 'var(--ws-soul-soft)',
                                            color: 'var(--ws-soul)',
                                        }
                                }
                            >
                                {(q.roundIndex ?? 0) >= 9 ? t('arena.final_round') : t('arena.round_num', { num: (q.roundIndex ?? 0) + 1 })}
                            </div>
                            <div className="shrink-0 flex items-center gap-1.5">
                                <span className="font-pixel text-sm" style={{ color: 'var(--ws-soul)' }}>
                                    {state.p1TotalScore}
                                </span>
                                <span className="font-pixel text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                                    vs
                                </span>
                                <span className="font-pixel text-xs" style={{ color: 'var(--ws-crimson)' }}>
                                    {state.p2TotalScore}
                                </span>
                            </div>
                        </div>
                    )}

                    {/* Waiting overlay inside UI panel */}
                    {state.phase === 'waiting' && state.totalRounds > 0 ? (
                        <div
                            className="ledger-box border-2 p-6 flex flex-col items-center justify-center text-center"
                            style={{ borderColor: 'var(--ws-soul)' }}
                        >
                            <p className="font-pixel text-xs font-bold mb-3 uppercase animate-pulse" style={{ color: 'var(--ws-soul)' }}>
                                {state.waitingMessage}
                            </p>
                            <div className="flex gap-2 justify-center">
                                <span className="w-2 h-2 animate-pulse" style={{ backgroundColor: 'var(--ws-soul)' }} />
                                <span className="w-2 h-2 animate-pulse" style={{ backgroundColor: 'var(--ws-soul)', animationDelay: '0.15s' }} />
                                <span className="w-2 h-2 animate-pulse" style={{ backgroundColor: 'var(--ws-soul)', animationDelay: '0.3s' }} />
                            </div>
                        </div>
                    ) : q ? (
                        <>
                            {/* Question box */}
                            <div
                                className="ledger-box border-2 p-3.5 sm:p-4 mb-3"
                                style={{ borderColor: 'var(--ws-border)' }}
                            >
                                {q.questionType === 'MultipleChoice' ? (
                                    <div className="text-center">
                                        <p
                                            className="font-pixel text-xs uppercase tracking-widest mb-1.5"
                                            style={{ color: 'var(--ws-ink-muted)' }}
                                        >
                                            {t('arena.prompt_mc')}
                                        </p>
                                        <p className="font-pixel text-lg sm:text-2xl mb-1" style={{ color: 'var(--ws-brass)' }}>
                                            {q.word}
                                        </p>
                                        {q.pronunciation && (
                                            <p className="font-mono text-xs" style={{ color: 'var(--ws-soul)' }}>
                                                /{q.pronunciation}/
                                            </p>
                                        )}
                                    </div>
                                ) : (
                                    <div>
                                        <p
                                            className="font-pixel text-xs uppercase tracking-widest mb-1.5"
                                            style={{ color: 'var(--ws-ink-muted)' }}
                                        >
                                            {t('arena.prompt_fib')}
                                        </p>
                                        <p
                                            className="font-noto font-medium text-sm sm:text-base text-center leading-relaxed"
                                            style={{ color: 'var(--ws-ink)' }}
                                        >
                                            {q.questionPrompt}
                                        </p>
                                    </div>
                                )}
                            </div>

                            {/* Answer options */}
                            {q?.questionType === 'MultipleChoice' && q.options && (
                                <div className="grid grid-cols-1 sm:grid-cols-2 gap-2 sm:gap-3">
                                    {q.options.map((opt, i) => {
                                        const letters = ['A', 'B', 'C', 'D'];
                                        return (
                                            <button
                                                key={i}
                                                onClick={() => !state.answered && handleChoice(opt)}
                                                disabled={state.answered}
                                                className={`relative p-3 border-2 text-left font-noto font-medium text-xs sm:text-sm transition-all duration-100 active:scale-95 cursor-pointer ${state.answered
                                                    ? 'opacity-45 cursor-not-allowed'
                                                    : 'hover:border-[var(--ws-soul)] hover:bg-[var(--ws-soul-soft)]'
                                                    }`}
                                                style={{
                                                    backgroundColor: state.answered ? 'var(--ws-paper-back)' : 'var(--ws-paper-alt)',
                                                    borderColor: state.answered ? 'var(--ws-border-soft)' : 'var(--ws-border)',
                                                    color: state.answered ? 'var(--ws-ink-muted)' : 'var(--ws-ink)',
                                                }}
                                            >
                                                <span
                                                    className="inline-block w-6 h-6 text-center mr-2 font-pixel text-xs leading-6 border"
                                                    style={{
                                                        backgroundColor: 'var(--ws-paper)',
                                                        borderColor: 'var(--ws-border-soft)',
                                                        color: state.answered ? 'var(--ws-ink-muted)' : 'var(--ws-brass)',
                                                    }}
                                                >
                                                    {letters[i]}
                                                </span>
                                                {opt}
                                            </button>
                                        );
                                    })}
                                </div>
                            )}

                            {q?.questionType === 'FillInBlank' && (
                                <FillInBlankInput
                                    disabled={state.answered}
                                    onSubmit={(ans, ms) => submitAnswer(ans, ms)}
                                />
                            )}
                        </>
                    ) : (
                        <div
                            className="ledger-box border-2 p-4 flex flex-col items-center justify-center min-h-[100px]"
                            style={{ borderColor: 'var(--ws-border-soft)' }}
                        >
                            <span className="font-pixel text-xs animate-pulse" style={{ color: 'var(--ws-soul)' }}>
                                {t('arena.preparing_next')}
                            </span>
                        </div>
                    )}
                </div>

                {/* Round overlay */}
                {showOverlay && state.lastRoundResult && (
                    <RoundResultOverlay
                        result={state.lastRoundResult}
                        onDone={() => setShowOverlay(false)}
                        opponentLabel={t('arena.opponent_upper')}
                    />
                )}
            </div>
        </div>
    );
}
