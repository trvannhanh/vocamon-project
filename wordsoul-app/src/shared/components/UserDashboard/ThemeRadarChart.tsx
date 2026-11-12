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
import { useTranslation } from 'react-i18next';
import type { ThemePreferenceDto } from '../../../types/UserDto';
import { useSettings } from '../../../store/SettingsContext';
import { translateTheme } from '../../utils/i18nBridge';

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
  const { t } = useTranslation('dashboard');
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
          {t('radar.title')}
        </h3>
        <p className="font-sans text-xs text-center py-5 leading-relaxed" style={{ color: 'var(--ws-ink-muted)' }}>
          {t('radar.need_more')}
        </p>
      </div>
    );
  }

  const labels = preferences.map(
    (p) => `${themeEmoji[p.theme] ?? '📚'} ${translateTheme(p.theme)}`,
  );
  const values = preferences.map((p) => p.completedSessionsCount);
  const maxVal = Math.max(...values, 1);

  const data = {
    labels,
    datasets: [
      {
        label: t('radar.dataset_label'),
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
            t('radar.tooltip_sessions', { count: ctx.parsed.r }),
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
        {t('radar.title')}
      </h3>
      <p className="font-sans text-xs mb-3 mt-2" style={{ color: 'var(--ws-ink-muted)' }}>
        {t('radar.subtitle', { count: values.reduce((a, b) => a + b, 0) })}
      </p>
      <div className="max-w-xs mx-auto">
        <Radar data={data} options={options} />
      </div>
    </div>
  );
};

export default ThemeRadarChart;
