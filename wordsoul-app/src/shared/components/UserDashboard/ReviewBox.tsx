import React, { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useAuth } from '../../../hooks/Auth/useAuth';
import { getMyDueVocabularies } from '../../../services/user';
import type { UserProgressDto, VocabularyDueDto } from '../../../types/UserDto';
import { SoulButton } from '../soul-ui/SoulButton';
import { SoulCard } from '../soul-ui/SoulCard';
import { SoulBadge } from '../soul-ui/SoulBadge';
import { PixelBookIcon, PixelFlameIcon } from '../pixel-icons/PixelIcons';

interface ReviewBoxProps {
  progress: UserProgressDto | null;
  loading: boolean;
  onCreateReviewSession: () => void;
}

const ReviewBox: React.FC<ReviewBoxProps> = ({ progress, loading, onCreateReviewSession }) => {
  const { t } = useTranslation(['dashboard', 'common']);
  const { user } = useAuth();
  const [queueOpen, setQueueOpen] = useState<boolean>(false);
  const [dueQueue, setDueQueue] = useState<VocabularyDueDto[] | null>(null);
  const [queueLoading, setQueueLoading] = useState<boolean>(false);

  const hasActivePet = Boolean(user?.petActiveId);

  const totalLearnedWords = useMemo(
    () => progress?.vocabularyStats?.reduce((sum, s) => sum + s.count, 0) ?? 0,
    [progress?.vocabularyStats],
  );

  const handleToggleQueue = async () => {
    if (queueOpen) {
      setQueueOpen(false);
      return;
    }
    setQueueOpen(true);
    if (dueQueue !== null || queueLoading) return;
    setQueueLoading(true);
    try {
      const items = await getMyDueVocabularies(10);
      setDueQueue(items);
    } catch {
      setDueQueue([]);
    } finally {
      setQueueLoading(false);
    }
  };

  const hasReviewWords = progress && progress.reviewWordCount > 0;
  const retentionPct = progress ? Math.round(progress.retentionRate) : null;
  const recallSpeed = progress && progress.averageRecallSpeed > 0
    ? progress.averageRecallSpeed.toFixed(1)
    : null;

  return (
    <SoulCard
      variant="raised"
      notched
      padding="sm"
      className="relative overflow-hidden md:p-5"
    >
      {/* Header status bar */}
      <div className="flex items-center justify-between gap-2 mb-2.5 md:mb-4 pb-2 md:pb-2.5 journal-divider">
        <div className="flex items-center gap-2">
          <span className="w-2 h-2 bg-[var(--ws-emerald)] border border-[var(--ws-border)]" aria-hidden="true" />
          <span className="font-pixel text-xs font-bold text-[var(--ws-brass)] uppercase tracking-wider">
            {t('dashboard:title')}
          </span>
        </div>
        {user?.streakDays && user.streakDays > 0 ? (
          <SoulBadge variant="streak" size="sm">
            {t('dashboard:hero.streak_days', { count: user.streakDays })}
          </SoulBadge>
        ) : (
          <SoulBadge variant="soul" size="sm">
            {t('dashboard:hero.status_ready')}
          </SoulBadge>
        )}
      </div>

      {/* Compact SRS Snapshot (replaces duplicate Pet card already shown in ActivePetWidget) */}
      <div className="grid grid-cols-3 gap-1.5 md:gap-2 mb-2.5 md:mb-4">
        <div className="ledger-box px-2 py-1.5 md:px-2.5 md:py-2.5 text-center">
          <div className="font-mono text-base sm:text-lg md:text-xl font-bold tabular-nums leading-tight" style={{ color: 'var(--ws-ink)' }}>
            {loading ? '—' : totalLearnedWords}
          </div>
          <div className="font-pixel text-[11px] truncate mt-0.5 md:mt-1" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('dashboard:srs.total_words_label')}
          </div>
        </div>
        <div className="ledger-box px-2 py-1.5 md:px-2.5 md:py-2.5 text-center">
          <div
            className="font-mono text-base sm:text-lg md:text-xl font-bold tabular-nums leading-tight"
            style={{
              color:
                retentionPct === null
                  ? 'var(--ws-ink-muted)'
                  : retentionPct >= 80
                    ? 'var(--ws-emerald)'
                    : 'var(--ws-brass)',
            }}
          >
            {loading || retentionPct === null ? '—' : `${retentionPct}%`}
          </div>
          <div className="font-pixel text-[11px] truncate mt-0.5 md:mt-1" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('dashboard:srs.retention_label')}
          </div>
        </div>
        <div className="ledger-box px-2 py-1.5 md:px-2.5 md:py-2.5 text-center">
          <div className="font-mono text-base sm:text-lg md:text-xl font-bold tabular-nums leading-tight" style={{ color: 'var(--ws-soul)' }}>
            {loading || recallSpeed === null ? '—' : `${recallSpeed}s`}
          </div>
          <div className="font-pixel text-[11px] truncate mt-0.5 md:mt-1" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('dashboard:srs.speed_label')}
          </div>
        </div>
      </div>

      {/* Review Call To Action */}
      <div className="text-center">
        {hasReviewWords ? (
          <div className="space-y-2 md:space-y-3">
            <div className="p-2 md:p-2.5 bg-amber-500/10 border border-amber-500/30 text-amber-800 dark:text-amber-200">
              <p className="font-sans text-xs sm:text-sm leading-relaxed">
                <span>
                  {t('dashboard:hero.review_words_count', { count: progress?.reviewWordCount })}
                </span>
                {progress?.nextReviewTime && (
                  <span className="block text-xs text-[var(--ws-text-secondary)] font-mono mt-0.5">
                    ({t('dashboard:hero.review_next_time', { time: new Date(progress.nextReviewTime).toLocaleTimeString() })})
                  </span>
                )}
              </p>
            </div>

            <div className="flex flex-wrap items-center justify-center gap-2">
              <SoulButton
                variant="amber"
                size="lg"
                isLoading={loading}
                onClick={onCreateReviewSession}
                leftIcon={<PixelFlameIcon size={16} />}
              >
                {hasActivePet ? t('dashboard:hero.review_feed_btn') : t('dashboard:hero.review_btn')}
              </SoulButton>
              <SoulButton
                type="button"
                variant="ghost"
                size="sm"
                onClick={() => void handleToggleQueue()}
              >
                {queueOpen
                  ? t('dashboard:hero.queue_preview_hide')
                  : t('dashboard:hero.queue_preview_show', { count: Math.min(progress?.reviewWordCount ?? 0, 10) })}
              </SoulButton>
            </div>

            {queueOpen && (
              <div
                className="text-left p-2.5 border text-xs space-y-1.5 max-h-52 overflow-y-auto book-scroll"
                style={{
                  borderColor: 'var(--ws-border-soft)',
                  backgroundColor: 'var(--ws-paper-alt)',
                }}
              >
                {queueLoading ? (
                  <p className="font-sans" style={{ color: 'var(--ws-ink-muted)' }}>
                    {t('dashboard:hero.queue_loading')}
                  </p>
                ) : !dueQueue || dueQueue.length === 0 ? (
                  <p className="font-sans" style={{ color: 'var(--ws-ink-muted)' }}>
                    {t('dashboard:hero.queue_empty')}
                  </p>
                ) : (
                  dueQueue.map((item) => {
                    const retrievabilityPct = Math.round((item.estimatedRetrievability ?? 0) * 100);
                    return (
                      <div
                        key={item.vocabularyId}
                        className="flex items-center justify-between gap-2 py-1 border-b last:border-b-0"
                        style={{ borderColor: 'var(--ws-border-soft)' }}
                      >
                        <div className="min-w-0">
                          <span className="font-pixel font-bold text-[var(--ws-ink)]">{item.word}</span>
                          {item.meaning && (
                            <span className="ml-1.5 font-sans text-[var(--ws-ink-muted)] truncate">
                              · {item.meaning}
                            </span>
                          )}
                        </div>
                        <div className="flex items-center gap-1.5 shrink-0 font-mono text-[11px]">
                          <span
                            style={{
                              color:
                                retrievabilityPct >= 80
                                  ? 'var(--ws-emerald)'
                                  : retrievabilityPct >= 55
                                    ? 'var(--ws-brass)'
                                    : 'var(--ws-crimson)',
                            }}
                          >
                            {t('dashboard:hero.queue_freshness', { percent: retrievabilityPct })}
                          </span>
                          <span style={{ color: 'var(--ws-ink-muted)' }}>
                            ·{' '}
                            {item.daysOverdue > 0
                              ? t('dashboard:hero.queue_overdue_days', { days: item.daysOverdue })
                              : t('dashboard:hero.queue_due_now')}
                          </span>
                        </div>
                      </div>
                    );
                  })
                )}
              </div>
            )}
          </div>
        ) : (
          <div className="space-y-3">
            <div className="p-2.5 bg-[var(--ws-bg-inset)] border border-[var(--ws-border-color)] text-[var(--ws-text-primary)]">
              <p className="font-sans text-xs sm:text-sm leading-relaxed">
                {t('dashboard:hero.completed_no_pet_desc')}
              </p>
            </div>

            <div className="flex justify-center">
              <Link to="/vocabularySet" className="no-underline">
                <SoulButton
                  variant="soul"
                  size="md"
                  leftIcon={<PixelBookIcon size={15} />}
                >
                  {t('dashboard:hero.learn_new_btn')}
                </SoulButton>
              </Link>
            </div>
          </div>
        )}
      </div>
    </SoulCard>
  );
};

export default ReviewBox;
