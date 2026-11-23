import { useState, useEffect, useRef, useCallback } from 'react';
import { useNavigate, useLocation } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import rootI18n from '../../i18n';
import { connectMatchmakingHub, disconnectBattleHub } from './services/battleHub';
import { joinMatchmakingQueue, leaveMatchmakingQueue } from '../../services/pvp';
import { ACCESS_TOKEN_KEY, getToken } from '../../helpers/authHelpers';
import { AppendixPageFrame } from '../../shared/components/book-shell';
import { PixelSwordIcon, PixelCreatureIcon, PixelClockIcon } from '../../shared/components/pixel-icons/PixelIcons';

type MatchState = 'connecting' | 'searching' | 'found' | 'error' | 'timeout' | 'cancelled';

export default function PvpMatchmaking() {
    const { t } = useTranslation('pvp');
    const navigate = useNavigate();
    const location = useLocation();

    // Passed from PvpPetSelector
    const selectedPetIds: number[] = location.state?.selectedPetIds ?? [];

    const [matchState, setMatchState] = useState<MatchState>('connecting');
    const [elapsedSeconds, setElapsedSeconds] = useState(0);
    const [errorMsg, setErrorMsg] = useState('');

    const timerRef = useRef<ReturnType<typeof setInterval> | null>(null);
    const timeoutRef = useRef<ReturnType<typeof setTimeout> | null>(null);
    const queueIdRef = useRef('');
    const matchStateRef = useRef<MatchState>('connecting');

    // Keep ref in sync with state
    const setMatchStateSynced = useCallback((s: MatchState) => {
        matchStateRef.current = s;
        setMatchState(s);
    }, []);

    const stopTimers = useCallback(() => {
        if (timerRef.current) clearInterval(timerRef.current);
        if (timeoutRef.current) clearTimeout(timeoutRef.current);
    }, []);

    const handleCancel = useCallback(async () => {
        stopTimers();
        setMatchStateSynced('cancelled');
        if (queueIdRef.current) {
            try { await leaveMatchmakingQueue(queueIdRef.current); } catch { /* ok */ }
        }
        disconnectBattleHub();
        navigate('/pvp');
    }, [navigate, stopTimers, setMatchStateSynced]);

    useEffect(() => {
        if (selectedPetIds.length !== 3) {
            navigate('/pvp');
            return;
        }

        let mounted = true;
        const token = getToken(ACCESS_TOKEN_KEY) ?? '';

        const start = async () => {
            try {
                // 1) Connect to BattleHub
                const { connectionId } = await connectMatchmakingHub(
                    token,
                    (data) => {
                        // MatchFound — navigate to arena
                        if (!mounted) return;
                        stopTimers();
                        setMatchStateSynced('found');
                        setTimeout(() => navigate(`/pvp/arena/${data.sessionId}`), 1200);
                    },
                    (data) => {
                        if (!mounted) return;
                        stopTimers();
                        setMatchStateSynced('error');
                        setErrorMsg(data.error);
                        disconnectBattleHub();
                    },
                    () => {
                        if (!mounted) return;
                        const cur = matchStateRef.current;
                        if (cur !== 'found' && cur !== 'cancelled') {
                            setMatchStateSynced('error');
                            setErrorMsg(rootI18n.t('pvp:matchmaking.connection_lost'));
                        }
                    }
                );

                if (!mounted) return;

                // 2) Join matchmaking queue
                const result = await joinMatchmakingQueue(selectedPetIds, connectionId);
                if (!mounted) return;

                queueIdRef.current = result.queueId;
                setMatchStateSynced('searching');

                // 3) Start elapsed timer
                timerRef.current = setInterval(() => {
                    setElapsedSeconds(s => s + 1);
                }, 1000);

                // 4) 60s timeout
                timeoutRef.current = setTimeout(() => {
                    if (!mounted) return;
                    stopTimers();
                    setMatchStateSynced('timeout');
                    leaveMatchmakingQueue(queueIdRef.current).catch(() => {});
                    disconnectBattleHub();
                }, 60_000);

            } catch (err: unknown) {
                if (!mounted) return;
                const msg = err instanceof Error ? err.message : rootI18n.t('pvp:matchmaking.connect_failed');
                setMatchStateSynced('error');
                setErrorMsg(msg);
            }
        };

        start();

        return () => {
            mounted = false;
            stopTimers();
        };
    // eslint-disable-next-line react-hooks/exhaustive-deps
    }, []);

    const formatTime = (s: number) =>
        `${String(Math.floor(s / 60)).padStart(2, '0')}:${String(s % 60).padStart(2, '0')}`;

    // ── Searching UI ──────────────────────────────────────────────────────────
    if (matchState === 'searching') {
        return (
            <AppendixPageFrame title={t('matchmaking.title')} subtitle={t('matchmaking.subtitle')} backPath="/pvp">
                <div className="max-w-md mx-auto py-8 flex flex-col items-center gap-6 font-noto">
                    {/* Animated radar rings */}
                    <div className="relative w-36 h-36 flex items-center justify-center">
                        {[0, 1, 2].map(i => (
                            <div
                                key={i}
                                className="absolute rounded-full border-2 opacity-35 animate-ping"
                                style={{
                                    borderColor: 'var(--ws-soul)',
                                    width: `${72 + i * 32}px`,
                                    height: `${72 + i * 32}px`,
                                    animationDelay: `${i * 0.5}s`,
                                    animationDuration: '2s',
                                }}
                            />
                        ))}
                        <div
                            className="w-16 h-16 rounded-full border-2 flex items-center justify-center text-3xl"
                            style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-soul)' }}
                        >
                            <PixelSwordIcon size={30} className="text-[var(--ws-soul)]" />
                        </div>
                    </div>

                    <div className="text-center">
                        <h2 className="font-display-serif text-xl font-bold mb-1" style={{ color: 'var(--ws-ink)' }}>
                            {t('matchmaking.searching_title')}
                        </h2>
                        <p className="text-xs animate-pulse" style={{ color: 'var(--ws-ink-muted)' }}>
                            {t('matchmaking.searching_desc')}
                        </p>
                    </div>

                    <div className="font-pixel text-3xl font-bold tabular-nums" style={{ color: 'var(--ws-soul)' }}>
                        {formatTime(elapsedSeconds)}
                    </div>

                    <div className="ledger-box px-6 py-3 text-center w-full" style={{ background: 'var(--ws-paper-alt)' }}>
                        <p className="font-pixel text-xs uppercase mb-1" style={{ color: 'var(--ws-ink-muted)' }}>
                            {t('matchmaking.elo_range')}
                        </p>
                        <p className="font-pixel text-base font-bold" style={{ color: 'var(--ws-amber)' }}>
                            ±{200 + Math.floor(elapsedSeconds / 10) * 50}
                        </p>
                        {elapsedSeconds >= 10 && (
                            <p className="text-xs mt-1" style={{ color: 'var(--ws-ink-muted)' }}>
                                {t('matchmaking.elo_expand_note')}
                            </p>
                        )}
                    </div>

                    {/* Team seal preview */}
                    <div className="flex gap-3">
                        {selectedPetIds.map((_, i) => (
                            <div
                                key={i}
                                className="w-10 h-10 border-2 flex items-center justify-center text-base"
                                style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-soul)' }}
                            >
                                <PixelCreatureIcon size={18} className="text-[var(--ws-soul)]" />
                            </div>
                        ))}
                    </div>

                    <button
                        type="button"
                        onClick={handleCancel}
                        className="px-6 py-2.5 border font-pixel text-xs transition-colors"
                        style={{
                            background: 'var(--ws-paper-alt)',
                            borderColor: 'var(--ws-crimson)',
                            color: 'var(--ws-crimson)',
                        }}
                    >
                        {t('matchmaking.cancel_btn')}
                    </button>
                </div>
            </AppendixPageFrame>
        );
    }

    // ── Match Found ───────────────────────────────────────────────────────────
    if (matchState === 'found') {
        return (
            <AppendixPageFrame title={t('matchmaking.title')} backPath="/pvp">
                <div className="max-w-md mx-auto py-16 flex flex-col items-center gap-4 text-center font-noto">
                    <div className="flex justify-center mb-1">
                        <PixelSwordIcon size={48} className="text-[var(--ws-emerald)] animate-pulse" />
                    </div>
                    <h2 className="font-display-serif text-2xl font-bold" style={{ color: 'var(--ws-emerald)' }}>
                        {t('matchmaking.found_title')}
                    </h2>
                    <p className="font-pixel text-xs animate-pulse" style={{ color: 'var(--ws-ink-muted)' }}>
                        {t('matchmaking.found_desc')}
                    </p>
                </div>
            </AppendixPageFrame>
        );
    }

    // ── Connecting ────────────────────────────────────────────────────────────
    if (matchState === 'connecting') {
        return (
            <AppendixPageFrame title={t('matchmaking.title')} backPath="/pvp">
                <div className="max-w-md mx-auto py-16 flex flex-col items-center gap-4 font-noto">
                    <div
                        className="w-10 h-10 rounded-full border-4 border-t-transparent animate-spin"
                        style={{ borderColor: 'var(--ws-soul)', borderTopColor: 'transparent' }}
                    />
                    <p className="font-pixel text-xs animate-pulse" style={{ color: 'var(--ws-ink-muted)' }}>
                        {t('matchmaking.connecting_desc')}
                    </p>
                </div>
            </AppendixPageFrame>
        );
    }

    // ── Timeout ───────────────────────────────────────────────────────────────
    if (matchState === 'timeout') {
        return (
            <AppendixPageFrame title={t('matchmaking.timeout_frame_title')} backPath="/pvp">
                <div className="max-w-sm mx-auto py-10 flex flex-col items-center gap-5 text-center font-noto">
                    <div className="double-ink p-6 w-full space-y-3" style={{ background: 'var(--ws-paper-alt)' }}>
                        <div className="flex justify-center mb-1">
                            <PixelClockIcon size={40} className="text-[var(--ws-amber)]" />
                        </div>
                        <h2 className="font-display-serif text-lg font-bold" style={{ color: 'var(--ws-amber)' }}>
                            {t('matchmaking.timeout_title')}
                        </h2>
                        <p className="text-xs leading-relaxed" style={{ color: 'var(--ws-ink-muted)' }}>
                            {t('matchmaking.timeout_desc')}
                        </p>
                    </div>
                    <div className="flex flex-col gap-2.5 w-full">
                        <button
                            type="button"
                            onClick={() => navigate('/pvp/pets?mode=matchmaking', { state: { selectedPetIds } })}
                            className="w-full py-2.5 border font-pixel text-xs font-bold text-white"
                            style={{ background: 'var(--ws-soul)', borderColor: 'var(--ws-border)' }}
                        >
                            {t('matchmaking.retry_search')}
                        </button>
                        <button
                            type="button"
                            onClick={() => navigate('/pvp')}
                            className="w-full py-2.5 border font-pixel text-xs"
                            style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                        >
                            {t('matchmaking.back_to_lobby')}
                        </button>
                    </div>
                </div>
            </AppendixPageFrame>
        );
    }

    // ── Error ─────────────────────────────────────────────────────────────────
    return (
        <AppendixPageFrame title={t('matchmaking.error_frame_title')} backPath="/pvp">
            <div className="max-w-sm mx-auto py-10 flex flex-col items-center gap-5 text-center font-noto">
                <div className="double-ink p-6 w-full space-y-3" style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-crimson)' }}>
                    <h2 className="font-display-serif text-lg font-bold" style={{ color: 'var(--ws-crimson)' }}>
                        {t('matchmaking.error_title')}
                    </h2>
                    <p className="text-xs leading-relaxed" style={{ color: 'var(--ws-ink-muted)' }}>
                        {errorMsg || t('matchmaking.error_fallback')}
                    </p>
                </div>
                <div className="flex flex-col gap-2.5 w-full">
                    <button
                        type="button"
                        onClick={() => navigate('/pvp/pets?mode=matchmaking', { state: { selectedPetIds } })}
                        className="w-full py-2.5 border font-pixel text-xs font-bold text-white"
                        style={{ background: 'var(--ws-crimson)', borderColor: 'var(--ws-border)' }}
                    >
                        {t('matchmaking.retry_btn')}
                    </button>
                    <button
                        type="button"
                        onClick={() => navigate('/pvp')}
                        className="w-full py-2.5 border font-pixel text-xs"
                        style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                    >
                        {t('matchmaking.back_to_lobby')}
                    </button>
                </div>
            </div>
        </AppendixPageFrame>
    );
}
