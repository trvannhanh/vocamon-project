import React, { useCallback, useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import rootI18n from '../../i18n';
import { getLeaderBoard } from '../../services/user';
import type { LeaderBoardDto } from '../../types/UserDto';

const Community: React.FC<{ embedded?: boolean }> = () => {
    const { t } = useTranslation('community');
    const [xpLeaderboard, setXpLeaderboard] = useState<LeaderBoardDto[]>([]);
    const [apLeaderboard, setApLeaderboard] = useState<LeaderBoardDto[]>([]);
    const [activeTab, setActiveTab] = useState<'xp' | 'ap'>('xp');
    const [xpPage, setXpPage] = useState<number>(1);
    const [apPage, setApPage] = useState<number>(1);
    const [loading, setLoading] = useState<boolean>(true);
    const [error, setError] = useState<string | null>(null);
    const pageSize = 10;

    const loadLeaderboard = useCallback(async () => {
        setLoading(true);
        try {
            if (activeTab === 'xp') {
                const xpData = await getLeaderBoard(true, undefined, xpPage, pageSize);
                setXpLeaderboard(xpData);
            } else {
                const apData = await getLeaderBoard(undefined, true, apPage, pageSize);
                setApLeaderboard(apData);
            }
        } catch {
            setError(rootI18n.t('community:error_load'));
        } finally {
            setLoading(false);
        }
    }, [activeTab, apPage, pageSize, xpPage]);

    useEffect(() => {
        loadLeaderboard();
    }, [loadLeaderboard]);

    const handleTabSwitch = (tab: 'xp' | 'ap') => {
        setActiveTab(tab);
        setError(null);
    };

    const handlePageChange = (increment: boolean) => {
        if (activeTab === 'xp') {
            setXpPage((prev) => (increment ? prev + 1 : Math.max(1, prev - 1)));
        } else {
            setApPage((prev) => (increment ? prev + 1 : Math.max(1, prev - 1)));
        }
    };

    const renderRankBadge = (rank: number) => {
        if (rank === 1) {
            return (
                <span
                    className="inline-block px-2.5 py-0.5 text-xs border-2 font-pixel font-bold"
                    style={{
                        backgroundColor: 'var(--ws-amber)',
                        borderColor: 'var(--ws-border)',
                        color: '#14171f',
                    }}
                >
                    #1
                </span>
            );
        }
        if (rank === 2) {
            return (
                <span
                    className="inline-block px-2.5 py-0.5 text-xs border font-pixel font-bold"
                    style={{
                        backgroundColor: 'var(--ws-paper)',
                        borderColor: 'var(--ws-border)',
                        color: 'var(--ws-ink)',
                    }}
                >
                    #2
                </span>
            );
        }
        if (rank === 3) {
            return (
                <span
                    className="inline-block px-2.5 py-0.5 text-xs border font-pixel font-bold"
                    style={{
                        backgroundColor: 'var(--ws-paper-alt)',
                        borderColor: 'var(--ws-brass)',
                        color: 'var(--ws-brass)',
                    }}
                >
                    #3
                </span>
            );
        }
        return (
            <span
                className="inline-block px-2.5 py-0.5 text-xs border font-mono"
                style={{
                    backgroundColor: 'var(--ws-paper-alt)',
                    borderColor: 'var(--ws-border-soft)',
                    color: 'var(--ws-ink-muted)',
                }}
            >
                {rank}
            </span>
        );
    };

    return (
        <div className="space-y-4">
            {/* Switch XP / AP rankings */}
            <div className="flex justify-center">
                <div
                    className="p-1 border-2 flex gap-1.5"
                    style={{
                        backgroundColor: 'var(--ws-paper-back)',
                        borderColor: 'var(--ws-border)',
                    }}
                >
                    <button
                        type="button"
                        className="px-4 py-1.5 font-pixel text-xs font-bold transition-colors cursor-pointer"
                        style={
                            activeTab === 'xp'
                                ? { backgroundColor: 'var(--ws-amber)', color: '#14171f' }
                                : { backgroundColor: 'transparent', color: 'var(--ws-ink-muted)' }
                        }
                        onClick={() => handleTabSwitch('xp')}
                    >
                        {t('tab_xp')}
                    </button>
                    <button
                        type="button"
                        className="px-4 py-1.5 font-pixel text-xs font-bold transition-colors cursor-pointer"
                        style={
                            activeTab === 'ap'
                                ? { backgroundColor: 'var(--ws-amber)', color: '#14171f' }
                                : { backgroundColor: 'transparent', color: 'var(--ws-ink-muted)' }
                        }
                        onClick={() => handleTabSwitch('ap')}
                    >
                        {t('tab_ap')}
                    </button>
                </div>
            </div>

            {/* Leaderboard ledger */}
            <div className="ledger-box p-3 sm:p-4">
                <div
                    className="grid grid-cols-3 gap-3 mb-2.5 pb-2 border-b text-center font-pixel font-bold text-xs"
                    style={{ borderColor: 'var(--ws-border-soft)', color: 'var(--ws-brass)' }}
                >
                    <div>{t('col_rank')}</div>
                    <div>{t('col_member')}</div>
                    <div>{activeTab === 'xp' ? t('col_xp') : t('col_ap')}</div>
                </div>

                {loading ? (
                    <div className="py-8 text-center text-xs font-sans" style={{ color: 'var(--ws-ink-muted)' }}>
                        {t('loading')}
                    </div>
                ) : error ? (
                    <div
                        className="text-center py-6 text-xs font-sans border"
                        style={{
                            color: 'var(--ws-crimson)',
                            borderColor: 'var(--ws-crimson)',
                            backgroundColor: 'var(--ws-paper-alt)',
                        }}
                    >
                        {error}
                    </div>
                ) : (
                    <div className="space-y-1.5">
                        {(activeTab === 'xp' ? xpLeaderboard : apLeaderboard).map((entry, index) => {
                            const rank = (activeTab === 'xp' ? xpPage - 1 : apPage - 1) * pageSize + index + 1;
                            const isTop3 = rank <= 3;
                            return (
                                <div
                                    key={entry.userId}
                                    className="grid grid-cols-3 gap-3 py-2 px-2 items-center text-center border transition-colors"
                                    style={{
                                        backgroundColor: isTop3 ? 'var(--ws-paper)' : 'var(--ws-paper-alt)',
                                        borderColor: rank === 1 ? 'var(--ws-amber)' : 'var(--ws-border-soft)',
                                    }}
                                >
                                    <div className="flex justify-center">{renderRankBadge(rank)}</div>
                                    <div
                                        className="font-sans font-semibold text-xs truncate"
                                        style={{ color: 'var(--ws-ink)' }}
                                    >
                                        {entry.userName}
                                    </div>
                                    <div
                                        className="font-mono font-bold text-xs"
                                        style={{ color: isTop3 ? 'var(--ws-brass)' : 'var(--ws-ink-muted)' }}
                                    >
                                        {activeTab === 'xp' ? entry.totalXP : entry.totalAP}
                                    </div>
                                </div>
                            );
                        })}

                        {(activeTab === 'xp' ? xpLeaderboard : apLeaderboard).length === 0 && (
                            <div className="text-center py-6 text-xs font-sans" style={{ color: 'var(--ws-ink-muted)' }}>
                                {t('empty')}
                            </div>
                        )}
                    </div>
                )}
            </div>

            {/* Pagination */}
            <div className="flex justify-between items-center pt-1">
                <button
                    type="button"
                    className="px-3.5 py-1.5 border-2 font-pixel text-xs cursor-pointer disabled:opacity-40 disabled:cursor-not-allowed"
                    style={{
                        backgroundColor: 'var(--ws-paper-alt)',
                        borderColor: 'var(--ws-border)',
                        color: 'var(--ws-ink)',
                    }}
                    onClick={() => handlePageChange(false)}
                    disabled={(activeTab === 'xp' ? xpPage : apPage) === 1}
                >
                    {t('prev_page')}
                </button>
                <span className="font-mono text-xs font-bold" style={{ color: 'var(--ws-ink-muted)' }}>
                    {t('page_label', { page: activeTab === 'xp' ? xpPage : apPage })}
                </span>
                <button
                    type="button"
                    className="px-3.5 py-1.5 border-2 font-pixel text-xs cursor-pointer disabled:opacity-40 disabled:cursor-not-allowed"
                    style={{
                        backgroundColor: 'var(--ws-paper-alt)',
                        borderColor: 'var(--ws-border)',
                        color: 'var(--ws-ink)',
                    }}
                    onClick={() => handlePageChange(true)}
                    disabled={(activeTab === 'xp' ? xpLeaderboard : apLeaderboard).length < pageSize}
                >
                    {t('next_page')}
                </button>
            </div>
        </div>
    );
};

export default Community;