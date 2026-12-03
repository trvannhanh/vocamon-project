import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { PixelUserIcon, PixelCreatureIcon } from '../../../shared/components/pixel-icons/PixelIcons';

export function BattleIntroOverlay({
    p1Avatar, p2Avatar, p2Name, onDone,
}: {
    p1Avatar?: string;
    p2Avatar?: string;
    p2Name?: string;
    onDone: () => void;
}) {
    const { t } = useTranslation('pvp');
    const [phase, setPhase] = useState<'vs' | 'out'>('vs');

    useEffect(() => {
        const t1 = setTimeout(() => setPhase('out'), 2000);
        const t2 = setTimeout(onDone, 2600);
        return () => { clearTimeout(t1); clearTimeout(t2); };
    }, [onDone]);

    return (
        <div
            className={`fixed inset-0 z-50 desk-bg flex items-center justify-center p-4 transition-opacity duration-500 ${phase === 'out' ? 'opacity-0' : 'opacity-100'}`}
        >
            <div className="double-ink border-2 px-8 py-10 sm:px-14 sm:py-12 flex items-center justify-center gap-6 sm:gap-12 max-w-xl w-full">
                {/* Left trainer */}
                <div className="flex flex-col items-center gap-2 animate-[slideFromLeft_0.6s_ease-out]">
                    {p1Avatar
                        ? <img src={p1Avatar} alt={t('components.you_alt')} className="w-20 h-24 object-contain" style={{ imageRendering: 'pixelated' }} />
                        : <div className="w-20 h-24 flex items-center justify-center"><PixelUserIcon size={56} className="text-[var(--ws-soul)]" /></div>}
                    <span className="font-pixel text-xs sm:text-sm" style={{ color: 'var(--ws-soul)' }}>{t('components.you_upper')}</span>
                </div>

                {/* VS */}
                <div className="text-center">
                    <div
                        className="font-pixel text-3xl sm:text-5xl animate-[vsFlash_0.8s_ease-out]"
                        style={{ color: 'var(--ws-brass)' }}
                    >
                        VS
                    </div>
                </div>

                {/* Right trainer */}
                <div className="flex flex-col items-center gap-2 animate-[slideFromRight_0.6s_ease-out]">
                    {p2Avatar
                        ? <img src={p2Avatar} alt={t('components.opponent_alt')} className="w-20 h-24 object-contain scale-x-[-1]" style={{ imageRendering: 'pixelated' }} />
                        : <div className="w-20 h-24 flex items-center justify-center"><PixelCreatureIcon size={56} className="text-[var(--ws-crimson)]" /></div>}
                    <span className="font-pixel text-xs sm:text-sm text-center" style={{ color: 'var(--ws-crimson)' }}>
                        {p2Name ?? t('components.opponent_upper')}
                    </span>
                </div>
            </div>
        </div>
    );
}
