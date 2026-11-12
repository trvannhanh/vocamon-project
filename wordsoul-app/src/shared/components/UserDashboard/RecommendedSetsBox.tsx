import { useState } from 'react';
import { motion, AnimatePresence } from 'framer-motion';
import { useTranslation } from 'react-i18next';
import { registerVocabularySet } from '../../../services/user';
import type { RecommendedSetDto } from '../../../types/UserDto';
import { translateDifficulty, translateTheme } from '../../utils/i18nBridge';

const themeEmoji: Record<string, string> = {
  DailyLife: '🏠', Nature: '🌿', Weather: '❄️', Food: '🍜',
  Technology: '⚡', Travel: '✈️', Health: '💖', Sports: '🥊',
  Business: '⚙️', Science: '🔮', Art: '🐉', Mystery: '👻',
  Dark: '🌑', Custom: '🔥', Challenge: '🪨', Poison: '☠️',
};

const difficultyStyle: Record<string, { color: string; borderColor: string }> = {
  Beginner: { color: 'var(--ws-emerald)', borderColor: 'var(--ws-emerald)' },
  Elementary: { color: 'var(--ws-soul)', borderColor: 'var(--ws-soul)' },
  Intermediate: { color: 'var(--ws-brass)', borderColor: 'var(--ws-brass)' },
  Advanced: { color: 'var(--ws-amber)', borderColor: 'var(--ws-amber)' },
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
    <div className="ledger-box p-4 space-y-3">
      <div>
        <h3 className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-brass)' }}>
          {t('recommended.title')}
        </h3>
        <p className="font-sans text-xs mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
          {t('recommended.subtitle')}
        </p>
      </div>

      {error && (
        <p className="font-sans text-xs" style={{ color: 'var(--ws-crimson)' }}>
          {error}
        </p>
      )}

      <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
        <AnimatePresence>
          {recommendedSets.map((set, i) => {
            const emoji = themeEmoji[set.theme] ?? '📚';
            const isAdded = addedIds.has(set.id);
            const isAdding = addingId === set.id;
            const diffStyle = difficultyStyle[set.difficultyLevel] ?? {
              color: 'var(--ws-ink-muted)',
              borderColor: 'var(--ws-border-soft)',
            };

            return (
              <motion.div
                key={set.id}
                className="p-3 border flex flex-col gap-2 transition-colors"
                style={{
                  backgroundColor: 'var(--ws-paper-alt)',
                  borderColor: 'var(--ws-border-soft)',
                }}
                initial={{ opacity: 0, y: 10 }}
                animate={{ opacity: 1, y: 0 }}
                transition={{ delay: i * 0.05 }}
              >
                {/* Thumbnail */}
                <div
                  className="h-20 overflow-hidden border flex items-center justify-center"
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
                    <span className="text-3xl">{emoji}</span>
                  )}
                </div>

                {/* Meta */}
                <div className="flex items-start justify-between gap-2">
                  <div className="flex-1 min-w-0">
                    <p
                      className="font-pixel text-sm font-bold truncate"
                      style={{ color: 'var(--ws-ink)' }}
                    >
                      {set.title}
                    </p>
                    <p className="font-sans text-xs mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                      {emoji} {translateTheme(set.theme)}
                    </p>
                  </div>
                  <span
                    className="font-pixel text-xs border px-2 py-0.5 shrink-0"
                    style={diffStyle}
                  >
                    {translateDifficulty(set.difficultyLevel)}
                  </span>
                </div>

                {set.description && (
                  <p
                    className="font-sans text-xs sm:text-sm line-clamp-2 leading-relaxed"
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
                  className="mt-auto font-pixel text-xs font-bold px-3 py-1.5 border transition-colors cursor-pointer"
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
