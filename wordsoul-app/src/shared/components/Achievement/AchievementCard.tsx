import { motion } from 'framer-motion';
import { useTranslation } from 'react-i18next';
import type { UserAchievementDto } from '../../../types/AchievementDto';
import { PixelLockIcon, PixelTrophyIcon } from '../pixel-icons/PixelIcons';

interface AchievementCardProps {
  achievement: UserAchievementDto;
  isClaimed: boolean;
  onOpenModal: (achievement: UserAchievementDto) => void;
}

const AchievementCard: React.FC<AchievementCardProps> = ({
  achievement,
  isClaimed,
  onOpenModal,
}) => {
  const { t } = useTranslation('dashboard');
  const isUnlocked = achievement.isCompleted;
  const percent = Math.min(Math.round(achievement.progressPercent), 100);

  const barBg = isClaimed
    ? 'var(--ws-ink-muted)'
    : isUnlocked
      ? 'var(--ws-emerald)'
      : 'var(--ws-soul)';

  return (
    <motion.div
      onClick={() => onOpenModal(achievement)}
      className="relative p-3.5 border-2 overflow-hidden cursor-pointer transition-colors shadow-[2px_2px_0_var(--ws-shadow)]"
      style={{
        backgroundColor: isUnlocked ? 'var(--ws-paper)' : 'var(--ws-paper-alt)',
        borderColor: isUnlocked && !isClaimed ? 'var(--ws-amber)' : 'var(--ws-border-color)',
      }}
      initial={{ opacity: 0, scale: 0.97 }}
      animate={{ opacity: 1, scale: 1 }}
      whileHover={{ y: -2 }}
      transition={{ duration: 0.2 }}
      layout
    >
      {/* Header row */}
      <div className="flex items-start justify-between gap-2 mb-1.5">
        <div className="flex items-center gap-2 min-w-0">
          {isUnlocked && (
            <PixelTrophyIcon
              size={14}
              className="shrink-0"
              style={{ color: isClaimed ? 'var(--ws-ink-muted)' : 'var(--ws-amber)' }}
            />
          )}
          <h3
            className="font-pixel text-sm font-bold leading-snug truncate"
            style={{
              color: isUnlocked ? 'var(--ws-ink)' : 'var(--ws-ink-muted)',
            }}
          >
            {achievement.name}
          </h3>
        </div>

        {!isUnlocked ? (
          <PixelLockIcon size={14} className="shrink-0" style={{ color: 'var(--ws-ink-muted)' }} />
        ) : isClaimed ? (
          <span
            className="shrink-0 text-xs font-pixel px-2 py-0.5 border"
            style={{
              backgroundColor: 'var(--ws-paper-back)',
              borderColor: 'var(--ws-border-soft)',
              color: 'var(--ws-ink-muted)',
            }}
          >
            {t('achievements.claimed')}
          </span>
        ) : (
          <span
            className="shrink-0 text-xs font-pixel font-bold px-2 py-0.5 border-2"
            style={{
              backgroundColor: '#eab308',
              borderColor: '#2c231b',
              color: '#1c1205',
            }}
          >
            {t('achievements.ready')}
          </span>
        )}
      </div>

      {/* Description */}
      {achievement.description && (
        <p className="text-sm font-sans mb-2.5 line-clamp-2" style={{ color: 'var(--ws-ink-muted)' }}>
          {achievement.description}
        </p>
      )}

      {/* Segmented Pixel Progress Gauge */}
      <div>
        <div className="flex justify-between mb-1">
          <span className="text-xs font-sans" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('achievements.progress')}
          </span>
          <span className="text-xs font-mono font-bold tabular-nums" style={{ color: 'var(--ws-ink)' }}>
            {achievement.progressValue}/{achievement.targetValue}
          </span>
        </div>
        <div className="grid grid-cols-10 gap-0.5 p-0.5 border border-[var(--ws-border-soft)] bg-[var(--ws-bg-inset)]">
          {Array.from({ length: 10 }).map((_, idx) => {
            const filled = idx < Math.round((percent / 100) * 10);
            return (
              <span
                key={idx}
                className="h-1.5"
                style={{
                  backgroundColor: filled ? barBg : 'transparent',
                }}
              />
            );
          })}
        </div>
      </div>
    </motion.div>
  );
};

export default AchievementCard;
