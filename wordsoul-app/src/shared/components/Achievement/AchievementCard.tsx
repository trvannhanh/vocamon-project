import { motion } from 'framer-motion';
import { Lock } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import type { UserAchievementDto } from '../../../types/AchievementDto';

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
      className="relative p-3.5 border-2 overflow-hidden cursor-pointer transition-colors"
      style={{
        backgroundColor: 'var(--ws-paper-alt)',
        borderColor: isUnlocked && !isClaimed ? 'var(--ws-amber)' : 'var(--ws-border-soft)',
      }}
      initial={{ opacity: 0, scale: 0.97 }}
      animate={{ opacity: 1, scale: 1 }}
      whileHover={{ y: -2 }}
      transition={{ duration: 0.2 }}
      layout
    >
      {/* Header row */}
      <div className="flex items-start justify-between gap-2 mb-1.5">
        <h3
          className="font-pixel text-sm font-bold leading-snug"
          style={{
            color: isUnlocked ? 'var(--ws-ink)' : 'var(--ws-ink-muted)',
          }}
        >
          {achievement.name}
        </h3>

        {!isUnlocked ? (
          <Lock className="w-4 h-4 shrink-0" style={{ color: 'var(--ws-ink-muted)' }} />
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
            className="shrink-0 text-xs font-pixel font-bold px-2 py-0.5 border"
            style={{
              backgroundColor: 'var(--ws-amber)',
              borderColor: 'var(--ws-border)',
              color: '#14171f',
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

      {/* Progress bar */}
      <div>
        <div className="flex justify-between mb-1">
          <span className="text-xs font-sans" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('achievements.progress')}
          </span>
          <span className="text-xs font-mono font-bold" style={{ color: 'var(--ws-ink)' }}>
            {achievement.progressValue}/{achievement.targetValue}
          </span>
        </div>
        <div
          className="w-full h-2 overflow-hidden border"
          style={{
            backgroundColor: 'var(--ws-bg-inset)',
            borderColor: 'var(--ws-border-soft)',
          }}
        >
          <motion.div
            className="h-full"
            style={{ backgroundColor: barBg }}
            initial={{ width: 0 }}
            animate={{ width: `${percent}%` }}
            transition={{ duration: 0.5, ease: 'easeOut' }}
          />
        </div>
      </div>
    </motion.div>
  );
};

export default AchievementCard;
