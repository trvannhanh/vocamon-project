import {
  Chart as ChartJS,
  RadialLinearScale,
  PointElement,
  LineElement,
  Filler,
  Tooltip,
  Legend,
} from 'chart.js';
import { Radar } from 'react-chartjs-2';
import type { ThemePreferenceDto } from '../../../types/UserDto';
import { useSettings } from '../../../store/SettingsContext';

ChartJS.register(RadialLinearScale, PointElement, LineElement, Filler, Tooltip, Legend);

const themeEmoji: Record<string, string> = {
  DailyLife: '🏠',
  Nature: '🌿',
  Weather: '❄️',
  Food: '🍜',
  Technology: '⚡',
  Travel: '✈️',
  Health: '💖',
  Sports: '🥊',
  Business: '⚙️',
  Science: '🔮',
  Art: '🐉',
  Mystery: '👻',
  Dark: '🌑',
  Custom: '🔥',
  Challenge: '🪨',
  Poison: '☠️',
};

interface ThemeRadarChartProps {
  preferences: ThemePreferenceDto[];
}

const ThemeRadarChart: React.FC<ThemeRadarChartProps> = ({ preferences }) => {
  const { isDarkMode } = useSettings();
  const inkColor = isDarkMode ? '#f3ead8' : '#1e232c';
  const mutedColor = isDarkMode ? '#a8a095' : '#57606f';
  const gridColor = isDarkMode ? 'rgba(243, 234, 216, 0.14)' : 'rgba(30, 35, 44, 0.14)';
  const accentColor = isDarkMode ? '#f59e0b' : '#b45309';

  if (preferences.length < 2) {
    return (
      <div className="ledger-box p-4 sm:p-5">
        <h3
          className="font-pixel text-sm sm:text-base font-bold mb-2 pb-2 border-b"
          style={{ color: 'var(--ws-brass)', borderColor: 'var(--ws-border-soft)' }}
        >
          Chủ đề ưu tiên
        </h3>
        <p className="font-sans text-xs text-center py-5 leading-relaxed" style={{ color: 'var(--ws-ink-muted)' }}>
          Hoàn thành thêm ít nhất 2 chủ đề khác nhau để hiển thị biểu đồ phân bố.
        </p>
      </div>
    );
  }

  const labels = preferences.map(
    (p) => `${themeEmoji[p.theme] ?? '📚'} ${p.theme}`,
  );
  const values = preferences.map((p) => p.completedSessionsCount);
  const maxVal = Math.max(...values, 1);

  const data = {
    labels,
    datasets: [
      {
        label: 'Phiên đã hoàn thành',
        data: values,
        backgroundColor: isDarkMode ? 'rgba(245, 158, 11, 0.22)' : 'rgba(217, 119, 6, 0.18)',
        borderColor: accentColor,
        pointBackgroundColor: accentColor,
        pointBorderColor: inkColor,
        pointHoverBackgroundColor: inkColor,
        pointHoverBorderColor: accentColor,
        borderWidth: 2,
      },
    ],
  };

  const options = {
    responsive: true,
    maintainAspectRatio: true,
    plugins: {
      legend: { display: false },
      tooltip: {
        callbacks: {
          label: (ctx: { parsed: { r: number } }) =>
            ` ${ctx.parsed.r} phiên hoàn thành`,
        },
      },
    },
    scales: {
      r: {
        min: 0,
        max: maxVal + 1,
        ticks: {
          stepSize: 1,
          color: mutedColor,
          font: { family: "'Noto Sans', sans-serif", size: 10 },
          backdropColor: 'transparent',
        },
        grid: { color: gridColor },
        angleLines: { color: gridColor },
        pointLabels: {
          color: inkColor,
          font: { family: "'Noto Sans', sans-serif", size: 11 },
        },
      },
    },
  };

  return (
    <div className="ledger-box p-4 sm:p-5">
      <h3
        className="font-pixel text-sm sm:text-base font-bold mb-1 pb-2 border-b"
        style={{ color: 'var(--ws-brass)', borderColor: 'var(--ws-border-soft)' }}
      >
        Chủ đề ưu tiên
      </h3>
      <p className="font-sans text-xs mb-3 mt-2" style={{ color: 'var(--ws-ink-muted)' }}>
        Dựa trên {values.reduce((a, b) => a + b, 0)} phiên học đã hoàn thành
      </p>
      <div className="max-w-xs mx-auto">
        <Radar data={data} options={options} />
      </div>
    </div>
  );
};

export default ThemeRadarChart;
