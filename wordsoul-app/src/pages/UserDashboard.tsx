import React, { useEffect, useState } from 'react';
import { useNavigate, Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { 
  Sparkles, 
  BarChart3, 
  AlertTriangle, 
  Mic, 
  CalendarCheck, 
  LayoutDashboard,
  Swords,
  BookOpen,
  PawPrint,
  ChevronRight
} from 'lucide-react';
import { createReviewSession } from '../services/learningSession';
import { getUserProgress } from '../services/user';
import ReviewBox from '../shared/components/UserDashboard/ReviewBox';
import SrsStatsDashboard from '../shared/components/UserDashboard/SrsStatsDashboard';
import StruggleWordsBox from '../shared/components/UserDashboard/StruggleWordsBox';
import ProfileCard from '../shared/components/UserProfile/ProfileCard';
import QuestList from '../shared/components/DailyQuest/QuestList';
import PronunciationWidget from '../shared/components/UserDashboard/PronunciationWidget';
import type { UserProgressDto } from '../types/UserDto';
import { extractApiError } from '../shared/errors';
import { SoulTabs } from '../shared/components/soul-ui/SoulTabs';
import { SoulButton } from '../shared/components/soul-ui/SoulButton';

const dashboardParticles = Array.from({ length: 15 }, (_, index) => ({
  id: index,
  left: `${(index * 37) % 100}%`,
  top: `${(index * 53) % 100}%`,
  size: 1 + (index % 2),
  delay: `${(index % 7) * 0.45}s`,
  duration: `${3 + (index % 5) * 0.35}s`,
}));

type DashboardTab = 'overview' | 'srs' | 'struggle' | 'pronunciation' | 'quests';

const UserDashboard: React.FC = () => {
  const { t } = useTranslation(['dashboard', 'common']);
  const [dashboard, setDashboard] = useState<UserProgressDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [activeTab, setActiveTab] = useState<DashboardTab>('overview');
  const navigate = useNavigate();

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

  useEffect(() => {
    const fetchData = async () => {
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
    fetchData();
  }, []);

  if (loading) {
    return (
      <div className="h-[calc(100dvh-3.5rem)] mt-14 bg-[var(--ws-bg-canvas)] text-[var(--ws-text-primary)] flex items-center justify-center font-pixel p-4 overflow-hidden">
        <div className="text-center space-y-3">
          <div className="text-3xl animate-bounce">⚔️</div>
          <div className="text-amber-500 dark:text-amber-400 text-base">{t('dashboard:loading')}</div>
        </div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="h-[calc(100dvh-3.5rem)] mt-14 bg-[var(--ws-bg-canvas)] text-[var(--ws-text-primary)] flex items-center justify-center font-pixel p-4 overflow-hidden">
        <div className="pixel-frame-raised p-6 max-w-md text-center space-y-4">
          <div className="text-red-500 text-sm leading-relaxed">{error}</div>
          <SoulButton variant="amber" onClick={() => window.location.reload()}>
            {t('dashboard:retry')}
          </SoulButton>
        </div>
      </div>
    );
  }

  const struggleCount = dashboard?.struggleWords?.length ?? 0;

  return (
    <div className="h-[calc(100dvh-3.5rem)] mt-14 bg-[var(--ws-bg-canvas)] text-[var(--ws-text-primary)] font-sans relative flex flex-col overflow-hidden select-none transition-colors duration-150">
      {/* Ambient background glow & atmospheric particles (pointer-events-none) */}
      <div className="pointer-events-none absolute inset-0 overflow-hidden">
        <div className="absolute top-1/4 left-1/2 -translate-x-1/2 w-[600px] h-[400px] bg-cyan-500/10 dark:bg-cyan-900/10 blur-[120px] pointer-events-none" />
        {dashboardParticles.map((particle) => (
          <span
            key={particle.id}
            className="absolute rounded-none bg-amber-400/30 dark:bg-amber-400/40 shadow-[0_0_6px_rgba(251,191,36,0.3)] animate-pulse"
            style={{
              left: particle.left,
              top: particle.top,
              width: particle.size,
              height: particle.size,
              animationDelay: particle.delay,
              animationDuration: particle.duration,
            }}
          />
        ))}
      </div>

      {/* Top Fixed Control Bar */}
      <header className="shrink-0 z-20 px-4 sm:px-6 lg:px-8 pt-2.5 pb-2 border-b border-[var(--ws-border-color)] bg-[var(--ws-bg-surface)]/80 backdrop-blur-sm">
        <div className="max-w-7xl mx-auto flex flex-wrap items-center justify-between gap-3">
          {/* Title */}
          <div className="flex items-center gap-2">
            <Sparkles className="w-4 h-4 text-amber-500 dark:text-amber-400" />
            <h1 className="font-pixel text-base sm:text-lg text-amber-500 dark:text-amber-300 tracking-wide">
              {t('dashboard:title')}
            </h1>
            <span className="text-xs text-[var(--ws-text-muted)] font-sans hidden sm:inline">•</span>
            <span className="text-xs text-[var(--ws-text-secondary)] font-sans hidden sm:inline">
              {t('dashboard:subtitle')}
            </span>
          </div>

          {/* Navigation Tabs */}
          <div className="overflow-x-auto custom-scrollbar py-0.5">
            <SoulTabs
              activeTab={activeTab}
              onChange={(tabId) => setActiveTab(tabId as DashboardTab)}
              tabs={[
                {
                  id: 'overview',
                  label: t('dashboard:tabs.overview'),
                  icon: <LayoutDashboard className="w-3.5 h-3.5" />,
                },
                {
                  id: 'srs',
                  label: t('dashboard:tabs.srs'),
                  icon: <BarChart3 className="w-3.5 h-3.5" />,
                },
                {
                  id: 'struggle',
                  label: t('dashboard:tabs.struggle'),
                  icon: <AlertTriangle className="w-3.5 h-3.5" />,
                  badge: struggleCount > 0 ? struggleCount : undefined,
                },
                {
                  id: 'pronunciation',
                  label: t('dashboard:tabs.pronunciation'),
                  icon: <Mic className="w-3.5 h-3.5" />,
                },
                {
                  id: 'quests',
                  label: t('dashboard:tabs.quests'),
                  icon: <CalendarCheck className="w-3.5 h-3.5" />,
                },
              ]}
            />
          </div>
        </div>
      </header>

      {/* Main Single-Viewport Content Area (No Global Page Scroll) */}
      <main className="flex-1 min-h-0 relative z-10 overflow-hidden px-4 sm:px-6 lg:px-8 py-3 sm:py-4">
        <div className="max-w-7xl mx-auto h-full flex flex-col overflow-hidden">
          {/* TAB 1: OVERVIEW (Balanced 2-Column Command Center, Zero Void) */}
          {activeTab === 'overview' && (
            <div className="h-full overflow-y-auto custom-scrollbar pr-1">
              <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 sm:gap-5 items-start">
                {/* Left Column (Hero Deck + 3 Quick Action Tiles) */}
                <div className="lg:col-span-7 xl:col-span-8 space-y-4">
                  <ReviewBox
                    progress={dashboard}
                    loading={loading}
                    onCreateReviewSession={handleCreateReviewSession}
                  />

                  {/* 3 Quick Game Mode Launchers (Functional, No Empty Void, Zero Fluff) */}
                  <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                    <Link
                      to="/pvp"
                      className="p-3 bg-[var(--ws-bg-surface)] border-2 border-[var(--ws-border-color)] hover:border-amber-400 pixel-notched transition-all group flex items-center justify-between"
                    >
                      <div className="flex items-center gap-2.5 min-w-0">
                        <div className="p-2 bg-amber-500/10 text-amber-500 rounded-none shrink-0 border border-amber-500/30">
                          <Swords className="w-4 h-4" />
                        </div>
                        <div className="min-w-0">
                          <span className="font-pixel text-xs text-[var(--ws-text-primary)] group-hover:text-amber-500 block truncate">
                            Đấu Trường
                          </span>
                          <span className="text-[11px] text-[var(--ws-text-secondary)] block truncate">
                            PvP & Gym
                          </span>
                        </div>
                      </div>
                      <ChevronRight className="w-3.5 h-3.5 text-[var(--ws-text-muted)] group-hover:text-amber-500 shrink-0" />
                    </Link>

                    <Link
                      to="/vocabularySet"
                      className="p-3 bg-[var(--ws-bg-surface)] border-2 border-[var(--ws-border-color)] hover:border-cyan-400 pixel-notched transition-all group flex items-center justify-between"
                    >
                      <div className="flex items-center gap-2.5 min-w-0">
                        <div className="p-2 bg-cyan-500/10 text-cyan-500 rounded-none shrink-0 border border-cyan-500/30">
                          <BookOpen className="w-4 h-4" />
                        </div>
                        <div className="min-w-0">
                          <span className="font-pixel text-xs text-[var(--ws-text-primary)] group-hover:text-cyan-500 block truncate">
                            Bộ Từ Vựng
                          </span>
                          <span className="text-[11px] text-[var(--ws-text-secondary)] block truncate">
                            Khám phá mới
                          </span>
                        </div>
                      </div>
                      <ChevronRight className="w-3.5 h-3.5 text-[var(--ws-text-muted)] group-hover:text-cyan-500 shrink-0" />
                    </Link>

                    <Link
                      to="/pets"
                      className="p-3 bg-[var(--ws-bg-surface)] border-2 border-[var(--ws-border-color)] hover:border-purple-400 pixel-notched transition-all group flex items-center justify-between"
                    >
                      <div className="flex items-center gap-2.5 min-w-0">
                        <div className="p-2 bg-purple-500/10 text-purple-500 rounded-none shrink-0 border border-purple-500/30">
                          <PawPrint className="w-4 h-4" />
                        </div>
                        <div className="min-w-0">
                          <span className="font-pixel text-xs text-[var(--ws-text-primary)] group-hover:text-purple-500 block truncate">
                            Kho Thú Cưng
                          </span>
                          <span className="text-[11px] text-[var(--ws-text-secondary)] block truncate">
                            Đồng hành
                          </span>
                        </div>
                      </div>
                      <ChevronRight className="w-3.5 h-3.5 text-[var(--ws-text-muted)] group-hover:text-purple-500 shrink-0" />
                    </Link>
                  </div>
                </div>

                {/* Right Column (Trainer Profile + Daily Quests) */}
                <div className="lg:col-span-5 xl:col-span-4 space-y-4">
                  <ProfileCard />
                  <QuestList />
                </div>
              </div>
            </div>
          )}

          {/* TAB 2: SRS STATS */}
          {activeTab === 'srs' && (
            <div className="h-full overflow-y-auto custom-scrollbar pr-1">
              <div className="max-w-4xl mx-auto">
                <SrsStatsDashboard progress={dashboard} />
              </div>
            </div>
          )}

          {/* TAB 3: STRUGGLE WORDS */}
          {activeTab === 'struggle' && (
            <div className="h-full overflow-y-auto custom-scrollbar pr-1">
              <div className="max-w-3xl mx-auto">
                <StruggleWordsBox
                  struggleWords={dashboard?.struggleWords || []}
                  onCreateReviewSession={handleCreateReviewSession}
                />
              </div>
            </div>
          )}

          {/* TAB 4: PRONUNCIATION */}
          {activeTab === 'pronunciation' && (
            <div className="h-full overflow-y-auto custom-scrollbar pr-1">
              <div className="max-w-3xl mx-auto">
                <PronunciationWidget />
              </div>
            </div>
          )}

          {/* TAB 5: DAILY QUESTS */}
          {activeTab === 'quests' && (
            <div className="h-full overflow-y-auto custom-scrollbar pr-1">
              <div className="max-w-3xl mx-auto">
                <QuestList />
              </div>
            </div>
          )}
        </div>
      </main>
    </div>
  );
};

export default UserDashboard;
