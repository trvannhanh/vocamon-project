import { useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import type { RoundResultDto } from '../types';

export function RoundResultOverlay({
    result, onDone, opponentLabel,
}: {
    result: RoundResultDto; onDone: () => void; opponentLabel?: string;
}) {
    const { t } = useTranslation('pvp');
    useEffect(() => {
        const t = setTimeout(onDone, 2800);
        return () => clearTimeout(t);
    }, [onDone]);

    const youHit = result.damagedPlayer === 2;
    const draw = result.damagedPlayer === 0;
    const bannerColor = youHit ? 'var(--ws-emerald)' : draw ? 'var(--ws-ink-muted)' : 'var(--ws-crimson)';

    return (
        <div
            className="absolute inset-0 z-50 flex flex-col items-center justify-center p-4"
            style={{ background: 'rgba(10, 12, 18, 0.55)', backdropFilter: 'blur(3px)' }}
        >
            <div className="double-ink rounded-lg p-6 sm:p-8 flex flex-col items-center gap-3 max-w-sm w-full text-center">
                {/* Result banner */}
                <div
                    className="font-press text-lg sm:text-xl px-5 py-2 rounded border-2"
                    style={{
                        color: bannerColor,
                        borderColor: bannerColor,
                        backgroundColor: 'var(--ws-paper-alt)',
                    }}
                >
                    {youHit ? t('components.hit_banner') : draw ? t('components.draw_banner') : t('components.took_hit_banner')}
                </div>

                {/* Damage */}
                {result.damageDealt > 0 && (
                    <div className="font-press text-sm" style={{ color: bannerColor }}>
                        {t('components.damage_label', { damage: result.damageDealt })}
                        {result.typeEffectivenessText && (
                            <span className="font-pixel text-xs ml-2" style={{ color: 'var(--ws-brass)' }}>
                                {result.typeEffectivenessText}
                            </span>
                        )}
                    </div>
                )}

                {/* Scores comparison */}
                <div className="grid grid-cols-2 gap-6 w-full pt-1">
                    <div className="ledger-box rounded p-2.5">
                        <div className="font-pixel text-xs mb-1" style={{ color: 'var(--ws-soul)' }}>{t('components.you_upper')}</div>
                        <div
                            className="font-press text-lg"
                            style={{ color: result.p1Correct ? 'var(--ws-emerald)' : 'var(--ws-crimson)' }}
                        >
                            {result.p1Score}
                        </div>
                        <div className="font-pixel text-xs mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                            {result.p1AnswerMs}ms
                        </div>
                    </div>
                    <div className="ledger-box rounded p-2.5">
                        <div className="font-pixel text-xs mb-1" style={{ color: 'var(--ws-crimson)' }}>
                            {opponentLabel ?? t('components.gym_upper')}
                        </div>
                        <div
                            className="font-press text-lg"
                            style={{ color: result.p2Correct ? 'var(--ws-emerald)' : 'var(--ws-crimson)' }}
                        >
                            {result.p2Score}
                        </div>
                        <div className="font-pixel text-xs mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                            {result.p2AnswerMs}ms
                        </div>
                    </div>
                </div>

                {/* Correct answer */}
                <div
                    className="w-full px-3 py-2 rounded border text-sm"
                    style={{
                        borderColor: 'var(--ws-emerald)',
                        backgroundColor: 'var(--ws-paper-alt)',
                    }}
                >
                    <span className="font-pixel text-xs" style={{ color: 'var(--ws-ink-muted)' }}>{t('components.correct_answer_label')}</span>
                    <span className="font-noto font-semibold" style={{ color: 'var(--ws-emerald)' }}>
                        {result.correctAnswer}
                    </span>
                </div>
            </div>
        </div>
    );
}
