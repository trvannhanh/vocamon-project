import { useEffect, useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import type { BattleEndedDto } from './types';

export default function BattleArenaResult() {
    const { t } = useTranslation('gym');
    const navigate = useNavigate();
    const location = useLocation();

    // Result passed via navigate state
    const result: BattleEndedDto | undefined = location.state?.result;
    const [retrySeconds, setRetrySeconds] = useState(0);

    useEffect(() => {
        if (!result?.retryAvailableAtUtc) {
            setRetrySeconds(0);
            return;
        }

        const update = () => setRetrySeconds(Math.max(
            0,
            Math.ceil((new Date(result.retryAvailableAtUtc!).getTime() - Date.now()) / 1000),
        ));
        update();
        const timer = window.setInterval(update, 250);
        return () => window.clearInterval(timer);
    }, [result?.retryAvailableAtUtc]);

    if (!result) {
        return (
            <div className="min-h-screen desk-bg flex items-center justify-center p-4 font-pixel">
                <div className="double-ink rounded-lg p-7 text-center max-w-sm w-full space-y-4">
                    <p style={{ color: 'var(--ws-ink)' }}>{t('result.arena_no_result')}</p>
                    <button
                        onClick={() => navigate('/gym')}
                        className="desk-tool px-4 py-2 rounded font-pixel text-xs font-bold cursor-pointer"
                    >
                        {t('result.back_to_gym')}
                    </button>
                </div>
            </div>
        );
    }

    const {
        p1Won,
        p1TotalScore,
        p2TotalScore,
        p1CorrectCount,
        totalRounds,
        xpEarned,
        badgeEarned,
        badgeName,
        badgeImageUrl,
        isFirstClear,
        firstClearEventId,
        highScore,
        bestStarRating,
        totalClearsCount,
        unlockedRooms = [],
    } = result;

    const accentColor = p1Won ? 'var(--ws-emerald)' : 'var(--ws-crimson)';

    return (
        <div className="min-h-screen desk-bg flex flex-col items-center justify-center py-8 px-4">
            <div className="double-ink w-full max-w-md rounded-lg p-7 sm:p-8 text-center">
                {/* Title */}
                <h1 className="font-press text-2xl sm:text-3xl mb-2" style={{ color: accentColor }}>
                    {p1Won ? t('result.victory') : t('result.failed_short')}
                </h1>
                <p className="font-noto text-sm mb-7" style={{ color: 'var(--ws-ink-muted)' }}>
                    {p1Won
                        ? t('result.arena_win_desc')
                        : t('result.arena_loss_desc')}
                </p>

                {/* Score vs Score */}
                <div className="ledger-box rounded p-4 flex items-center justify-center gap-6 mb-6">
                    <div className="text-right">
                        <div className="font-pixel text-xs mb-1" style={{ color: 'var(--ws-soul)' }}>{t('common.you')}</div>
                        <div className="font-press text-xl" style={{ color: 'var(--ws-soul)' }}>{p1TotalScore}</div>
                    </div>
                    <div className="font-pixel text-base" style={{ color: 'var(--ws-ink-muted)' }}>VS</div>
                    <div className="text-left">
                        <div className="font-pixel text-xs mb-1" style={{ color: 'var(--ws-crimson)' }}>{t('common.gym_side')}</div>
                        <div className="font-press text-xl" style={{ color: 'var(--ws-crimson)' }}>{p2TotalScore}</div>
                    </div>
                </div>

                {/* Stats */}
                <div className="grid grid-cols-2 gap-3 mb-6">
                    <div className="ledger-box rounded p-3">
                        <p className="font-pixel text-xs mb-1" style={{ color: 'var(--ws-ink-muted)' }}>{t('result.accuracy')}</p>
                        <p className="font-press text-sm" style={{ color: 'var(--ws-ink)' }}>
                            {totalRounds > 0 ? Math.round((p1CorrectCount / totalRounds) * 100) : 0}%
                        </p>
                    </div>
                    <div className="ledger-box rounded p-3">
                        <p className="font-pixel text-xs mb-1" style={{ color: 'var(--ws-ink-muted)' }}>{t('result.correct_answers')}</p>
                        <p className="font-press text-sm" style={{ color: 'var(--ws-ink)' }}>
                            {p1CorrectCount}/{totalRounds}
                        </p>
                    </div>
                </div>

                {p1Won && bestStarRating && (
                    <div className="ledger-box mb-5 rounded border p-4" style={{ borderColor: 'var(--ws-brass)' }}>
                        <div className="mb-2 text-2xl tracking-widest" style={{ color: 'var(--ws-brass)' }} aria-label={t('result.star_aria', { stars: bestStarRating })}>
                            {'★'.repeat(bestStarRating)}{'☆'.repeat(3 - bestStarRating)}
                        </div>
                        <p className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-brass)' }}>
                            {t('result.record_summary', { score: highScore ?? 0, clears: totalClearsCount ?? 1 })}
                        </p>
                        {isFirstClear && (
                            <p className="mt-2 font-noto text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                                {t('result.first_clear_note')}
                                {firstClearEventId && <span className="block mt-1">{t('result.event_label', { id: firstClearEventId })}</span>}
                            </p>
                        )}
                    </div>
                )}

                {unlockedRooms.length > 0 && (
                    <div className="ledger-box mb-5 rounded border p-4 text-left" style={{ borderColor: 'var(--ws-emerald)' }}>
                        <p className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-emerald)' }}>
                            {t('result.unlocked_rooms')}
                        </p>
                        {unlockedRooms.map(room => (
                            <p key={room.eventId} className="mt-1.5 font-noto text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                                {t('result.unlocked_room_item', { roomId: room.roomId, eventId: room.eventId })}
                            </p>
                        ))}
                    </div>
                )}

                {/* Rewards */}
                {(xpEarned > 0 || badgeEarned) && (
                    <div className="ledger-box mb-6 p-4 rounded border text-left" style={{ borderColor: 'var(--ws-brass)' }}>
                        <h3 className="font-pixel text-xs font-bold uppercase tracking-wider mb-2" style={{ color: 'var(--ws-brass)' }}>
                            {t('result.rewards_title')}
                        </h3>
                        {xpEarned > 0 && (
                            <div className="font-press text-sm" style={{ color: 'var(--ws-brass)' }}>
                                +{xpEarned} XP
                            </div>
                        )}
                        {badgeEarned && (
                            <div className="flex items-center gap-3 mt-3">
                                {badgeImageUrl ? (
                                    <img src={badgeImageUrl} alt={t('result.badge_alt')} className="w-10 h-10 pixel-art" />
                                ) : (
                                    <div
                                        className="w-10 h-10 rounded-full border flex items-center justify-center text-lg"
                                        style={{ backgroundColor: 'var(--ws-paper)', borderColor: 'var(--ws-brass)' }}
                                    >
                                        🏅
                                    </div>
                                )}
                                <div>
                                    <div className="font-pixel text-xs" style={{ color: 'var(--ws-ink-muted)' }}>{t('result.badge_achieved')}</div>
                                    <div className="font-noto font-bold text-base" style={{ color: 'var(--ws-brass)' }}>{badgeName}</div>
                                </div>
                            </div>
                        )}
                    </div>
                )}

                {/* Actions */}
                <div className="flex flex-col gap-3">
                    <button
                        onClick={() => navigate('/gym')}
                        className="w-full py-3.5 rounded border-2 font-press text-xs transition-opacity hover:opacity-90 cursor-pointer"
                        style={
                            p1Won
                                ? {
                                    backgroundColor: 'var(--ws-amber)',
                                    borderColor: 'var(--ws-border)',
                                    color: 'var(--ws-amber-ink)',
                                }
                                : {
                                    backgroundColor: 'var(--ws-paper-alt)',
                                    borderColor: 'var(--ws-border)',
                                    color: 'var(--ws-ink)',
                                }
                        }
                    >
                        {t('result.continue_btn')}
                    </button>
                    {!p1Won && (
                        <button
                            onClick={() => navigate('/gym')}
                            disabled={retrySeconds > 0}
                            className="desk-tool w-full py-3 rounded font-pixel text-xs font-bold disabled:cursor-not-allowed disabled:opacity-50 cursor-pointer"
                        >
                            {retrySeconds > 0 ? t('result.retry_countdown', { seconds: retrySeconds }) : t('result.retry_team_btn')}
                        </button>
                    )}
                </div>
            </div>
        </div>
    );
}
