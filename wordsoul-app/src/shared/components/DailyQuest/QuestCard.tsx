import { useState } from 'react';
import { motion, AnimatePresence } from 'framer-motion';
import { useTranslation } from 'react-i18next';
import type { UserDailyQuestDto, ClaimQuestRewardResponseDto } from '../../../types/DailyQuestDto';
import { claimQuestReward } from '../../../services/dailyQuest';
import {
    PixelBookIcon,
    PixelCheckIcon,
    PixelRefreshIcon,
    PixelStarIcon,
    PixelSwordIcon,
} from '../pixel-icons/PixelIcons';

interface QuestCardProps {
    quest: UserDailyQuestDto;
    onClaimed: (questId: number, result: ClaimQuestRewardResponseDto) => void;
}

const renderQuestIcon = (questType: string) => {
    switch (questType) {
        case 'LearnWords':
            return <PixelBookIcon size={15} className="text-[var(--ws-emerald)]" />;
        case 'ReviewWords':
            return <PixelRefreshIcon size={15} className="text-[var(--ws-soul)]" />;
        case 'CompleteSession':
            return <PixelStarIcon size={15} className="text-[var(--ws-brass)]" />;
        case 'AnswerCorrect':
            return <PixelCheckIcon size={15} className="text-[var(--ws-emerald)]" />;
        default:
            return <PixelSwordIcon size={15} className="text-[var(--ws-crimson)]" />;
    }
};

