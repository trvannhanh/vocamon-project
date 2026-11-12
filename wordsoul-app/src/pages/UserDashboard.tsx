import React, { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { BookMarked, Compass, RefreshCw } from 'lucide-react';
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
  const { t, i18n } = useTranslation(['dashboard', 'common']);
  const isVi = i18n.language?.startsWith('vi');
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
      leftTitle={isVi ? 'Khu bảo tồn & Hồ sơ' : 'Sanctuary & Ledger'}
      leftSubtitle={
        isVi
          ? 'Bạn đồng hành đang đi cùng và chỉ số tài khoản'
          : 'Active companion habitat and trainer ledger'
      }
      mobileLeftTabLabel={isVi ? 'Bảo tồn & Hồ sơ' : 'Sanctuary'}
      mobileRightTabLabel={isVi ? 'Ôn tập hôm nay' : 'Review Desk'}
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
              <p className="text-xs font-sans" style={{ color: 'var(--ws-crimson)' }}>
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
              className="border px-3 py-2 text-xs font-sans"
              style={{
                borderColor: 'var(--ws-crimson)',
                color: 'var(--ws-crimson)',
                backgroundColor: 'var(--ws-paper-alt)',
              }}
            >
              {error}
            </div>
          )}

          {/* Quick Jump Shortcuts to Chapters II & III */}
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 pt-1">
            <Link
              to="/journal"
              className="ledger-box p-3 flex items-start gap-3 no-underline transition-colors hover:border-[var(--ws-brass)]"
            >
              <BookMarked
                className="w-4 h-4 shrink-0 mt-0.5"
                style={{ color: 'var(--ws-brass)' }}
              />
              <div className="min-w-0">
                <div className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-ink)' }}>
                  {t('common:book.chapters.journal.short')}
                </div>
                <p className="text-[11px] font-sans mt-0.5 line-clamp-2" style={{ color: 'var(--ws-ink-muted)' }}>
                  {isVi
                    ? 'Xem biểu đồ SRS, phát âm, từ dễ nhầm và nhiệm vụ ngày.'
                    : 'View SRS stats, pronunciation trend, struggle words and quests.'}
                </p>
              </div>
            </Link>

            <Link
              to="/vocabularySet"
              className="ledger-box p-3 flex items-start gap-3 no-underline transition-colors hover:border-[var(--ws-brass)]"
            >
              <Compass
                className="w-4 h-4 shrink-0 mt-0.5"
                style={{ color: 'var(--ws-amber)' }}
              />
              <div className="min-w-0">
                <div className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-ink)' }}>
                  {t('common:book.chapters.atlas.short')}
                </div>
                <p className="text-[11px] font-sans mt-0.5 line-clamp-2" style={{ color: 'var(--ws-ink-muted)' }}>
                  {isVi
                    ? 'Chọn vùng bản đồ chủ đề và mở bộ từ vựng mới.'
                    : 'Explore map regions and start a new vocabulary set.'}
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
