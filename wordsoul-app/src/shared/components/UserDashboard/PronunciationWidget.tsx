import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { fetchPronunciationStats, fetchPronunciationTrend } from '../../../services/pronunciation';
import type { PronunciationStatsDto, PronunciationTrendDto } from '../../../services/pronunciation';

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
    <div className="ledger-box p-4 sm:p-5 space-y-4 relative overflow-hidden">

      {/* Header */}
      <div
        className="flex items-center justify-between pb-2 border-b"
        style={{ borderColor: 'var(--ws-border-soft)' }}
      >
        <div className="flex items-center gap-2.5">
          <div
            className="w-8 h-8 flex items-center justify-center text-base border"
            style={{
              backgroundColor: 'var(--ws-paper-alt)',
              borderColor: 'var(--ws-border-soft)',
            }}
          >
            🎙️
          </div>
          <div>
            <h3 className="font-pixel text-base font-bold" style={{ color: 'var(--ws-soul)' }}>
              {t('pronunciation_widget.title')}
            </h3>
            <p className="font-sans text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('pronunciation_widget.subtitle')}
            </p>
          </div>
        </div>
      </div>

      {/* Stats row */}
      {cohort ? (
        <div className="grid grid-cols-3 gap-2">
          {[
            { label: t('pronunciation_widget.total_attempts'), val: cohort.totalAttempts.toString() },
            { label: t('pronunciation_widget.perfect'), val: cohort.perfectCount.toString() },
            { label: t('pronunciation_widget.rate'), val: `${cohort.perfectRate.toFixed(0)}%` },
          ].map(({ label, val }) => (
            <div
              key={label}
              className="p-2 text-center border"
              style={{
                backgroundColor: 'var(--ws-paper-alt)',
                borderColor: 'var(--ws-border-soft)',
              }}
            >
              <p className="font-sans text-xs mb-0.5" style={{ color: 'var(--ws-ink-muted)' }}>{label}</p>
              <p className="font-mono text-base font-bold" style={{ color: ACCENT }}>{val}</p>
            </div>
          ))}
        </div>
      ) : (
        <p className="font-sans text-sm" style={{ color: 'var(--ws-ink-muted)' }}>
          {t('pronunciation_widget.empty')}
        </p>
      )}

      {cohort && (
        <p className="font-sans text-xs sm:text-sm" style={{ color: 'var(--ws-ink-muted)' }}>
          {cohort.targetAccent} · {cohort.policyVersion}
          {cohort.sampleState === 'Limited' &&
            ` · ${t('pronunciation_widget.limited_sample', { count: cohort.totalAttempts, min: cohort.minimumReliableSampleSize })}`}
        </p>
      )}

      {latestTrendSegment && latestTrendSegment.points.length > 0 && (
        <div className="space-y-2" aria-label={t('pronunciation_widget.trend_aria')}>
          <div className="flex justify-between font-sans text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
            <span>{t('pronunciation_widget.trend_window', { days: trend?.windowDays })}</span>
            <span>{latestTrendSegment.targetAccent} · {latestTrendSegment.policyVersion}</span>
          </div>
          <div className="h-12 flex items-end gap-1" role="img" aria-label={t('pronunciation_widget.chart_aria')}>
            {latestTrendSegment.points.slice(-7).map(point => (
              <div
                key={point.dateUtc}
                className="flex-1"
                title={`${point.dateUtc.slice(0, 10)}: ${point.averagePronunciationScore.toFixed(1)}`}
                style={{
                  height: `${Math.max(4, point.averagePronunciationScore)}%`,
                  backgroundColor: ACCENT,
                  opacity: 0.75,
                }}
              />
            ))}
          </div>
          {trend && trend.boundaries.length > 0 && (
            <p className="font-sans text-xs" style={{ color: 'var(--ws-brass)' }}>
              {t('pronunciation_widget.policy_split', { segments: trend.segments.length })}
            </p>
          )}
        </div>
      )}

      {/* Perfect rate bar */}
      {cohort && (
        <div>
          <div className="flex justify-between font-pixel text-xs mb-1.5" style={{ color: 'var(--ws-ink-muted)' }}>
            <span>{t('pronunciation_widget.perfect_rate')}</span>
            <span className="font-mono font-bold" style={{ color: ACCENT }}>{cohort.perfectRate.toFixed(1)}%</span>
          </div>
          <div
            className="h-2 overflow-hidden border"
            style={{
              backgroundColor: 'var(--ws-bg-inset)',
              borderColor: 'var(--ws-border-soft)',
            }}
          >
            <div
              className="h-full transition-all duration-700"
              style={{
                width: `${cohort.perfectRate}%`,
                backgroundColor: ACCENT,
              }}
            />
          </div>
        </div>
      )}

      {/* CTA Button */}
      <button
        type="button"
        onClick={() => navigate('/pronunciation')}
        className="w-full py-2.5 px-4 font-pixel text-xs sm:text-sm font-bold border-2 cursor-pointer transition-colors"
        style={{
          backgroundColor: 'var(--ws-soul)',
          borderColor: 'var(--ws-border)',
          color: '#ffffff',
        }}
      >
        {cohort ? t('pronunciation_widget.continue_btn') : t('pronunciation_widget.start_btn')}
      </button>
    </div>
  );
}