const QuestCard: React.FC<QuestCardProps> = ({ quest, onClaimed }) => {
    const { t } = useTranslation('dashboard');
    const [claiming, setClaiming] = useState(false);
    const [showReward, setShowReward] = useState(false);
    const [rewardMsg, setRewardMsg] = useState('');

    const progressPercent = Math.min(
        Math.round((quest.progress / quest.targetValue) * 100),
        100
    );

    const rewardLabel =
        quest.rewardType === 'XP' || quest.rewardType === 'AP'
            ? quest.rewardType
            : t('quests.reward_fallback');

    const handleClaim = async (e: React.MouseEvent) => {
        e.stopPropagation();
        if (claiming || quest.isClaimed || !quest.isCompleted) return;
        setClaiming(true);
        try {
            const result = await claimQuestReward(quest.id);
            setRewardMsg(`+${result.rewardValue} ${rewardLabel}!`);
            setShowReward(true);
            onClaimed(quest.id, result);
            setTimeout(() => setShowReward(false), 2200);
        } catch {
            // silently ignore
        } finally {
            setClaiming(false);
        }
    };

    const progressSegments = 8;
    const filledSegments = Math.min(
        progressSegments,
        Math.max(0, Math.round((progressPercent / 100) * progressSegments))
    );

    return (
        <motion.div
            className={`relative bg-[var(--ws-paper)] border-2 border-[var(--ws-border-color)] hover:border-[var(--ws-brass)] p-2.5 pb-4 md:p-3 md:pb-4 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2 sm:gap-3 overflow-hidden select-none transition-colors shadow-[2px_2px_0_var(--ws-shadow)] ${quest.isClaimed ? 'opacity-60' : 'opacity-100'
                }`}
            initial={{ opacity: 0, y: 8 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ duration: 0.25 }}
            layout
        >
            {/* Reward animation overlay */}
            <AnimatePresence>
                {showReward && (
                    <motion.div
                        className="absolute inset-0 flex items-center justify-center bg-amber-400/20 z-20 pointer-events-none"
                        initial={{ opacity: 0 }}
                        animate={{ opacity: 1 }}
                        exit={{ opacity: 0 }}
                    >
                        <motion.span
                            className="font-mono text-[var(--ws-ink)] text-xs font-bold tabular-nums"
                            initial={{ y: 10, scale: 0.8 }}
                            animate={{ y: -5, scale: 1.1 }}
                            exit={{ y: -20, opacity: 0 }}
                            transition={{ duration: 0.6 }}
                        >
                            {rewardMsg}
                        </motion.span>
                    </motion.div>
                )}
            </AnimatePresence>

            {/* Left Section: Pixel Quest Badge, Title & Progress Text */}
            <div className="flex items-center gap-2 min-w-0 flex-1">
                <div className="w-7 h-7 md:w-8 md:h-8 shrink-0 border-2 border-[var(--ws-border-color)] bg-[var(--ws-paper-alt)] flex items-center justify-center pixel-frame-sunken">
                    {renderQuestIcon(quest.questType)}
                </div>
                <div className="min-w-0 flex-1">
                    <div className="flex justify-between items-baseline gap-2">
                        <h4 className="font-pixel text-xs md:text-sm font-bold text-[var(--ws-ink)] truncate" title={quest.title}>
                            {quest.title}
                        </h4>
                        <span className="font-mono text-xs font-semibold tabular-nums text-[var(--ws-ink-muted)] flex-shrink-0">
                            {quest.progress}/{quest.targetValue}
                        </span>
                    </div>
                    {quest.description && (
                        <p className="font-sans text-xs text-[var(--ws-ink-muted)] truncate mt-0.5">
                            {quest.description}
                        </p>
                    )}
                </div>
            </div>

            {/* Right Section: Reward plaque and Claim stamp */}
            <div className="flex items-center justify-between sm:justify-end gap-2 flex-shrink-0 pl-9 sm:pl-0">
                <span
                    className="border text-xs font-mono font-bold tabular-nums px-2 py-1"
                    style={{
                        backgroundColor: 'var(--ws-paper-alt)',
                        borderColor: 'var(--ws-border-soft)',
                        color: 'var(--ws-brass)',
                    }}
                >
                    +{quest.rewardValue} {rewardLabel}
                </span>

                <button
                    type="button"
                    onClick={handleClaim}
                    disabled={!quest.isCompleted || quest.isClaimed || claiming}
                    className="font-pixel text-xs px-3 py-1.5 border-2 font-bold transition-transform active:translate-y-0.5"
                    style={
                        quest.isClaimed
                            ? {
                                  backgroundColor: 'var(--ws-paper-back)',
                                  borderColor: 'var(--ws-border-soft)',
                                  color: 'var(--ws-ink-muted)',
                                  cursor: 'default',
                              }
                            : quest.isCompleted
                              ? {
                                    backgroundColor: '#eab308',
                                    borderColor: '#2c231b',
                                    color: '#1c1205',
                                    boxShadow: 'inset 0 2px 0 #fef08a, 0 2px 0 #2c231b',
                                    cursor: 'var(--ws-cursor-pointer)',
                                }
                              : {
                                    backgroundColor: 'var(--ws-paper-back)',
                                    borderColor: 'var(--ws-border-soft)',
                                    color: 'var(--ws-ink-muted)',
                                    opacity: 0.65,
                                    cursor: 'not-allowed',
                                }
                    }
                >
                    {claiming ? '...' : quest.isClaimed ? t('quests.claimed') : t('quests.claim_btn')}
                </button>
            </div>

            {/* 8-Cell Segmented Pixel Progress Strip */}
            <div className="absolute bottom-1 left-3 right-3 grid grid-cols-8 gap-1">
                {Array.from({ length: progressSegments }).map((_, idx) => {
                    const filled = idx < filledSegments;
                    return (
                        <span
                            key={idx}
                            className="h-1.5"
                            style={{
                                backgroundColor: filled
                                    ? quest.isClaimed
                                        ? 'var(--ws-ink-muted)'
                                        : quest.isCompleted
                                          ? 'var(--ws-amber)'
                                          : 'var(--ws-soul)'
                                    : 'var(--ws-bg-inset)',
                            }}
                        />
                    );
                })}
            </div>
        </motion.div>
    );
};

export default QuestCard;
