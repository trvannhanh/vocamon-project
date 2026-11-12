import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { fetchPronunciationStats, fetchPronunciationTrend } from '../../../services/pronunciation';
import type { PronunciationStatsDto, PronunciationTrendDto } from '../../../services/pronunciation';

const ACCENT = 'var(--ws-soul)';

export default function PronunciationWidget() {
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
            <h3 className="font-pixel text-sm sm:text-base font-bold" style={{ color: 'var(--ws-soul)' }}>
              Luyện phát âm
            </h3>
            <p className="font-sans text-[11px]" style={{ color: 'var(--ws-ink-muted)' }}>
              Pronunciation Practice
            </p>
          </div>
        </div>
      </div>

      {/* Stats row */}
      {cohort ? (
        <div className="grid grid-cols-3 gap-2">
          {[
            { label: 'Tổng lần', val: cohort.totalAttempts.toString() },
            { label: 'Chuẩn', val: cohort.perfectCount.toString() },
            { label: 'Tỉ lệ', val: `${cohort.perfectRate.toFixed(0)}%` },
          ].map(({ label, val }) => (
            <div
              key={label}
              className="p-2 text-center border"
              style={{
                backgroundColor: 'var(--ws-paper-alt)',
                borderColor: 'var(--ws-border-soft)',
              }}
            >
              <p className="font-sans text-[10px] mb-0.5" style={{ color: 'var(--ws-ink-muted)' }}>{label}</p>
              <p className="font-mono text-sm font-bold" style={{ color: ACCENT }}>{val}</p>
            </div>
          ))}
        </div>
      ) : (
        <p className="font-sans text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
          Bạn chưa thực hiện lượt luyện phát âm nào. Bắt đầu ngay để hệ thống ghi nhận điểm chuẩn.
        </p>
      )}

      {cohort && (
        <p className="font-sans text-[11px]" style={{ color: 'var(--ws-ink-muted)' }}>
          {cohort.targetAccent} · {cohort.policyVersion}
          {cohort.sampleState === 'Limited' &&
            ` · Mẫu còn ít (${cohort.totalAttempts}/${cohort.minimumReliableSampleSize})`}
        </p>
      )}

      {latestTrendSegment && latestTrendSegment.points.length > 0 && (
        <div className="space-y-2" aria-label="Xu hướng phát âm 30 ngày theo UTC">
          <div className="flex justify-between font-sans text-[10px]" style={{ color: 'var(--ws-ink-muted)' }}>
            <span>Xu hướng {trend?.windowDays} ngày · UTC</span>
            <span>{latestTrendSegment.targetAccent} · {latestTrendSegment.policyVersion}</span>
          </div>
          <div className="h-12 flex items-end gap-1" role="img" aria-label="Điểm phát âm trung bình theo ngày">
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
            <p className="font-sans text-[10px]" style={{ color: 'var(--ws-brass)' }}>
              Đã tách {trend.segments.length} giai đoạn chính sách; không so sánh trực tiếp qua mốc đổi.
            </p>
          )}
        </div>
      )}

      {/* Perfect rate bar */}
      {cohort && (
        <div>
          <div className="flex justify-between font-pixel text-[10px] mb-1.5" style={{ color: 'var(--ws-ink-muted)' }}>
            <span>Tỉ lệ chuẩn</span>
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
        {cohort ? 'Luyện tiếp' : 'Bắt đầu luyện tập'}
      </button>
    </div>
  );
}
