import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getHpColor } from './battleColors';

export function ScoreTimer({
    timeLimitMs, onElapsed, answered,
}: {
    timeLimitMs: number;
    onElapsed: (ms: number) => void;
    answered: boolean;
}) {
    const { t } = useTranslation('pvp');
    const [elapsed, setElapsed] = useState(0);
    const startRef = useRef(Date.now());
    const calledRef = useRef(false);

    useEffect(() => {
        startRef.current = Date.now();
        setElapsed(0);
        calledRef.current = false;
    }, [timeLimitMs]);

    useEffect(() => {
        if (answered) return;
        const id = setInterval(() => {
            const e = Date.now() - startRef.current;
            if (e >= timeLimitMs) {
                clearInterval(id);
                setElapsed(timeLimitMs);
                if (!calledRef.current) { calledRef.current = true; onElapsed(timeLimitMs); }
            } else setElapsed(e);
        }, 50);
        return () => clearInterval(id);
    }, [timeLimitMs, onElapsed, answered]);

    const pct = Math.max(0, 100 - (elapsed / timeLimitMs) * 100);
    const color = getHpColor(pct);
    const score = Math.max(0, Math.round(1000 - (elapsed / timeLimitMs) * 900));

    return (
        <div className="flex items-center gap-3">
            <span className="font-pixel text-xs font-bold shrink-0" style={{ color: 'var(--ws-ink-muted)' }}>
                {t('components.timer_label')}
            </span>
            <div
                className="flex-1 h-2 rounded-sm border overflow-hidden"
                style={{ backgroundColor: 'var(--ws-paper-back)', borderColor: 'var(--ws-border)' }}
            >
                <div
                    className="h-full rounded-sm"
                    style={{
                        width: `${pct}%`,
                        background: color,
                        transition: 'width 0.05s linear',
                    }}
                />
            </div>
            <span className="font-pixel text-xs font-bold shrink-0" style={{ color }}>
                {score}
            </span>
        </div>
    );
}
