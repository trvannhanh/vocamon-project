import React, { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { RefreshCw } from 'lucide-react';
import {
  PixelArrowIcon,
  PixelCompassIcon,
  PixelQuillIcon,
} from '../shared/components/pixel-icons/PixelIcons';
import { createReviewSession } from '../services/learningSession';
import { getUserProgress } from '../services/user';
import ActivePetWidget from '../shared/components/UserDashboard/ActivePetWidget';
import ReviewBox from '../shared/components/UserDashboard/ReviewBox';
import ProfileCard from '../shared/components/UserProfile/ProfileCard';
import type { UserProgressDto } from '../types/UserDto';
import { extractApiError } from '../shared/errors';
import { BOOK_CHAPTERS, BookSpread } from '../shared/components/book-shell';
import { SoulButton } from '../shared/components/soul-ui/SoulButton';

const UserDashboard: React.FC = () => {
  const { t } = useTranslation(['dashboard', 'common']);
  const [dashboard, setDashboard] = useState<UserProgressDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const navigate = useNavigate();

  const loadProgress = async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await getUserProgress();
      const filledStats = Array.from({ length: 5 }, (_, i) => {
        const level = i;
        const found = data.vocabularyStats.find((s) => s.level === level);
        return { level, count: found ? found.count : 0 };
      });
      setDashboard({ ...data, vocabularyStats: filledStats });
    } catch (err: unknown) {
      setError(extractApiError(err).message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void loadProgress();
  }, []);

  const handleCreateReviewSession = async () => {
    setError(null);
    setLoading(true);
    try {
      const session = await createReviewSession();
      navigate(`/learningSession/${session.id}?mode=review`, {
        state: { currentCorrectAnswered: session.currentCorrectAnswered },
      });
    } catch (err: unknown) {
      setError(extractApiError(err).message);
    } finally {
      setLoading(false);
    }
  };

  const chapter = BOOK_CHAPTERS[0];

  return (
    <BookSpread
      chapter={chapter}
      leftTitle={t('dashboard:station_spread.left_title')}
      leftSubtitle={t('dashboard:station_spread.left_subtitle')}
      mobileLeftTabLabel={t('dashboard:station_spread.mobile_left')}
      mobileRightTabLabel={t('dashboard:station_spread.mobile_right')}
      leftContent={
        <div className="space-y-4">
          <ActivePetWidget />
          <ProfileCard />
        </div>
      }
      rightTitle={t('dashboard:tabs.overview')}
      rightSubtitle={t('dashboard:subtitle')}
      rightHeaderAction={
        <SoulButton
          type="button"
          size="sm"
          variant="ghost"
          onClick={() => void loadProgress()}
          disabled={loading}
          aria-label={t('common:buttons.retry')}
        >
          <RefreshCw className={`w-3.5 h-3.5 ${loading ? 'animate-spin' : ''}`} />
        </SoulButton>
      }
      rightContent={
        <div className="space-y-4">
          {error && !dashboard ? (
            <div className="ledger-box p-5 text-center space-y-3">
              <p className="text-sm font-sans" style={{ color: 'var(--ws-crimson)' }}>
                {error}
              </p>
              <SoulButton variant="amber" size="sm" onClick={() => void loadProgress()}>
                {t('dashboard:retry')}
              </SoulButton>
            </div>
          ) : (
            <ReviewBox
              progress={dashboard}
              loading={loading}
              onCreateReviewSession={handleCreateReviewSession}
            />
          )}

          {error && dashboard && (
            <div
              className="border px-3 py-2 text-sm font-sans"
              style={{
                borderColor: 'var(--ws-crimson)',
                color: 'var(--ws-crimson)',
                backgroundColor: 'var(--ws-paper-alt)',
              }}
            >
              {error}
            </div>
          )}

          {/* Quick Jump Index Bookmarks to Chapters II & III */}
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 pt-1">
            <Link
              to="/journal"
              className="specimen-mount p-3 flex items-center gap-3 no-underline group transition-transform hover:-translate-y-0.5"
              style={{ borderLeft: '4px solid var(--ws-soul)' }}
            >
              <div
                className="w-8 h-8 shrink-0 flex items-center justify-center border"
                style={{
                  backgroundColor: 'var(--ws-paper-alt)',
                  borderColor: 'var(--ws-border-soft)',
                  color: 'var(--ws-soul)',
                }}
              >
                <PixelQuillIcon size={16} />
              </div>
              <div className="min-w-0 flex-1">
                <div className="font-pixel text-sm font-bold flex items-center justify-between gap-1" style={{ color: 'var(--ws-ink)' }}>
                  <span className="truncate">{t('common:book.chapters.journal.short')}</span>
                  <PixelArrowIcon direction="right" size={12} className="opacity-60 group-hover:translate-x-0.5 transition-transform" />
                </div>
                <p className="text-xs font-sans mt-0.5 line-clamp-2" style={{ color: 'var(--ws-ink-muted)' }}>
                  {t('dashboard:station_spread.jump_journal_desc')}
                </p>
              </div>
            </Link>

            <Link
              to="/vocabularySet"
              className="specimen-mount p-3 flex items-center gap-3 no-underline group transition-transform hover:-translate-y-0.5"
              style={{ borderLeft: '4px solid var(--ws-emerald)' }}
            >
              <div
                className="w-8 h-8 shrink-0 flex items-center justify-center border"
                style={{
                  backgroundColor: 'var(--ws-paper-alt)',
                  borderColor: 'var(--ws-border-soft)',
                  color: 'var(--ws-emerald)',
                }}
              >
                <PixelCompassIcon size={16} />
              </div>
              <div className="min-w-0 flex-1">
                <div className="font-pixel text-sm font-bold flex items-center justify-between gap-1" style={{ color: 'var(--ws-ink)' }}>
                  <span className="truncate">{t('common:book.chapters.atlas.short')}</span>
                  <PixelArrowIcon direction="right" size={12} className="opacity-60 group-hover:translate-x-0.5 transition-transform" />
                </div>
                <p className="text-xs font-sans mt-0.5 line-clamp-2" style={{ color: 'var(--ws-ink-muted)' }}>
                  {t('dashboard:station_spread.jump_atlas_desc')}
                </p>
              </div>
            </Link>
          </div>
        </div>
      }
    />
  );
};

export default UserDashboard;
