import React, { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { BarChart3, AlertTriangle, Mic, Sparkles } from 'lucide-react';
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
import { SoulBadge } from '../shared/components/soul-ui/SoulBadge';

const dashboardParticles = Array.from({ length: 20 }, (_, index) => ({
  id: index,
  left: `${(index * 37) % 100}%`,
  top: `${(index * 53) % 100}%`,
  size: 1 + (index % 2),
  delay: `${(index % 7) * 0.45}s`,
  duration: `${3 + (index % 5) * 0.35}s`,
}));

const UserDashboard: React.FC = () => {
  const [dashboard, setDashboard] = useState<UserProgressDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [activeDeskTab, setActiveDeskTab] = useState<'srs' | 'struggle' | 'pronunciation'>('srs');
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
      <div className="min-h-screen bg-[var(--ws-bg-canvas)] text-white flex items-center justify-center font-pixel p-4">
        <div className="text-center space-y-3">
          <div className="text-3xl animate-bounce">⚔️</div>
          <div className="text-amber-400 text-lg">Đang kết nối trung tâm huấn luyện...</div>
          <div className="text-xs text-slate-400 font-mono">WordSoul Command Center</div>
        </div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="min-h-screen bg-[var(--ws-bg-canvas)] text-white flex items-center justify-center font-pixel p-4">
        <div className="pixel-frame-raised p-6 max-w-md text-center space-y-4">
          <div className="text-red-400 text-sm leading-relaxed">{error}</div>
          <SoulButton variant="amber" onClick={() => window.location.reload()}>
            Thử lại
          </SoulButton>
        </div>
      </div>
    );
  }

  const struggleCount = dashboard?.struggleWords?.length ?? 0;

  return (
    <div className="min-h-screen bg-[var(--ws-bg-canvas)] text-[var(--ws-text-primary)] font-sans relative overflow-x-hidden">
      {/* Ambient background glow & atmospheric particles */}
      <div className="pointer-events-none absolute inset-0 overflow-hidden">
        <div className="absolute top-1/4 left-1/2 -translate-x-1/2 w-[800px] h-[500px] bg-cyan-900/10 blur-[140px] pointer-events-none" />
        {dashboardParticles.map((particle) => (
          <span
            key={particle.id}
            className="absolute rounded-none bg-amber-400/50 shadow-[0_0_6px_rgba(251,191,36,0.5)] animate-pulse"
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

      {/* Main Command Center Container */}
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 pt-6 sm:pt-10 pb-16 relative z-10 space-y-8">
        {/* Top Command Banner */}
        <div className="flex flex-wrap items-center justify-between gap-4 pb-4 border-b border-slate-800">
          <div>
            <div className="flex items-center gap-2 mb-1">
              <span className="font-pixel text-xs text-amber-400 tracking-wider uppercase">
                Bảng Điều Khiển Học Tập
              </span>
              <span className="text-slate-600">•</span>
              <span className="text-xs text-slate-300 font-mono">Phiên bản mới 2.0</span>
            </div>
            <h1 className="font-pixel text-xl sm:text-2xl text-white tracking-wide">
              TRUNG TÂM CHỈ HUY WORDSOUL
            </h1>
          </div>

          <div className="flex items-center gap-2">
            <SoulBadge variant="soul" size="md">
              <Sparkles className="w-3.5 h-3.5 text-cyan-400" />
              Sẵn Sàng Rèn Luyện
            </SoulBadge>
          </div>
        </div>

        {/* Responsive Grid: 12 Columns on Desktop */}
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-6 sm:gap-8 items-start">
          {/* =================================================================
              LEFT / PRIMARY COLUMN (8 cols): Hero Deck & Interactive Desk Tabs
             ================================================================= */}
          <div className="lg:col-span-7 xl:col-span-8 space-y-8">
            {/* 1. HERO DECK (Review Action & Active Pet Companion) */}
            <ReviewBox
              progress={dashboard}
              loading={loading}
              onCreateReviewSession={handleCreateReviewSession}
            />

            {/* 2. ANALYTICS & PRACTICE DESK (Tabs to eliminate infinite scrolling!) */}
            <div className="space-y-4">
              <div className="flex items-center justify-between gap-2">
                <h3 className="font-pixel text-sm text-amber-300 flex items-center gap-2">
                  <BarChart3 className="w-4 h-4 text-cyan-400" strokeWidth={2.5} />
                  Khu Vực Phân Tích & Rèn Luyện
                </h3>
                <span className="text-xs text-slate-400 font-sans hidden sm:inline">
                  Chuyển tab để xem chi tiết
                </span>
              </div>

              {/* SoulTabs Navigation */}
              <SoulTabs
                activeTab={activeDeskTab}
                onChange={(tabId) => setActiveDeskTab(tabId as any)}
                fullWidth
                tabs={[
                  {
                    id: 'srs',
                    label: 'SRS Thống Kê',
                    icon: <BarChart3 className="w-4 h-4" strokeWidth={2.5} />,
                  },
                  {
                    id: 'struggle',
                    label: 'Từ Cần Rèn Luyện',
                    icon: <AlertTriangle className="w-4 h-4" strokeWidth={2.5} />,
                    badge: struggleCount > 0 ? struggleCount : undefined,
                  },
                  {
                    id: 'pronunciation',
                    label: 'Luyện Phát Âm',
                    icon: <Mic className="w-4 h-4" strokeWidth={2.5} />,
                  },
                ]}
              />

              {/* Active Tab Panel */}
              <div className="transition-all duration-200">
                {activeDeskTab === 'srs' && (
                  <SrsStatsDashboard progress={dashboard} />
                )}

                {activeDeskTab === 'struggle' && dashboard && (
                  <StruggleWordsBox
                    struggleWords={dashboard.struggleWords || []}
                    onCreateReviewSession={handleCreateReviewSession}
                  />
                )}

                {activeDeskTab === 'pronunciation' && (
                  <PronunciationWidget />
                )}
              </div>
            </div>
          </div>

          {/* =================================================================
              RIGHT / SIDEBAR COLUMN (4 cols): Trainer Profile & Quests
             ================================================================= */}
          <div className="lg:col-span-5 xl:col-span-4 space-y-6">
            {/* Trainer Profile Card */}
            <ProfileCard />

            {/* Daily Quests List */}
            <QuestList />
          </div>
        </div>
      </div>
    </div>
  );
};

export default UserDashboard;
