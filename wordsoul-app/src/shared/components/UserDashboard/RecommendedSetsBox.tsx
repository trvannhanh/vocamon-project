import { useState } from 'react';
import { motion, AnimatePresence } from 'framer-motion';
import { useTranslation } from 'react-i18next';
import { registerVocabularySet } from '../../../services/user';
import type { RecommendedSetDto } from '../../../types/UserDto';
import { translateDifficulty, translateTheme } from '../../utils/i18nBridge';
import { PixelBookIcon, PixelCompassIcon } from '../pixel-icons/PixelIcons';

const difficultyStyle: Record<string, { color: string; borderColor: string }> = {
  Beginner: { color: 'var(--ws-emerald)', borderColor: 'var(--ws-emerald)' },
  Elementary: { color: 'var(--ws-soul)', borderColor: 'var(--ws-soul)' },
  Intermediate: { color: 'var(--ws-brass)', borderColor: 'var(--ws-brass)' },
  Advanced: { color: 'var(--ws-legendary)', borderColor: 'var(--ws-legendary)' },
  Expert: { color: 'var(--ws-crimson)', borderColor: 'var(--ws-crimson)' },
};

interface RecommendedSetsBoxProps {
  recommendedSets: RecommendedSetDto[];
  onAdded?: () => void;
}

const RecommendedSetsBox: React.FC<RecommendedSetsBoxProps> = ({ recommendedSets, onAdded }) => {
  const { t } = useTranslation('dashboard');
  const [addingId, setAddingId] = useState<number | null>(null);
  const [addedIds, setAddedIds] = useState<Set<number>>(new Set());
  const [error, setError] = useState<string | null>(null);

  if (!recommendedSets || recommendedSets.length === 0) return null;

  const handleAdd = async (setId: number) => {
    if (addedIds.has(setId) || addingId === setId) return;
    setAddingId(setId);
    setError(null);
    try {
      await registerVocabularySet(setId);
      setAddedIds((prev) => new Set([...prev, setId]));
      onAdded?.();
    } catch {
      setError(t('recommended.add_error'));
    } finally {
      setAddingId(null);
    }
  };

  return (
    <div className="ledger-box p-2.5 md:p-4 space-y-2 md:space-y-3">
      <div>
        <h3 className="font-pixel text-xs md:text-sm font-bold" style={{ color: 'var(--ws-brass)' }}>
          {t('recommended.title')}
        </h3>
        <p className="hidden md:block font-sans text-xs mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
          {t('recommended.subtitle')}
        </p>
      </div>

      {error && (
        <p className="font-sans text-xs" style={{ color: 'var(--ws-crimson)' }}>
          {error}
        </p>
      )}

      <div className="grid grid-cols-1 md:grid-cols-2 gap-2 md:gap-3">
        <AnimatePresence>
          {recommendedSets.map((set, i) => {
            const isAdded = addedIds.has(set.id);
            const isAdding = addingId === set.id;
            const diffStyle = difficultyStyle[set.difficultyLevel] ?? {
              color: 'var(--ws-ink-muted)',
              borderColor: 'var(--ws-border-soft)',
            };

            return (
              <motion.div
                key={set.id}
                className="specimen-mount p-2 md:p-3 flex flex-row md:flex-col items-center md:items-stretch gap-2.5 md:gap-2 transition-colors"
                initial={{ opacity: 0, y: 10 }}
                animate={{ opacity: 1, y: 0 }}
                transition={{ delay: i * 0.05 }}
              >
                {/* Thumbnail */}
                <div
                  className="w-12 h-12 md:w-full md:h-20 shrink-0 overflow-hidden border-2 flex items-center justify-center pixel-frame-sunken"
                  style={{
                    backgroundColor: 'var(--ws-bg-inset)',
                    borderColor: 'var(--ws-border-soft)',
                  }}
                >
                  {set.imageUrl ? (
                    <img
                      src={set.imageUrl}
                      alt={set.title}
                      className="w-full h-full object-cover"
                    />
                  ) : (
                    <PixelBookIcon size={22} style={{ color: 'var(--ws-brass)' }} />
                  )}
                </div>

                {/* Meta */}
                <div className="flex-1 min-w-0 flex items-center md:items-start justify-between gap-2">
                  <div className="flex-1 min-w-0">
                    <p
                      className="font-pixel text-xs md:text-sm font-bold truncate"
                      style={{ color: 'var(--ws-ink)' }}
                    >
                      {set.title}
                    </p>
                    <p className="inline-flex items-center gap-1 font-sans text-[11px] md:text-xs mt-0.5 truncate max-w-full" style={{ color: 'var(--ws-ink-muted)' }}>
                      <PixelCompassIcon size={11} />
                      <span className="truncate">{translateTheme(set.theme)}</span>
                    </p>
                  </div>
                  <span
                    className="hidden sm:inline-block font-pixel text-[11px] md:text-xs border px-1.5 md:px-2 py-0.5 shrink-0"
                    style={diffStyle}
                  >
                    {translateDifficulty(set.difficultyLevel)}
                  </span>
                </div>

                {set.description && (
                  <p
                    className="hidden md:block font-sans text-xs sm:text-sm line-clamp-2 leading-relaxed"
                    style={{ color: 'var(--ws-ink-muted)' }}
                  >
                    {set.description}
                  </p>
                )}

                {/* Add button */}
                <button
                  type="button"
                  onClick={() => handleAdd(set.id)}
                  disabled={isAdded || isAdding}
                  className="shrink-0 md:mt-auto font-pixel text-xs font-bold px-2.5 md:px-3 py-1.5 border transition-colors cursor-pointer whitespace-nowrap"
                  style={
                    isAdded
                      ? {
                          backgroundColor: 'var(--ws-paper-back)',
                          borderColor: 'var(--ws-emerald)',
                          color: 'var(--ws-emerald)',
                          cursor: 'default',
                        }
                      : {
                          backgroundColor: 'var(--ws-amber)',
                          borderColor: 'var(--ws-border)',
                          color: '#14171f',
                          opacity: isAdding ? 0.6 : 1,
                        }
                  }
                >
                  {isAdding ? '...' : isAdded ? t('recommended.added') : t('recommended.add_btn')}
                </button>
              </motion.div>
            );
          })}
        </AnimatePresence>
      </div>
    </div>
  );
};

export default RecommendedSetsBox;
