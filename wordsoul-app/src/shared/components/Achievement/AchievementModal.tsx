import { useState } from 'react';
import { motion, AnimatePresence } from 'framer-motion';
import { useTranslation } from 'react-i18next';
import type { UserAchievementDto } from '../../../types/AchievementDto';
import { claimAchievement } from '../../../services/achievement';
import { PixelTrophyIcon, PixelLockIcon } from '../pixel-icons/PixelIcons';

interface AchievementModalProps {
    achievement: UserAchievementDto;
    isClaimed: boolean;
    onClose: () => void;
    onClaimed: (achievementId: number) => void;
}

const AchievementModal: React.FC<AchievementModalProps> = ({
    achievement,
    isClaimed,
    onClose,
    onClaimed,
}) => {
    const { t } = useTranslation('dashboard');
    const [claiming, setClaiming] = useState(false);
    const [showSuccess, setShowSuccess] = useState(false);
    const [errorMsg, setErrorMsg] = useState<string | null>(null);

    const percent = Math.min(Math.round(achievement.progressPercent), 100);
    const canClaim = achievement.isCompleted && !isClaimed;

    const handleClaim = async () => {
        if (!canClaim || claiming) return;
        setClaiming(true);
        setErrorMsg(null);
        try {
            await claimAchievement(achievement.achievementId);
            setShowSuccess(true);
            onClaimed(achievement.achievementId);
            setTimeout(() => {
                setShowSuccess(false);
                onClose();
            }, 1800);
        } catch {
            setErrorMsg(t('achievements.claim_error'));
        } finally {
            setClaiming(false);
        }
    };

    return (
        <AnimatePresence>
            {/* Backdrop */}
            <motion.div
                className="fixed inset-0 bg-black/70 z-40 flex items-center justify-center p-4"
                initial={{ opacity: 0 }}
                animate={{ opacity: 1 }}
                exit={{ opacity: 0 }}
                onClick={onClose}
            >
                {/* Modal panel */}
                <motion.div
                    className="relative p-5 sm:p-6 w-full max-w-sm z-50 overflow-hidden double-ink"
                    style={{
            backgroundColor: 'var(--ws-paper)',
            color: 'var(--ws-ink)',
          }}
                    initial={{ y: 40, opacity: 0, scale: 0.9 }}
                    animate={{ y: 0, opacity: 1, scale: 1 }}
                    exit={{ y: 40, opacity: 0, scale: 0.9 }}
                    transition={{ type: 'spring', stiffness: 280, damping: 24 }}
                    onClick={(e) => e.stopPropagation()}
                >
                    {/* Success burst overlay */}
                    <AnimatePresence>
                        {showSuccess && (
                            <motion.div
                                className="absolute inset-0 flex flex-col items-center justify-center bg-yellow-400/20 border-2 border-yellow-400/80 z-20"
                                initial={{ opacity: 0 }}
                                animate={{ opacity: 1 }}
                                exit={{ opacity: 0 }}
                            >
                                {/* Particles */}
                                {[...Array(10)].map((_, i) => (
                                    <motion.div
                                        key={i}
                                        className="absolute w-2 h-2 rounded-full"
                                        style={{
                                            background: i % 2 === 0 ? '#facc15' : '#a855f7',
                                            top: '50%',
                                            left: '50%',
                                        }}
                                        initial={{ x: 0, y: 0, opacity: 1 }}
                                        animate={{
                                            x: Math.cos((i / 10) * Math.PI * 2) * 80,
                                            y: Math.sin((i / 10) * Math.PI * 2) * 80,
                                            opacity: 0,
                                        }}
                                        transition={{ duration: 0.7, ease: 'easeOut' }}
                                    />
                                ))}
                                <motion.div
                                    className="font-pixel text-yellow-300 text-xl drop-shadow-lg flex items-center gap-2"
                                    initial={{ scale: 0.5, opacity: 0 }}
                                    animate={{ scale: 1.2, opacity: 1 }}
                                    exit={{ opacity: 0 }}
                                    transition={{ type: 'spring', stiffness: 300 }}
                                >
                                    <PixelTrophyIcon size={24} className="text-yellow-300" />
                                    <span>{t('achievements.claim_success')}</span>
                                </motion.div>
                            </motion.div>
                        )}
                    </AnimatePresence>

                    {/* Close button */}
                    <button
                        onClick={onClose}
                        className="absolute top-3 right-4 font-pixel text-lg leading-none cursor-pointer"
                        style={{ color: 'var(--ws-ink-muted)' }}
                        aria-label={t('achievements.close_aria')}
                    >
                        ✕
                    </button>

                    {/* Lock / trophy icon */}
                    <div className="flex justify-center mb-3">
                        {achievement.isCompleted ? (
                            <PixelTrophyIcon size={40} className="text-amber-500" />
                        ) : (
                            <PixelLockIcon size={40} className="text-zinc-500" />
                        )}
                    </div>

                    {/* Title */}
                    <h2
                        className="font-pixel text-sm font-bold text-center mb-2"
                        style={{ color: achievement.isCompleted ? 'var(--ws-brass)' : 'var(--ws-ink-muted)' }}
                    >
                        {achievement.name}
                    </h2>

                    {/* Description */}
                    {achievement.description && (
                        <p className="text-xs text-center mb-4 leading-relaxed font-sans" style={{ color: 'var(--ws-ink-muted)' }}>
                            {achievement.description}
                        </p>
                    )}

                    {/* Progress */}
                    <div className="mb-4">
                        <div className="flex justify-between mb-1">
                            <span className="text-xs font-sans" style={{ color: 'var(--ws-ink-muted)' }}>{t('achievements.progress')}</span>
                            <span className="text-xs font-mono font-bold" style={{ color: 'var(--ws-ink)' }}>
                                {achievement.progressValue} / {achievement.targetValue}
                            </span>
                        </div>
                        <div
                            className="w-full h-3 overflow-hidden border"
                            style={{
                                backgroundColor: 'var(--ws-bg-inset)',
                                borderColor: 'var(--ws-border-soft)',
                            }}
                        >
                            <motion.div
                                className="h-full"
                                style={{
                                    backgroundColor: isClaimed
                                        ? 'var(--ws-ink-muted)'
                                        : achievement.isCompleted
                                            ? 'var(--ws-emerald)'
                                            : 'var(--ws-soul)',
                                }}
                                initial={{ width: 0 }}
                                animate={{ width: `${percent}%` }}
                                transition={{ duration: 0.7, ease: 'easeOut' }}
                            />
                        </div>
                        {!achievement.isCompleted && (
                            <p className="text-xs font-sans mt-1 text-right" style={{ color: 'var(--ws-ink-muted)' }}>
                                {t('achievements.remaining', { count: achievement.remaining })}
                            </p>
                        )}
                    </div>

                    {/* Status badges */}
                    {isClaimed && (
                        <div className="text-center mb-3">
                            <span
                                className="inline-block font-pixel text-xs px-3 py-1 border"
                                style={{
                                    backgroundColor: 'var(--ws-paper-alt)',
                                    borderColor: 'var(--ws-border-soft)',
                                    color: 'var(--ws-ink-muted)',
                                }}
                            >
                                {t('achievements.reward_claimed_badge')}
                            </span>
                        </div>
                    )}

                    {/* Error */}
                    {errorMsg && (
                        <p className="text-xs font-sans text-center mb-2" style={{ color: 'var(--ws-crimson)' }}>{errorMsg}</p>
                    )}

                    {/* Claim button */}
                    <button
                        type="button"
                        onClick={handleClaim}
                        disabled={!canClaim || claiming}
                        className="w-full font-pixel text-xs font-bold py-2.5 border-2 transition-opacity"
                        style={{
                            backgroundColor: canClaim ? 'var(--ws-amber)' : 'var(--ws-paper-back)',
                            borderColor: canClaim ? 'var(--ws-border)' : 'var(--ws-border-soft)',
                            color: canClaim ? '#14171f' : 'var(--ws-ink-muted)',
                            cursor: canClaim ? 'var(--ws-cursor-pointer)' : 'not-allowed',
                            opacity: canClaim ? 1 : 0.6,
                        }}
                    >
                        {claiming
                            ? t('achievements.processing')
                            : isClaimed
                                ? t('achievements.claimed')
                                : achievement.isCompleted
                                    ? t('achievements.claim_reward_btn')
                                    : t('achievements.incomplete_btn')}
                    </button>
                </motion.div>
            </motion.div>
        </AnimatePresence>
    );
};

export default AchievementModal;
