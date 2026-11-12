import { Bar } from 'react-chartjs-2';
import { useTranslation } from 'react-i18next';
import {
  Chart as ChartJS,
  CategoryScale,
  LinearScale,
  BarElement,
  Title,
  Tooltip,
  Legend,
} from 'chart.js';
import type { UserProgressDto } from '../../../types/UserDto';
import { useSettings } from '../../../store/SettingsContext';

ChartJS.register(CategoryScale, LinearScale, BarElement, Title, Tooltip, Legend);

interface StatsChartProps {
  progress: UserProgressDto | null;
}

const StatsChart: React.FC<StatsChartProps> = ({ progress }) => {
  const { t } = useTranslation('dashboard');
  const { isDarkMode } = useSettings();
  const inkColor = isDarkMode ? '#f3ead8' : '#1e232c';
  const gridColor = isDarkMode ? 'rgba(243, 234, 216, 0.14)' : 'rgba(30, 35, 44, 0.14)';
  const barBg = isDarkMode ? 'rgba(245, 158, 11, 0.75)' : 'rgba(217, 119, 6, 0.78)';
  const barBorder = isDarkMode ? '#f59e0b' : '#b45309';

  return (
    <div className="ledger-box p-4 sm:p-5">
      <h3
        className="font-pixel text-sm sm:text-base font-bold mb-3 pb-2 border-b"
        style={{ color: 'var(--ws-brass)', borderColor: 'var(--ws-border-soft)' }}
      >
        {t('stats_chart.title')}
      </h3>
      {progress && (
        <div className="h-52">
          <Bar
            data={{
              labels: progress.vocabularyStats.map((s) => `Lv ${s.level}`),
              datasets: [
                {
                  label: t('stats_chart.dataset_label'),
                  data: progress.vocabularyStats.map((s) => s.count),
                  backgroundColor: barBg,
                  borderColor: barBorder,
                  borderWidth: 2,
                },
              ],
            }}
            options={{
              responsive: true,
              maintainAspectRatio: false,
              plugins: {
                legend: { display: false },
                title: { display: false },
              },
              scales: {
                y: {
                  beginAtZero: true,
                  ticks: {
                    stepSize: 1,
                    color: inkColor,
                    font: { family: "'Noto Sans', sans-serif", size: 11 },
                  },
                  grid: { color: gridColor },
                },
                x: {
                  ticks: {
                    color: inkColor,
                    font: { family: "'Noto Sans', sans-serif", size: 11 },
                  },
                  grid: { display: false },
                },
              },
            }}
          />
        </div>
      )}
    </div>
  );
};

export default StatsChart;
