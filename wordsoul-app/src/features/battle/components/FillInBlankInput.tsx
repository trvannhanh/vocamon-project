import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';

export function FillInBlankInput({
    disabled, onSubmit,
}: {
    disabled: boolean;
    onSubmit: (ans: string, ms: number) => void;
}) {
    const { t } = useTranslation('pvp');
    const [val, setVal] = useState('');
    const startRef = useRef(Date.now());

    useEffect(() => {
        startRef.current = Date.now();
        setVal('');
    }, [disabled]);

    const submit = () => {
        if (disabled || !val.trim()) return;
        onSubmit(val.trim(), Date.now() - startRef.current);
    };

    return (
        <div className="flex gap-2">
            <input
                type="text"
                value={val}
                onChange={e => setVal(e.target.value)}
                onKeyDown={e => e.key === 'Enter' && submit()}
                disabled={disabled}
                placeholder={t('components.fib_placeholder')}
                autoFocus
                className="flex-1 px-4 py-2.5 rounded border-2 font-pixel text-sm focus:outline-none disabled:opacity-40 transition-colors"
                style={{
                    backgroundColor: 'var(--ws-paper-alt)',
                    borderColor: 'var(--ws-border)',
                    color: 'var(--ws-ink)',
                }}
            />
            <button
                onClick={submit}
                disabled={disabled || !val.trim()}
                className="px-5 py-2.5 rounded border-2 font-press text-xs hover:opacity-90 active:scale-95 disabled:opacity-40 transition-all cursor-pointer"
                style={{
                    backgroundColor: 'var(--ws-amber)',
                    borderColor: 'var(--ws-border)',
                    color: 'var(--ws-amber-ink)',
                }}
            >
                {t('components.fib_submit')}
            </button>
        </div>
    );
}
