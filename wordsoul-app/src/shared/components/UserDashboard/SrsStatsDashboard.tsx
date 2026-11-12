import React from 'react';
import { Link } from 'react-router-dom';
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

const STATE_LABELS: Record<string, string> = {
  New: 'Mới học',
  Learning: 'Làm quen',
  Review: 'Ghi nhớ',
  Mastered: 'Khắc sâu',
  Relearning: 'Cần ôn lại',
};

const STATE_COLORS: Record<string, string> = {
  New: 'rgba(148, 163, 184, 0.8)',
  Learning: 'rgba(96, 165, 250, 0.8)',
  Review: 'rgba(251, 146, 60, 0.8)',
  Mastered: 'rgba(52, 211, 153, 0.8)',
  Relearning: 'rgba(248, 113, 113, 0.8)',
};

const LEVEL_LABELS: Record<number, string> = {
  0: 'Mới học',
  1: 'Làm quen',
  2: 'Ghi nhớ',
  3: 'Thành thạo',
  4: 'Khắc sâu',
};

const SrsStatsDashboard: React.FC<SrsStatsDashboardProps> = ({ progress }) => {
  const { isDarkMode } = useSettings();
  const chartTextColor = isDarkMode ? '#f3ead8' : '#1e232c';
  const chartGridColor = isDarkMode ? 'rgba(243, 234, 216, 0.14)' : 'rgba(30, 35, 44, 0.14)';
  const chartSliceBorder = isDarkMode ? '#14171f' : '#efe3c6';

  if (!progress) {
    return (
      <div className="ledger-box p-4 sm:p-5 animate-pulse">
        <p className="font-sans text-xs text-center" style={{ color: 'var(--ws-ink-muted)' }}>Đang tải dữ liệu học...</p>
      </div>
    );
  }

  const memoryStateStats = progress.memoryStateStats || [];
  const weeklyActivities = progress.weeklyActivities || [];
  const retentionRate = progress.retentionRate ?? 0;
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
          Tiến trình học tập (SRS)
        </h3>
        <div className="py-5 flex flex-col items-center">
          <p className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-ink)' }}>CHƯA CÓ TIẾN TRÌNH HỌC TẬP</p>
          <p className="font-sans text-xs mt-2 max-w-sm leading-relaxed" style={{ color: 'var(--ws-ink-muted)' }}>
            Hệ thống lặp lại ngắt quãng SM-2 ghi nhận độ ổn định từng từ và tốc độ phản xạ sau mỗi phiên học.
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
              Mở Cổ thư từ vựng
            </button>
          </Link>
        </div>
      </div>
    );
  }

  // 1. Doughnut chart configuration (Memory States or Level stats fallback)
  const chartLabels = hasSRSData
    ? memoryStateStats.map((s) => STATE_LABELS[s.state] || s.state)
    : (progress.vocabularyStats || []).map((s) => LEVEL_LABELS[s.level] || `Cấp độ ${s.level} 🎓`);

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
          label: (ctx: TooltipItem<'doughnut'>) => String(ctx.raw) + ' từ',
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
        label: 'Số từ đã ôn',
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
    <div className="ledger-box p-4 sm:p-5 space-y-5">
      <h3
        className="font-pixel text-sm sm:text-base font-bold border-b pb-2"
        style={{ color: 'var(--ws-brass)', borderColor: 'var(--ws-border-soft)' }}
      >
        Tiến trình học tập (SRS)
      </h3>

      {/* Top row: Memory distribution circle vs Statistics text cards */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-5 items-center">
        {/* Doughnut Chart representing memory segments */}
        <div className="relative flex flex-col items-center">
          <div className="w-full h-44 sm:h-48">
            <Doughnut data={doughnutData} options={doughnutOptions} />
          </div>
          {/* Centered count label inside the doughnut hole */}
          <div className="absolute top-[38%] left-1/2 -translate-y-1/2 -translate-x-1/2 flex flex-col items-center pointer-events-none">
            <span className="font-mono text-sm font-bold" style={{ color: 'var(--ws-brass)' }}>{totalWords}</span>
            <span className="font-sans text-[10px]" style={{ color: 'var(--ws-ink-muted)' }}>Từ học</span>
          </div>
        </div>

        {/* Cognitive Metric Cards */}
        <div className="grid grid-cols-2 md:grid-cols-1 gap-3">
          {/* Retention score card */}
          <div
            className="p-3 border"
            style={{
              backgroundColor: 'var(--ws-paper-alt)',
              borderColor: 'var(--ws-border-soft)',
            }}
          >
            <span className="font-pixel text-[10px] font-bold block uppercase" style={{ color: 'var(--ws-ink-muted)' }}>
              Tỉ lệ ghi nhớ
            </span>
            <div className="flex items-baseline gap-2 mt-1">
              <span className="font-mono text-base font-bold" style={{ color: 'var(--ws-emerald)' }}>
                {retentionRate}%
              </span>
              <span className="font-mono text-[10px]" style={{ color: 'var(--ws-ink-muted)' }}>SM-2</span>
            </div>
            <p className="font-sans text-[11px] mt-1 leading-snug" style={{ color: 'var(--ws-ink-muted)' }}>
              {retentionRate > 85
                ? 'Độ giữ chân từ ổn định.'
                : 'Cần ôn tập đúng hạn để cải thiện.'}
            </p>
          </div>

          {/* Recall response time card */}
          <div
            className="p-3 border"
            style={{
              backgroundColor: 'var(--ws-paper-alt)',
              borderColor: 'var(--ws-border-soft)',
            }}
          >
            <span className="font-pixel text-[10px] font-bold block uppercase" style={{ color: 'var(--ws-ink-muted)' }}>
              Tốc độ phản xạ
            </span>
            <div className="flex items-baseline gap-2 mt-1">
              <span className="font-mono text-base font-bold" style={{ color: 'var(--ws-soul)' }}>
                {averageRecallSpeed}s
              </span>
              <span className="font-sans text-[10px]" style={{ color: 'var(--ws-ink-muted)' }}>giây</span>
            </div>
            <p className="font-sans text-[11px] mt-1 leading-snug" style={{ color: 'var(--ws-ink-muted)' }}>
              Thời gian trung bình để đưa ra đáp án.
            </p>
          </div>
        </div>
      </div>

      {/* Bottom Section: Weekly review activity frequency */}
      <div className="border-t pt-4" style={{ borderColor: 'var(--ws-border-soft)' }}>
        <h4 className="font-pixel text-xs font-bold mb-2" style={{ color: 'var(--ws-ink)' }}>
          Tần suất ôn tập (7 ngày qua)
        </h4>
        <div className="w-full h-36">
          <Bar data={barData} options={barOptions} />
        </div>
      </div>
    </div>
  );
};

export default SrsStatsDashboard;
