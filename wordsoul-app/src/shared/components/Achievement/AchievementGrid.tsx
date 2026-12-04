import { useEffect, useState, useCallback } from 'react';
import { motion, AnimatePresence } from 'framer-motion';
import { useTranslation } from 'react-i18next';
import type { UserAchievementDto } from '../../../types/AchievementDto';
import { getMyAchievements } from '../../../services/achievement';
import AchievementCard from './AchievementCard';
import AchievementModal from './AchievementModal';
import { PixelTrophyIcon } from '../pixel-icons/PixelIcons';

type FilterTab = 'all' | 'completed' | 'locked';

const AchievementGrid: React.FC = () => {
    const { t } = useTranslation('dashboard');
    const tabs: { key: FilterTab; label: string }[] = [
        { key: 'all', label: t('achievements.tabs.all') },
        { key: 'completed', label: t('achievements.tabs.completed') },
        { key: 'locked', label: t('achievements.tabs.locked') },
    ];
    const [achievements, setAchievements] = useState<UserAchievementDto[]>([]);
    const [claimedIds, setClaimedIds] = useState<Set<number>>(new Set());
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);
    const [activeTab, setActiveTab] = useState<FilterTab>('all');
    const [selectedAchievement, setSelectedAchievement] = useState<UserAchievementDto | null>(null);

    useEffect(() => {
        const fetchAchievements = async () => {
            setLoading(true);
            setError(null);
            try {
                const data = await getMyAchievements();
                setAchievements(data);
            } catch {
                setError(t('achievements.load_error'));
            } finally {
                setLoading(false);
            }
        };
        fetchAchievements();
    }, [t]);

    const handleClaimed = useCallback((achievementId: number) => {
        setClaimedIds((prev) => new Set(prev).add(achievementId));
    }, []);

    const handleOpenModal = useCallback((achievement: UserAchievementDto) => {
        setSelectedAchievement(achievement);
    }, []);

    const handleCloseModal = useCallback(() => {
        setSelectedAchievement(null);
    }, []);

    const filtered = achievements.filter((a) => {
        if (activeTab === 'completed') return a.isCompleted;
        if (activeTab === 'locked') return !a.isCompleted;
        return true;
    });

    const completedCount = achievements.filter((a) => a.isCompleted).length;
    const totalCount = achievements.length;

    return (
        <>
            <motion.div
                className="ledger-box p-2.5 md:p-5"
                initial={{ opacity: 0, y: 12 }}
                animate={{ opacity: 1, y: 0 }}
                transition={{ duration: 0.35 }}
            >
                {/* Header */}
                <div
                    className="flex items-center justify-between mb-2 md:mb-3 pb-1.5 md:pb-2 border-b"
                    style={{ borderColor: 'var(--ws-border-soft)' }}
                >
                    <div className="flex items-center gap-2 min-w-0">
                        <PixelTrophyIcon size={15} className="text-[var(--ws-brass)] shrink-0" />
                        <h2 className="font-pixel text-xs md:text-sm font-bold truncate" style={{ color: 'var(--ws-brass)' }}>
                            {t('achievements.title')}
                        </h2>
                    </div>
                    {!loading && totalCount > 0 && (
                        <span className="font-mono text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                            {completedCount}/{totalCount}
                        </span>
                    )}
                </div>

                {/* Overall progress bar */}
                {!loading && totalCount > 0 && (
                    <div className="mb-3">
                        <div
                            className="w-full h-2.5 overflow-hidden border"
                            style={{
                                backgroundColor: 'var(--ws-bg-inset)',
                                borderColor: 'var(--ws-border)',
                            }}
                        >
                            <motion.div
                                className="h-full"
                                style={{ backgroundColor: 'var(--ws-amber)' }}
                                initial={{ width: 0 }}
                                animate={{ width: `${Math.round((completedCount / totalCount) * 100)}%` }}
                                transition={{ duration: 0.6, ease: 'easeOut' }}
                            />
                        </div>
                    </div>
                )}

                {/* Filter tabs */}
                {!loading && totalCount > 0 && (
                    <div className="flex gap-1.5 mb-3 flex-wrap">
                        {tabs.map((tab) => {
                            const isActive = activeTab === tab.key;
                            return (
                                <button
                                    key={tab.key}
                                    type="button"
                                    onClick={() => setActiveTab(tab.key)}
                                    className="font-pixel text-xs px-2.5 py-1 border transition-colors cursor-pointer"
                                    style={{
                                        backgroundColor: isActive ? 'var(--ws-amber)' : 'transparent',
                                        borderColor: isActive ? 'var(--ws-border)' : 'var(--ws-border-soft)',
                                        color: isActive ? '#14171f' : 'var(--ws-ink-muted)',
                                        fontWeight: isActive ? 700 : 400,
                                    }}
                                >
                                    {tab.label}
                                </button>
                            );
                        })}
                    </div>
                )}

                {/* Loading skeletons */}
                {loading && (
                    <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                        {[1, 2, 3, 4].map((i) => (
                            <div
                                key={i}
                                className="h-28 animate-pulse border"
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
                    <p className="font-sans text-xs text-center py-6" style={{ color: 'var(--ws-crimson)' }}>
                        {error}
                    </p>
                )}

                {/* Empty state */}
                {!loading && !error && filtered.length === 0 && (
                    <div className="text-center py-6">
                        <p className="font-sans text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                            {activeTab === 'all' ? t('achievements.empty_all') : t('achievements.empty_filtered')}
                        </p>
                    </div>
                )}

                {/* Achievement grid */}
                {!loading && !error && filtered.length > 0 && (
                    <motion.div
                        className="grid grid-cols-1 sm:grid-cols-2 gap-2 md:gap-3"
                        layout
                    >
                        <AnimatePresence>
                            {filtered.map((achievement) => (
                                <AchievementCard
                                    key={achievement.achievementId}
                                    achievement={achievement}
                                    isClaimed={claimedIds.has(achievement.achievementId)}
                                    onOpenModal={handleOpenModal}
                                />
                            ))}
                        </AnimatePresence>
                    </motion.div>
                )}
            </motion.div>

            {/* Modal — rendered outside the grid div to avoid z-index clipping */}
            {selectedAchievement && (
                <AchievementModal
                    achievement={selectedAchievement}
                    isClaimed={claimedIds.has(selectedAchievement.achievementId)}
                    onClose={handleCloseModal}
                    onClaimed={handleClaimed}
                />
            )}
        </>
    );
};

export default AchievementGrid;
