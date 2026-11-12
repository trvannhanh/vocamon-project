import React from 'react';
import { useTranslation } from 'react-i18next';
import type { StruggleWordDto } from '../../../types/UserDto';
import { SoulCard } from '../soul-ui/SoulCard';
import { SoulButton } from '../soul-ui/SoulButton';
import { SoulBadge } from '../soul-ui/SoulBadge';
import { PixelCheckIcon, PixelSwordIcon } from '../pixel-icons/PixelIcons';

interface StruggleWordsBoxProps {
  struggleWords: StruggleWordDto[];
  onCreateReviewSession?: () => void;
}

const StruggleWordsBox: React.FC<StruggleWordsBoxProps> = ({
  struggleWords,
  onCreateReviewSession,
}) => {
  const { t } = useTranslation(['dashboard', 'common']);

  if (!struggleWords || struggleWords.length === 0) {
    return (
      <SoulCard variant="raised" padding="md" className="text-center">
        <div className="flex flex-col items-center py-6">
          <div className="w-10 h-10 border-2 border-emerald-700 bg-emerald-50 dark:bg-emerald-950/60 flex items-center justify-center mb-2">
            <PixelCheckIcon size={20} className="text-emerald-600 dark:text-emerald-300" />
          </div>
          <h4 className="font-pixel text-sm text-emerald-700 dark:text-emerald-300">{t('dashboard:struggle.empty_title')}</h4>
          <p className="font-sans text-xs text-[var(--ws-text-secondary)] mt-1 max-w-sm">
            {t('dashboard:struggle.empty_desc')}
          </p>
        </div>
      </SoulCard>
    );
  }

  // Top 5 struggle words
  const displayedWords = struggleWords.slice(0, 5);

  return (
    <SoulCard
      variant="raised"
      notched
      padding="md"
      title={t('dashboard:struggle.title')}
      subtitle={t('dashboard:struggle.subtitle')}
      action={<SoulBadge variant="struggle">TOP {displayedWords.length}</SoulBadge>}
      footer={
        onCreateReviewSession && (
          <div className="w-full">
            <SoulButton
              variant="danger"
              size="md"
              fullWidth
              onClick={onCreateReviewSession}
              leftIcon={<PixelSwordIcon size={15} className="text-white" />}
            >
              {t('dashboard:struggle.practice_btn')}
            </SoulButton>
          </div>
        )
      }
    >
      <div className="space-y-2 max-h-64 overflow-y-auto book-scroll pr-1">
        {displayedWords.map((item, index) => (
          <div
            key={`${item.vocabularyId}-${index}`}
            className="flex items-center justify-between p-2.5 bg-[var(--ws-paper)] border-2 border-[var(--ws-border-soft)] hover:border-[var(--ws-crimson)] transition-colors"
            style={{ borderLeft: '4px solid var(--ws-crimson)' }}
          >
            <div className="min-w-0 pr-2">
              <span className="font-pixel text-sm font-bold text-[var(--ws-ink)] block truncate">
                {item.word}
              </span>
              <span className="font-sans text-xs sm:text-sm text-[var(--ws-text-secondary)] block mt-0.5 truncate">
                {item.meaning}
              </span>
            </div>

            <div className="shrink-0">
              <span className="ink-stamp text-red-700 dark:text-red-300 font-pixel text-xs font-bold">
                {t('dashboard:struggle.wrong_count', { count: item.wrongCount })}
              </span>
            </div>
          </div>
        ))}
      </div>
    </SoulCard>
  );
};

export default StruggleWordsBox;
