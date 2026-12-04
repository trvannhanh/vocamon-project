

import { useTranslation } from "react-i18next";
import { PixelBookIcon, PixelEditIcon } from "../../../shared/components/pixel-icons/PixelIcons";

interface BarDetailProps {
    id: number;
    word: string;
    meaning: string;
    pronunciation: string;
    partOfSpeech?: string;
    image?: string;
    isCustomEdited?: boolean;
    originalMeaning?: string | null;
    memoryState?: string;
    onEdit?: () => void;
    onClick?: () => void;
}

const Bar: React.FC<BarDetailProps> = ({ id, word, meaning, pronunciation, partOfSpeech, image, isCustomEdited, originalMeaning, memoryState, onEdit, onClick }) => {
    const { t } = useTranslation('vocabulary');
    const memoryDot: Record<string, string> = {
        Mastered: 'var(--ws-emerald)',
        Review: 'var(--ws-amber)',
        Learning: 'var(--ws-soul)',
    };
    return (
        <div
            key={id}
            className="flex justify-between items-start mt-2 border-t pt-3 font-noto cursor-pointer px-2 py-1.5 transition-colors hover:opacity-90"
            style={{ borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
            onClick={onClick}
        >
            {/* Word, partOfSpeech, pronunciation */}
            <div className="flex flex-col gap-0.5 mb-1 min-w-0 w-[38%]">
                <div className="flex items-center gap-2 flex-wrap">
                    <span className="font-pixel text-lg font-bold break-all" style={{ color: 'var(--ws-ink)' }}>
                        {word}
                    </span>
                    {memoryState && memoryDot[memoryState] && (
                        <span
                            className="w-2.5 h-2.5 border flex-shrink-0"
                            style={{ backgroundColor: memoryDot[memoryState], borderColor: 'var(--ws-border)' }}
                            title={memoryState}
                        />
                    )}
                    {isCustomEdited && (
                        <span
                            className="text-xs font-pixel px-2 py-0.5 border whitespace-nowrap"
                            style={{
                                background: 'var(--ws-paper-alt)',
                                borderColor: 'var(--ws-brass)',
                                color: 'var(--ws-brass)',
                            }}
                        >
                            {t('vocab_list.edited_badge')}
                        </span>
                    )}
                </div>
                {partOfSpeech && (
                    <div className="text-sm italic" style={{ color: 'var(--ws-ink-muted)' }}>
                        {partOfSpeech}
                    </div>
                )}
                <div className="text-sm font-mono break-all" style={{ color: 'var(--ws-soul)' }}>
                    {pronunciation}
                </div>
                {originalMeaning && (
                    <div className="text-xs line-through break-words" style={{ color: 'var(--ws-ink-muted)' }}>
                        {originalMeaning}
                    </div>
                )}
            </div>

            {/* Meaning */}
            <div className="text-base font-medium mx-3 w-[36%] min-w-0 break-words leading-snug" style={{ color: 'var(--ws-ink)' }}>
                {meaning}
            </div>

            {/* Image + edit */}
            <div className="flex flex-col items-end gap-1 flex-shrink-0 w-[24%]">
                <div className="w-full max-w-[110px] h-16 border overflow-hidden flex items-center justify-center" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                    {image ? (
                        <img
                            src={image}
                            alt={word}
                            className="w-full h-full object-contain"
                        />
                    ) : (
                        <PixelBookIcon size={20} style={{ color: 'var(--ws-ink-muted)' }} />
                    )}
                </div>
                {onEdit && (
                    <button
                        type="button"
                        onClick={(e) => { e.stopPropagation(); onEdit(); }}
                        className="text-xs font-pixel flex items-center gap-1 transition-colors"
                        style={{ color: 'var(--ws-brass)' }}
                        title={t('vocab_list.edit_override_title')}
                    >
                        <PixelEditIcon size={12} />
                        {t('vocab_list.edit_short')}
                    </button>
                )}
            </div>
        </div>
    );
};

export default Bar;