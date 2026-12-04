import { useEffect, useState, useCallback } from 'react';
import { motion } from 'framer-motion';
import { useTranslation } from 'react-i18next';
import type { UserDailyQuestDto } from '../../../types/DailyQuestDto';
import { getTodayQuests } from '../../../services/dailyQuest';
import QuestCard from './QuestCard';
import { PixelClockIcon, PixelScrollIcon } from '../pixel-icons/PixelIcons';

// Returns seconds until midnight (00:00:00 next day)
const getSecondsUntilMidnight = (): number => {
    const now = new Date();
    const midnight = new Date(now);
    midnight.setHours(24, 0, 0, 0);
    return Math.floor((midnight.getTime() - now.getTime()) / 1000);
};

const formatCountdown = (totalSeconds: number): string => {
    const h = Math.floor(totalSeconds / 3600);
    const m = Math.floor((totalSeconds % 3600) / 60);
    const s = totalSeconds % 60;
    return [h, m, s].map((v) => String(v).padStart(2, '0')).join(':');
};

const QuestList: React.FC = () => {
    const { t } = useTranslation('dashboard');
    const [quests, setQuests] = useState<UserDailyQuestDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);
    const [countdown, setCountdown] = useState(getSecondsUntilMidnight);

    // Fetch quests on mount
    useEffect(() => {
        const fetchQuests = async () => {
            setLoading(true);
            setError(null);
            try {
                const data = await getTodayQuests();
                setQuests(data);
            } catch {
                setError(t('quests.load_error'));
            } finally {
                setLoading(false);
            }
        };
        fetchQuests();
    }, [t]);

    // Countdown timer — tick every second
    useEffect(() => {
        const id = setInterval(() => {
            setCountdown((prev) => (prev > 0 ? prev - 1 : 0));
        }, 1000);
        return () => clearInterval(id);
    }, []);

    const handleClaimed = useCallback(
        (questId: number) => {
            setQuests((prev) =>
                prev.map((q) => (q.id === questId ? { ...q, isClaimed: true } : q))
            );
        },
        []
    );

    const completedCount = quests.filter((q) => q.isCompleted).length;
    const totalCount = quests.length;

    return (
        <motion.div
            className="specimen-mount p-2.5 md:p-5"
            initial={{ opacity: 0, y: 20 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ duration: 0.5, delay: 0.1 }}
        >
            {/* Header */}
            <div className="flex items-center justify-between mb-2 md:mb-3 pb-1.5 md:pb-2 journal-divider">
                <div className="flex items-center gap-2 min-w-0">
                    <PixelScrollIcon size={15} className="text-[var(--ws-brass)] shrink-0" />
                    <h2 className="font-pixel text-xs md:text-sm font-bold truncate" style={{ color: 'var(--ws-brass)' }}>
                        {t('quests.title')}
                    </h2>
                </div>
                {!loading && totalCount > 0 && (
                    <span className="font-mono text-xs font-semibold tabular-nums shrink-0" style={{ color: 'var(--ws-ink-muted)' }}>
                        {completedCount}/{totalCount}
                    </span>
                )}
            </div>

            {/* Daily Reset Countdown */}
            <div
                className="flex items-center justify-between px-2.5 md:px-3 py-1.5 md:py-2 mb-2 md:mb-3 border"
                style={{
                    backgroundColor: 'var(--ws-paper-alt)',
                    borderColor: 'var(--ws-border-soft)',
                }}
            >
                <span className="inline-flex items-center gap-1.5 font-sans text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                    <PixelClockIcon size={12} />
                    <span>{t('quests.reset_in')}</span>
                </span>
                <span className="font-mono text-xs font-bold tracking-wider tabular-nums" style={{ color: 'var(--ws-brass)' }}>
                    {formatCountdown(countdown)}
                </span>
            </div>

            {/* Loading skeletons */}
            {loading && (
                <div className="space-y-3">
                    {[1, 2, 3].map((i) => (
                        <div
                            key={i}
                            className="h-24 animate-pulse border"
                            style={{
                                backgroundColor: 'var(--ws-paper-alt)',
                                borderColor: 'var(--ws-border-soft)',
                            }}
                        />
                    ))}
                </div>
            )}

            {/* Error state */}
            {!loading && error && (
                <p className="font-sans text-xs text-center py-4" style={{ color: 'var(--ws-crimson)' }}>{error}</p>
            )}

            {/* Empty state */}
            {!loading && !error && quests.length === 0 && (
                <div className="text-center py-6">
                    <p className="font-sans text-xs" style={{ color: 'var(--ws-ink-muted)' }}>{t('quests.empty')}</p>
                </div>
            )}

            {/* Quest cards */}
            {!loading && !error && quests.length > 0 && (
                <div className="space-y-2">
                    {quests.map((quest) => (
                        <QuestCard key={quest.id} quest={quest} onClaimed={handleClaimed} />
                    ))}
                </div>
            )}
        </motion.div>
    );
};

export default QuestList;
