import { useLocation, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import type { BattleEndedDto } from './types';

const TIER_LABEL_KEYS: Record<string, 'tiers.Bronze' | 'tiers.Silver' | 'tiers.Gold' | 'tiers.Platinum' | 'tiers.Diamond'> = {
    Bronze: 'tiers.Bronze',
    Silver: 'tiers.Silver',
    Gold: 'tiers.Gold',
    Platinum: 'tiers.Platinum',
    Diamond: 'tiers.Diamond',
};

export default function PvpBattleResult() {
    const { t } = useTranslation('pvp');
    const navigate = useNavigate();
    const location = useLocation();

    // Result passed via navigate state
    const result: BattleEndedDto | undefined = location.state?.result;

    if (!result) {
        return (
            <div className="min-h-screen desk-bg flex items-center justify-center p-4 font-pixel">
                <div className="double-ink rounded-lg p-7 text-center max-w-sm w-full space-y-4">
                    <p style={{ color: 'var(--ws-ink)' }}>{t('result.no_result')}</p>
                    <button
                        onClick={() => navigate('/pvp')}
                        className="desk-tool px-4 py-2 rounded font-pixel text-xs font-bold cursor-pointer"
                    >
                        {t('result.back_to_lobby')}
                    </button>
                </div>
            </div>
        );
    }

    const {
        p1Won,
        isDraw,
        p1TotalScore,
        p2TotalScore,
        p1CorrectCount,
        totalRounds,
        eloResult
    } = result;

    const accentColor = isDraw ? 'var(--ws-soul)' : p1Won ? 'var(--ws-emerald)' : 'var(--ws-crimson)';

    return (
        <div className="min-h-screen desk-bg flex flex-col items-center justify-center py-8 px-4">
            <div className="double-ink w-full max-w-md rounded-lg p-7 sm:p-8 text-center">
                {/* Title */}
                <h1 className="font-press text-2xl sm:text-3xl mb-2" style={{ color: accentColor }}>
                    {isDraw ? t('result.draw') : p1Won ? t('result.victory') : t('result.defeat')}
                </h1>
                <p className="font-noto text-sm mb-6" style={{ color: 'var(--ws-ink-muted)' }}>
                    {isDraw
                        ? t('result.draw_desc')
                        : p1Won
                            ? t('result.win_desc')
                            : t('result.loss_desc')}
                </p>

                {/* ELO Rating Changes card */}
                {eloResult && (
                    <div className="ledger-box mb-6 p-4 rounded border flex justify-around items-center">
                        <div className="text-center">
                            <p className="font-pixel text-xs mb-1" style={{ color: 'var(--ws-ink-muted)' }}>{t('result.elo_label')}</p>
                            <p className="font-press text-lg" style={{ color: 'var(--ws-brass)' }}>{eloResult.newRating}</p>
                            <p
                                className="font-pixel text-sm font-bold mt-1"
                                style={{ color: eloResult.ratingChange >= 0 ? 'var(--ws-emerald)' : 'var(--ws-crimson)' }}
                            >
                                {eloResult.ratingChange >= 0 ? '+' : ''}{eloResult.ratingChange}
                            </p>
                        </div>

                        <div className="w-px h-12" style={{ backgroundColor: 'var(--ws-border-soft)' }} />

                        <div className="text-center">
                            <p className="font-pixel text-xs mb-1" style={{ color: 'var(--ws-ink-muted)' }}>{t('result.tier_label')}</p>
                            <p
                                className="font-press text-sm px-2.5 py-1 rounded border inline-block"
                                style={{
                                    backgroundColor: 'var(--ws-paper)',
                                    borderColor: 'var(--ws-border)',
                                    color: 'var(--ws-ink)',
                                }}
                            >
                                {TIER_LABEL_KEYS[eloResult.newTier] ? t(TIER_LABEL_KEYS[eloResult.newTier]) : eloResult.newTier}
                            </p>
                            {eloResult.oldTier !== eloResult.newTier && (
                                <p className="font-pixel text-xs font-bold animate-pulse mt-2" style={{ color: 'var(--ws-emerald)' }}>
                                    {t('result.rank_up')}
                                </p>
                            )}
                        </div>
                    </div>
                )}

                {/* Score vs Score */}
                <div className="ledger-box rounded p-4 flex items-center justify-center gap-6 mb-6">
                    <div className="text-right">
                        <div className="font-pixel text-xs mb-1" style={{ color: 'var(--ws-soul)' }}>{t('result.you')}</div>
                        <div className="font-press text-xl" style={{ color: 'var(--ws-soul)' }}>{p1TotalScore}</div>
                    </div>
                    <div className="font-pixel text-base" style={{ color: 'var(--ws-ink-muted)' }}>VS</div>
                    <div className="text-left">
                        <div className="font-pixel text-xs mb-1" style={{ color: 'var(--ws-crimson)' }}>{t('result.opponent')}</div>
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

                {/* Actions */}
                <div className="flex flex-col gap-3">
                    <button
                        onClick={() => navigate('/pvp')}
                        className="w-full py-3.5 rounded border-2 font-press text-xs transition-opacity hover:opacity-90 cursor-pointer"
                        style={
                            p1Won
                                ? {
                                    backgroundColor: 'var(--ws-soul)',
                                    borderColor: 'var(--ws-border)',
                                    color: 'var(--ws-text-on-soul)',
                                }
                                : {
                                    backgroundColor: 'var(--ws-paper-alt)',
                                    borderColor: 'var(--ws-border)',
                                    color: 'var(--ws-ink)',
                                }
                        }
                    >
                        {t('result.btn_lobby')}
                    </button>
                    <button
                        onClick={() => navigate('/home')}
                        className="desk-tool w-full py-3 rounded font-pixel text-xs font-bold cursor-pointer"
                    >
                        {t('result.btn_home')}
                    </button>
                </div>
            </div>
        </div>
    );
}
