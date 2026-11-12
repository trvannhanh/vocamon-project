import { useState } from 'react';
import { motion, AnimatePresence } from 'framer-motion';
import { useTranslation } from 'react-i18next';
import type { UserDailyQuestDto, ClaimQuestRewardResponseDto } from '../../../types/DailyQuestDto';
import { claimQuestReward } from '../../../services/dailyQuest';

interface QuestCardProps {
    quest: UserDailyQuestDto;
    onClaimed: (questId: number, result: ClaimQuestRewardResponseDto) => void;
}

const QUEST_TYPE_ICONS: Record<string, string> = {
    LearnWords: '📚',
    ReviewWords: '🔄',
    CompleteSession: '🎯',
    AnswerCorrect: '✅',
    default: '⚔️',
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

    const icon = QUEST_TYPE_ICONS[quest.questType] ?? QUEST_TYPE_ICONS.default;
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

    const barColor =
        quest.isClaimed
            ? 'bg-gray-500'
            : quest.isCompleted
                ? 'bg-yellow-400'
                : 'bg-purple-500';

    return (
        <motion.div
            className={`relative bg-[var(--ws-paper-alt)] border border-[var(--ws-border-soft)] hover:border-[var(--ws-brass)] p-2.5 flex items-center justify-between gap-3 overflow-hidden select-none transition-colors ${quest.isClaimed ? 'opacity-60' : 'opacity-100'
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
                        className="absolute inset-0 flex items-center justify-center bg-yellow-400/20 z-20 pointer-events-none"
                        initial={{ opacity: 0 }}
                        animate={{ opacity: 1 }}
                        exit={{ opacity: 0 }}
                    >
                        <motion.span
                            className="font-pixel text-[var(--ws-ink)] text-xs font-bold"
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

            {/* Left Section: Quest Icon, Title & Progress Text */}
            <div className="flex items-center gap-2 min-w-0 flex-1">
                <span className="text-lg flex-shrink-0">{icon}</span>
                <div className="min-w-0 flex-1">
                    <div className="flex justify-between items-baseline gap-2">
                        <h4 className="font-pixel text-sm font-bold text-[var(--ws-ink)] truncate" title={quest.title}>
                            {quest.title}
                        </h4>
                        <span className="font-mono text-xs text-[var(--ws-ink-muted)] flex-shrink-0">
                            {quest.progress}/{quest.targetValue}
                        </span>
                    </div>
                    {quest.description && (
                        <p className="font-sans text-xs sm:text-sm text-[var(--ws-ink-muted)] truncate mt-0.5">
                            {quest.description}
                        </p>
                    )}
                </div>
            </div>

            {/* Right Section: Reward bubble and Claim button */}
            <div className="flex items-center gap-2 flex-shrink-0">
                <span
                    className="border text-xs font-mono px-2 py-0.5"
                    style={{
                        backgroundColor: 'var(--ws-paper-alt)',
                        borderColor: 'var(--ws-border-soft)',
                        color: 'var(--ws-brass)',
                    }}
                >
                    +{quest.rewardValue}{rewardLabel}
                </span>

                <button
                    type="button"
                    onClick={handleClaim}
                    disabled={!quest.isCompleted || quest.isClaimed || claiming}
                    className="font-pixel text-xs px-3 py-1 border font-bold transition-colors"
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
                                    backgroundColor: 'var(--ws-amber)',
                                    borderColor: 'var(--ws-border)',
                                    color: '#14171f',
                                    cursor: 'var(--ws-cursor-pointer)',
                                }
                              : {
                                    backgroundColor: 'var(--ws-paper-back)',
                                    borderColor: 'var(--ws-border-soft)',
                                    color: 'var(--ws-ink-muted)',
                                    opacity: 0.6,
                                    cursor: 'not-allowed',
                                }
                    }
                >
                    {claiming ? '...' : quest.isClaimed ? t('quests.claimed') : t('quests.claim_btn')}
                </button>
            </div>

            {/* Progress Bar running at the bottom */}
            <div className="absolute bottom-0 left-0 w-full h-[3px] bg-[var(--ws-bg-inset)]">
                <motion.div
                    className={`h-full ${barColor}`}
                    initial={{ width: 0 }}
                    animate={{ width: `${progressPercent}%` }}
                    transition={{ duration: 0.4, ease: 'easeOut' }}
                />
            </div>
        </motion.div>
    );
};

export default QuestCard;
