import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { fetchPronunciationStats, fetchPronunciationTrend } from '../../../services/pronunciation';
import type { PronunciationStatsDto, PronunciationTrendDto } from '../../../services/pronunciation';
import { PixelMicIcon } from '../pixel-icons/PixelIcons';
import { SoulButton } from '../soul-ui/SoulButton';

const ACCENT = 'var(--ws-soul)';

export default function PronunciationWidget() {
  const { t } = useTranslation('dashboard');
  const navigate = useNavigate();
  const [stats, setStats] = useState<PronunciationStatsDto | null>(null);
  const [trend, setTrend] = useState<PronunciationTrendDto | null>(null);

  useEffect(() => {
    fetchPronunciationStats()
      .then(setStats)
      .catch(() => {
        // Không hiển thị lỗi — widget ẩn nhẹ nhàng
      });
    fetchPronunciationTrend(30).then(setTrend).catch(() => {
      // Thống kê tổng quan vẫn dùng được khi trend tạm thời không tải được.
    });
  }, []);

  const cohort = stats?.selectedCohort;
  const latestTrendSegment = trend?.segments.at(-1);

  return (
    <div className="specimen-mount p-2.5 md:p-5 space-y-2.5 md:space-y-4 relative overflow-hidden">

      {/* Header */}
      <div className="flex items-center justify-between pb-2 md:pb-2.5 journal-divider">
        <div className="flex items-center gap-2 md:gap-2.5 min-w-0">
          <div
            className="w-7 h-7 md:w-8 md:h-8 shrink-0 flex items-center justify-center border-2 pixel-frame-sunken"
            style={{
              backgroundColor: 'var(--ws-paper-alt)',
              borderColor: 'var(--ws-border)',
              color: ACCENT,
            }}
          >
            <PixelMicIcon size={15} />
          </div>
          <div className="min-w-0">
            <h3 className="font-pixel text-sm md:text-base font-bold truncate" style={{ color: 'var(--ws-soul)' }}>
              {t('pronunciation_widget.title')}
            </h3>
            <p className="hidden md:block font-sans text-xs truncate" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('pronunciation_widget.subtitle')}
            </p>
          </div>
        </div>
      </div>

      {/* Stats row */}
      {cohort ? (
        <div className="grid grid-cols-3 gap-1.5 md:gap-2">
          {[
            { label: t('pronunciation_widget.total_attempts'), val: cohort.totalAttempts.toString() },
            { label: t('pronunciation_widget.perfect'), val: cohort.perfectCount.toString() },
            { label: t('pronunciation_widget.rate'), val: `${cohort.perfectRate.toFixed(0)}%` },
          ].map(({ label, val }) => (
            <div
              key={label}
              className="p-1.5 md:p-2 text-center border-2 pixel-frame-sunken"
              style={{
                backgroundColor: 'var(--ws-paper-alt)',
                borderColor: 'var(--ws-border-soft)',
              }}
            >
              <p className="font-sans text-[11px] md:text-xs mb-0.5 truncate" style={{ color: 'var(--ws-ink-muted)' }}>{label}</p>
              <p className="font-mono text-sm md:text-lg font-bold tabular-nums" style={{ color: ACCENT }}>{val}</p>
            </div>
          ))}
        </div>
      ) : (
        <p className="font-sans text-sm" style={{ color: 'var(--ws-ink-muted)' }}>
          {t('pronunciation_widget.empty')}
        </p>
      )}

      {cohort && cohort.sampleState === 'Limited' && (
        <p className="font-sans text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
          {t('pronunciation_widget.limited_sample', { count: cohort.totalAttempts, min: cohort.minimumReliableSampleSize })}
        </p>
      )}

      {latestTrendSegment && latestTrendSegment.points.length > 0 && (
        <div className="space-y-2" aria-label={t('pronunciation_widget.trend_aria')}>
          <div className="flex justify-between font-sans text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
            <span>{t('pronunciation_widget.trend_window', { days: trend?.windowDays })}</span>
            <span className="font-pixel text-xs">{latestTrendSegment.targetAccent}</span>
          </div>
          <div
            className="h-12 flex items-end gap-1.5 pt-1 border-b-2"
            style={{ borderColor: 'var(--ws-border)' }}
            role="img"
            aria-label={t('pronunciation_widget.chart_aria')}
          >
            {latestTrendSegment.points.slice(-7).map(point => (
              <div
                key={point.dateUtc}
                className="flex-1 border-t-2 border-x"
                title={`${point.dateUtc.slice(0, 10)}: ${point.averagePronunciationScore.toFixed(1)}`}
                style={{
                  height: `${Math.max(8, point.averagePronunciationScore)}%`,
                  backgroundColor: ACCENT,
                  borderColor: 'var(--ws-border)',
                }}
              />
            ))}
          </div>
        </div>
      )}

      {/* Perfect rate bar */}
      {cohort && (
        <div>
          <div className="flex justify-between font-pixel text-xs mb-1.5" style={{ color: 'var(--ws-ink-muted)' }}>
            <span>{t('pronunciation_widget.perfect_rate')}</span>
            <span className="font-mono font-bold tabular-nums" style={{ color: ACCENT }}>{cohort.perfectRate.toFixed(1)}%</span>
          </div>
          <div className="pixel-bar-track h-3">
            <div
              className="pixel-bar-fill-mana"
              style={{ width: `${cohort.perfectRate}%` }}
            />
          </div>
        </div>
      )}

      {/* CTA Button */}
      <SoulButton
        type="button"
        variant="soul"
        size="md"
        fullWidth
        onClick={() => navigate('/pronunciation')}
        leftIcon={<PixelMicIcon size={15} />}
      >
        {cohort ? t('pronunciation_widget.continue_btn') : t('pronunciation_widget.start_btn')}
      </SoulButton>
    </div>
  );
}
