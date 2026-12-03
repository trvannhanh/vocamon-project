import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { SoulButton } from '../../../shared/components/soul-ui/SoulButton';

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
                className="flex-1 pixel-frame-sunken px-4 py-2.5 font-pixel text-sm focus:outline-none focus-visible:outline-2 focus-visible:outline-[var(--ws-focus-ring)] disabled:opacity-40 transition-colors"
            />
            <SoulButton
                type="button"
                variant="amber"
                size="sm"
                onClick={submit}
                disabled={disabled || !val.trim()}
            >
                {t('components.fib_submit')}
            </SoulButton>
        </div>
    );
}
