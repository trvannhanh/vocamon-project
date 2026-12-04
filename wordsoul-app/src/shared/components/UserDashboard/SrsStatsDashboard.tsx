import React from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useSettings } from '../../../store/SettingsContext';
import { Doughnut, Bar } from 'react-chartjs-2';
import {
  Chart as ChartJS,
  CategoryScale,
  LinearScale,
  BarElement,
  ArcElement,
  Title,
  Tooltip,
  Legend,
  type TooltipItem,
} from 'chart.js';
import type { UserProgressDto } from '../../../types/UserDto';

ChartJS.register(CategoryScale, LinearScale, BarElement, ArcElement, Title, Tooltip, Legend);

interface SrsStatsDashboardProps {
  progress: UserProgressDto | null;
}

const STATE_COLORS: Record<string, string> = {
  New: 'rgba(148, 163, 184, 0.8)',
  Learning: 'rgba(96, 165, 250, 0.8)',
  Review: 'rgba(251, 146, 60, 0.8)',
  Mastered: 'rgba(52, 211, 153, 0.8)',
  Relearning: 'rgba(248, 113, 113, 0.8)',
};

const SrsStatsDashboard: React.FC<SrsStatsDashboardProps> = ({ progress }) => {
  const { t } = useTranslation('dashboard');
  const { isDarkMode } = useSettings();
  const chartTextColor = isDarkMode ? '#f3ead8' : '#1e232c';
  const chartGridColor = isDarkMode ? 'rgba(243, 234, 216, 0.14)' : 'rgba(30, 35, 44, 0.14)';
  const chartSliceBorder = isDarkMode ? '#14171f' : '#efe3c6';

  const getStateLabel = (state: string) => {
    const key = `srs.states.${state}`;
    const res = t(key as 'srs.states.New');
    return res !== key ? res : state;
  };

  const getLevelLabel = (level: number) => {
    const key = `srs.levels.${level}`;
    const res = t(key as 'srs.levels.0');
    return res !== key ? res : t('srs.level_fallback', { level });
  };

  if (!progress) {
    return (
      <div className="ledger-box p-4 sm:p-5 animate-pulse">
        <p className="font-sans text-xs text-center" style={{ color: 'var(--ws-ink-muted)' }}>{t('srs.loading')}</p>
      </div>
    );
  }

  const memoryStateStats = progress.memoryStateStats || [];
  const weeklyActivities = progress.weeklyActivities || [];
  const retentionRate = progress.retentionRate ?? 0;
  const averageEstimatedRetrievability =
    progress.averageEstimatedRetrievability ?? retentionRate;
  const averageRecallSpeed = progress.averageRecallSpeed ?? 0;

  // Hỗ trợ hạ cấp mượt mà (Graceful Degradation): Nếu chưa thể lấy được dữ liệu SRS nâng cao
  // (do DLL backend bị lock chưa khởi động lại), ta đếm tổng số từ và lấy dữ liệu vẽ chart từ vocabularyStats cũ.
  const hasSRSData = memoryStateStats.length > 0;
  const totalWords = hasSRSData
    ? memoryStateStats.reduce((a, b) => a + b.count, 0)
    : (progress.vocabularyStats || []).reduce((a, b) => a + b.count, 0);

  if (totalWords === 0) {
    return (
      <div className="ledger-box p-4 sm:p-5 text-center space-y-4">
        <h3
          className="font-pixel text-sm sm:text-base font-bold border-b pb-2 text-left"
          style={{ color: 'var(--ws-brass)', borderColor: 'var(--ws-border-soft)' }}
        >
          {t('srs.title')}
        </h3>
        <div className="py-5 flex flex-col items-center">
          <p className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-ink)' }}>{t('srs.empty_title')}</p>
          <p className="font-sans text-xs mt-2 max-w-sm leading-relaxed" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('srs.empty_desc')}
          </p>
          <Link to="/vocabularySet" className="mt-4">
            <button
              type="button"
              className="px-4 py-2 font-pixel text-xs font-bold border-2 cursor-pointer"
              style={{
                backgroundColor: 'var(--ws-amber)',
                borderColor: 'var(--ws-border)',
                color: '#14171f',
              }}
            >
              {t('srs.open_codex')}
            </button>
          </Link>
        </div>
      </div>
    );
  }

  // 1. Doughnut chart configuration (Memory States or Level stats fallback)
  const chartLabels = hasSRSData
    ? memoryStateStats.map((s) => getStateLabel(s.state))
    : (progress.vocabularyStats || []).map((s) => getLevelLabel(s.level));

  const chartData = hasSRSData
    ? memoryStateStats.map((s) => s.count)
    : (progress.vocabularyStats || []).map((s) => s.count);

  const chartColors = hasSRSData
    ? memoryStateStats.map((s) => STATE_COLORS[s.state] || '#fff')
    : ['rgba(148, 163, 184, 0.8)', 'rgba(96, 165, 250, 0.8)', 'rgba(251, 146, 60, 0.8)', 'rgba(52, 211, 153, 0.8)', 'rgba(248, 113, 113, 0.8)'];

  const doughnutData = {
    labels: chartLabels,
    datasets: [
      {
        data: chartData,
        backgroundColor: chartColors,
        borderColor: chartSliceBorder,
        borderWidth: 2,
      },
    ],
  };

  const doughnutOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        position: 'bottom' as const,
        labels: {
          color: chartTextColor,
          font: { family: "'Noto Sans', sans-serif", size: 11 },
          padding: 10,
        },
      },
      tooltip: {
        callbacks: {
          label: (ctx: TooltipItem<'doughnut'>) => String(ctx.raw) + t('srs.tooltip_word_suffix'),
        },
      },
    },
    cutout: '65%',
  };

  // 2. Bar chart configuration (Weekly Review Activity)
  const barData = {
    labels: weeklyActivities.map((a) => a.dateLabel),
    datasets: [
      {
        label: t('srs.weekly_dataset'),
        data: weeklyActivities.map((a) => a.count),
        backgroundColor: isDarkMode ? 'rgba(245, 158, 11, 0.78)' : 'rgba(217, 119, 6, 0.78)',
        borderColor: isDarkMode ? '#f59e0b' : '#b45309',
        borderWidth: 1.5,
      },
    ],
  };

  const barOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { display: false },
    },
    scales: {
      y: {
        beginAtZero: true,
        ticks: {
          stepSize: 1,
          color: chartTextColor,
          font: { family: "'Noto Sans', sans-serif", size: 11 },
        },
        grid: { color: chartGridColor },
      },
      x: {
        ticks: {
          color: chartTextColor,
          font: { family: "'Noto Sans', sans-serif", size: 11 },
        },
        grid: { display: false },
      },
    },
  };

  return (
    <div className="ledger-box p-2.5 md:p-5 space-y-3 md:space-y-5 min-w-0 overflow-hidden">
      <h3
        className="hidden md:block font-pixel text-sm sm:text-base font-bold border-b pb-2"
        style={{ color: 'var(--ws-brass)', borderColor: 'var(--ws-border-soft)' }}
      >
        {t('srs.title')}
      </h3>

      {/* Top row: Memory distribution circle vs Statistics text cards */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-3 md:gap-5 items-center min-w-0">
        {/* Doughnut Chart representing memory segments */}
        <div className="relative flex flex-col items-center min-w-0 w-full overflow-hidden">
          <div className="w-full h-36 md:h-48 min-w-0">
            <Doughnut data={doughnutData} options={doughnutOptions} />
          </div>
          {/* Centered count label inside the doughnut hole */}
          <div className="absolute top-[36%] md:top-[38%] left-1/2 -translate-y-1/2 -translate-x-1/2 flex flex-col items-center pointer-events-none">
            <span className="font-mono text-sm md:text-base font-bold tabular-nums" style={{ color: 'var(--ws-brass)' }}>{totalWords}</span>
            <span className="font-sans text-[11px] md:text-xs" style={{ color: 'var(--ws-ink-muted)' }}>{t('srs.total_words_label')}</span>
          </div>
        </div>

        {/* Cognitive Metric Cards: compact 3-column strip on Mobile, stacked cards with details on Desktop */}
        <div className="grid grid-cols-3 md:grid-cols-1 gap-1.5 md:gap-3 min-w-0 w-full">
          {/* Memory Freshness card */}
          <div
            className="p-1.5 md:p-3 border text-center md:text-left min-w-0 overflow-hidden"
            style={{
              backgroundColor: 'var(--ws-paper-alt)',
              borderColor: 'var(--ws-border-soft)',
            }}
          >
            <span className="font-pixel text-[10px] md:text-xs font-bold block uppercase truncate" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('srs.freshness_label')}
            </span>
            <div className="flex items-baseline justify-center md:justify-start gap-1.5 mt-0.5 md:mt-1">
              <span
                className="font-mono text-sm md:text-lg font-bold tabular-nums"
                style={{
                  color:
                    averageEstimatedRetrievability >= 85
                      ? 'var(--ws-emerald)'
                      : averageEstimatedRetrievability >= 65
                        ? 'var(--ws-brass)'
                        : 'var(--ws-crimson)',
                }}
              >
                {averageEstimatedRetrievability}%
              </span>
            </div>
            <p className="hidden md:block font-sans text-xs sm:text-sm mt-1 leading-snug" style={{ color: 'var(--ws-ink-muted)' }}>
              {averageEstimatedRetrievability >= 80
                ? t('srs.freshness_good')
                : t('srs.freshness_need_review')}
            </p>
          </div>

          {/* Retention score card */}
          <div
            className="p-1.5 md:p-3 border text-center md:text-left min-w-0 overflow-hidden"
            style={{
              backgroundColor: 'var(--ws-paper-alt)',
              borderColor: 'var(--ws-border-soft)',
            }}
          >
            <span className="font-pixel text-[10px] md:text-xs font-bold block uppercase truncate" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('srs.retention_label')}
            </span>
            <div className="flex items-baseline justify-center md:justify-start gap-1.5 mt-0.5 md:mt-1">
              <span className="font-mono text-sm md:text-lg font-bold tabular-nums" style={{ color: 'var(--ws-emerald)' }}>
                {retentionRate}%
              </span>
            </div>
            <p className="hidden md:block font-sans text-xs sm:text-sm mt-1 leading-snug" style={{ color: 'var(--ws-ink-muted)' }}>
              {retentionRate > 85
                ? t('srs.retention_good')
                : t('srs.retention_need_review')}
            </p>
          </div>

          {/* Recall response time card */}
          <div
            className="p-1.5 md:p-3 border text-center md:text-left min-w-0 overflow-hidden"
            style={{
              backgroundColor: 'var(--ws-paper-alt)',
              borderColor: 'var(--ws-border-soft)',
            }}
          >
            <span className="font-pixel text-[10px] md:text-xs font-bold block uppercase truncate" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('srs.speed_label')}
            </span>
            <div className="flex items-baseline justify-center md:justify-start gap-1 mt-0.5 md:mt-1">
              <span className="font-mono text-sm md:text-lg font-bold tabular-nums" style={{ color: 'var(--ws-soul)' }}>
                {averageRecallSpeed}s
              </span>
              <span className="hidden md:inline font-sans text-xs" style={{ color: 'var(--ws-ink-muted)' }}>{t('srs.seconds_unit')}</span>
            </div>
            <p className="hidden md:block font-sans text-xs sm:text-sm mt-1 leading-snug" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('srs.speed_desc')}
            </p>
          </div>
        </div>
      </div>

      {/* Bottom Section: Weekly review activity frequency */}
      <div className="border-t pt-2.5 md:pt-4 min-w-0 overflow-hidden" style={{ borderColor: 'var(--ws-border-soft)' }}>
        <h4 className="font-pixel text-xs md:text-sm font-bold mb-1.5 md:mb-2" style={{ color: 'var(--ws-ink)' }}>
          {t('srs.weekly_title')}
        </h4>
        <div className="w-full h-28 md:h-36 min-w-0">
          <Bar data={barData} options={barOptions} />
        </div>
      </div>
    </div>
  );
};

export default SrsStatsDashboard;
