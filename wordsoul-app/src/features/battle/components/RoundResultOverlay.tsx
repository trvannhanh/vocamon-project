import { useEffect } from 'react';
import type { RoundResultDto } from '../types';

export function RoundResultOverlay({
    result, onDone, opponentLabel = 'HỘI QUÁN',
}: {
    result: RoundResultDto; onDone: () => void; opponentLabel?: string;
}) {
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
                    {youHit ? 'ĐÁNH TRÚNG' : draw ? 'HÒA LƯỢT' : 'TRÚNG ĐÒN'}
                </div>

                {/* Damage */}
                {result.damageDealt > 0 && (
                    <div className="font-press text-xs" style={{ color: bannerColor }}>
                        {result.damageDealt} SÁT THƯƠNG
                        {result.typeEffectivenessText && (
                            <span className="font-pixel text-[11px] ml-2" style={{ color: 'var(--ws-brass)' }}>
                                {result.typeEffectivenessText}
                            </span>
                        )}
                    </div>
                )}

                {/* Scores comparison */}
                <div className="grid grid-cols-2 gap-6 w-full pt-1">
                    <div className="ledger-box rounded p-2.5">
                        <div className="font-pixel text-[10px] mb-1" style={{ color: 'var(--ws-soul)' }}>BẠN</div>
                        <div
                            className="font-press text-base"
                            style={{ color: result.p1Correct ? 'var(--ws-emerald)' : 'var(--ws-crimson)' }}
                        >
                            {result.p1Score}
                        </div>
                        <div className="font-pixel text-[10px] mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                            {result.p1AnswerMs}ms
                        </div>
                    </div>
                    <div className="ledger-box rounded p-2.5">
                        <div className="font-pixel text-[10px] mb-1" style={{ color: 'var(--ws-crimson)' }}>
                            {opponentLabel}
                        </div>
                        <div
                            className="font-press text-base"
                            style={{ color: result.p2Correct ? 'var(--ws-emerald)' : 'var(--ws-crimson)' }}
                        >
                            {result.p2Score}
                        </div>
                        <div className="font-pixel text-[10px] mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                            {result.p2AnswerMs}ms
                        </div>
                    </div>
                </div>

                {/* Correct answer */}
                <div
                    className="w-full px-3 py-2 rounded border text-xs"
                    style={{
                        borderColor: 'var(--ws-emerald)',
                        backgroundColor: 'var(--ws-paper-alt)',
                    }}
                >
                    <span className="font-pixel text-[10px]" style={{ color: 'var(--ws-ink-muted)' }}>ĐÁP ÁN: </span>
                    <span className="font-noto font-semibold" style={{ color: 'var(--ws-emerald)' }}>
                        {result.correctAnswer}
                    </span>
                </div>
            </div>
        </div>
    );
}
