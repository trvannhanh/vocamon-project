import React, { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { Award, BookOpenCheck, RefreshCw } from 'lucide-react';
import { createReviewSession } from '../services/learningSession';
import { getUserProgress } from '../services/user';
import { extractApiError } from '../shared/errors';
import type { UserProgressDto } from '../types/UserDto';
import { BOOK_CHAPTERS, BookSpread } from '../shared/components/book-shell';
import SrsStatsDashboard from '../shared/components/UserDashboard/SrsStatsDashboard';
import PronunciationWidget from '../shared/components/UserDashboard/PronunciationWidget';
import StruggleWordsBox from '../shared/components/UserDashboard/StruggleWordsBox';
import QuestList from '../shared/components/DailyQuest/QuestList';
import AchievementGrid from '../shared/components/Achievement/AchievementGrid';
import { SoulButton } from '../shared/components/soul-ui/SoulButton';

const JournalPage: React.FC = () => {
  const { t, i18n } = useTranslation(['dashboard', 'common']);
  const isVi = i18n.language?.startsWith('vi');
  const navigate = useNavigate();

  const [dashboard, setDashboard] = useState<UserProgressDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [creatingSession, setCreatingSession] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [rightPane, setRightPane] = useState<'log' | 'achievements'>('log');

  const fetchProgress = async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await getUserProgress();
      const filledStats = Array.from({ length: 5 }, (_, i) => {
        const found = data.vocabularyStats.find((s) => s.level === i);
        return { level: i, count: found ? found.count : 0 };
      });
      setDashboard({ ...data, vocabularyStats: filledStats });
    } catch (err: unknown) {
      setError(extractApiError(err).message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void fetchProgress();
  }, []);

  const handleCreateReviewSession = async () => {
    if (creatingSession) return;
    setError(null);
    setCreatingSession(true);
    try {
      const session = await createReviewSession();
      navigate(`/learningSession/${session.id}?mode=review`, {
        state: { currentCorrectAnswered: session.currentCorrectAnswered },
      });
    } catch (err: unknown) {
      setError(extractApiError(err).message);
    } finally {
      setCreatingSession(false);
    }
  };

  const chapter = BOOK_CHAPTERS[1];

  return (
    <BookSpread
      chapter={chapter}
      leftTitle={t('dashboard:tabs.srs')}
      leftSubtitle={t('dashboard:subtitle')}
      mobileLeftTabLabel={isVi ? 'Tiến độ & Phát âm' : 'SRS & Speech'}
      mobileRightTabLabel={isVi ? 'Từ & Nhiệm vụ' : 'Notes & Quests'}
      leftHeaderAction={
        <SoulButton
          type="button"
          size="sm"
          variant="ghost"
          onClick={() => void fetchProgress()}
          disabled={loading}
          aria-label={t('common:buttons.retry')}
        >
          <RefreshCw className={`w-3.5 h-3.5 ${loading ? 'animate-spin' : ''}`} />
        </SoulButton>
      }
      rightTitle={
        rightPane === 'achievements'
          ? isVi
            ? 'Thành tựu ghi nhận'
            : 'Recorded Achievements'
          : isVi
            ? 'Nhật ký từ & Nhiệm vụ'
            : 'Word Notes & Daily Quests'
      }
      rightSubtitle={
        rightPane === 'achievements'
          ? isVi
            ? 'Các cột mốc đã hoàn thành và phần thưởng'
            : 'Completed milestones and rewards'
          : t('dashboard:struggle.subtitle')
      }
      rightHeaderAction={
        <div className="flex items-center gap-1.5">
          <SoulButton
            type="button"
            size="sm"
            variant={rightPane === 'log' ? 'amber' : 'ghost'}
            onClick={() => setRightPane('log')}
          >
            <BookOpenCheck className="w-3.5 h-3.5 mr-1" />
            {isVi ? 'Nhật ký' : 'Notes'}
          </SoulButton>
          <SoulButton
            type="button"
            size="sm"
            variant={rightPane === 'achievements' ? 'amber' : 'ghost'}
            onClick={() => setRightPane('achievements')}
          >
            <Award className="w-3.5 h-3.5 mr-1" />
            {isVi ? 'Thành tựu' : 'Achievements'}
          </SoulButton>
        </div>
      }
      leftContent={
        loading && !dashboard ? (
          <div className="ledger-box p-6 text-center text-sm" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('dashboard:loading')}
          </div>
        ) : error && !dashboard ? (
          <div className="ledger-box p-5 text-center space-y-3">
            <p className="text-sm" style={{ color: 'var(--ws-crimson)' }}>
              {error}
            </p>
            <SoulButton variant="amber" size="sm" onClick={() => void fetchProgress()}>
              {t('dashboard:retry')}
            </SoulButton>
          </div>
        ) : (
          <div className="space-y-4">
            <SrsStatsDashboard progress={dashboard} />
            <PronunciationWidget />
          </div>
        )
      }
      rightContent={
        rightPane === 'achievements' ? (
          <AchievementGrid />
        ) : (
          <div className="space-y-4">
            {error && (
              <div
                className="border px-3 py-2 text-sm"
                style={{
                  borderColor: 'var(--ws-crimson)',
                  color: 'var(--ws-crimson)',
                  backgroundColor: 'var(--ws-paper-alt)',
                }}
              >
                {error}
              </div>
            )}
            <StruggleWordsBox
              struggleWords={dashboard?.struggleWords ?? []}
              onCreateReviewSession={handleCreateReviewSession}
            />
            <QuestList />
          </div>
        )
      }
    />
  );
};

export default JournalPage;
