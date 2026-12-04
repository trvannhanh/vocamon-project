import { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import {
    getMyPvpRating,
    getWaitingPvpRooms,
    getPvpLeaderboard,
    getBattleHistory,
    getBattleHistoryDetail,
} from '../../services/pvp';
import type {
    PvpRatingDto,
    PvpLobbyRoomDto,
    PvpLeaderboardEntryDto,
    BattleHistoryEntryDto,
    BattleHistoryDetailDto,
} from '../../services/pvp';
import {
    PixelCreatureIcon,
    PixelTrophyIcon,
    PixelSwordIcon,
    PixelUserIcon,
    PixelCrownIcon,
    PixelMedalIcon,
} from '../../shared/components/pixel-icons/PixelIcons';

const TIER_COLORS: Record<string, { color: string }> = {
    Bronze: { color: '#b4742a' },
    Silver: { color: 'var(--ws-ink-muted)' },
    Gold: { color: '#b8860b' },
    Platinum: { color: '#2b5f8e' },
    Diamond: { color: 'var(--ws-emerald)' },
};

const renderTierIcon = (tier: string) => {
    switch (tier) {
        case 'Diamond': return <PixelCrownIcon size={24} style={{ color: 'var(--ws-emerald)' }} />;
        case 'Platinum': return <PixelMedalIcon size={24} style={{ color: 'var(--ws-soul)' }} />;
        case 'Gold': return <PixelTrophyIcon size={24} style={{ color: 'var(--ws-brass)' }} />;
        case 'Silver': return <PixelMedalIcon size={24} style={{ color: 'var(--ws-ink-muted)' }} />;
        case 'Bronze':
        default:
            return <PixelMedalIcon size={24} style={{ color: '#9a4406' }} />;
    }
};

const TIER_LABEL_KEYS: Record<string, 'tiers.Bronze' | 'tiers.Silver' | 'tiers.Gold' | 'tiers.Platinum' | 'tiers.Diamond'> = {
    Bronze: 'tiers.Bronze',
    Silver: 'tiers.Silver',
    Gold: 'tiers.Gold',
    Platinum: 'tiers.Platinum',
    Diamond: 'tiers.Diamond',
};

export default function PvpLobby() {
    const { t, i18n } = useTranslation('pvp');
    const navigate = useNavigate();
    const dateLocale = i18n.language?.startsWith('en') ? 'en-US' : 'vi-VN';

    const [joinCode, setJoinCode] = useState('');
    const [ratingInfo, setRatingInfo] = useState<PvpRatingDto | null>(null);
    const [ratingLoading, setRatingLoading] = useState(true);

    // Lobbies state
    const [lobbies, setLobbies] = useState<PvpLobbyRoomDto[]>([]);
    const [lobbiesLoading, setLobbiesLoading] = useState(false);

    // Leaderboard state
    const [leaderboard, setLeaderboard] = useState<PvpLeaderboardEntryDto[]>([]);
    const [leaderboardLoading, setLeaderboardLoading] = useState(false);

    // History state
    const [historyList, setHistoryList] = useState<BattleHistoryEntryDto[]>([]);
    const [historyLoading, setHistoryLoading] = useState(false);
    const [historyPage, setHistoryPage] = useState(1);
    const [historyTotalCount, setHistoryTotalCount] = useState(0);
    const historyPageSize = 5; // Reduced page size to fit cleanly on the single-page dashboard

    // Detail Modal state
    const [selectedSessionId, setSelectedSessionId] = useState<number | null>(null);
    const [detailData, setDetailData] = useState<BattleHistoryDetailDto | null>(null);
    const [detailLoading, setDetailLoading] = useState(false);

    const fetchLobbies = useCallback(() => {
        setLobbiesLoading(true);
        getWaitingPvpRooms()
            .then(data => setLobbies(data))
            .catch(err => console.error('Failed to load waiting rooms', err))
            .finally(() => setLobbiesLoading(false));
    }, []);

    const fetchLeaderboard = useCallback(() => {
        setLeaderboardLoading(true);
        getPvpLeaderboard(50)
            .then(data => setLeaderboard(data))
            .catch(err => console.error('Failed to load leaderboard', err))
            .finally(() => setLeaderboardLoading(false));
    }, []);

    const fetchHistory = useCallback(() => {
        setHistoryLoading(true);
        getBattleHistory('PvP', historyPage, historyPageSize)
            .then(data => {
                setHistoryList(data.items);
                setHistoryTotalCount(data.totalCount);
            })
            .catch(err => console.error('Failed to load battle history', err))
            .finally(() => setHistoryLoading(false));
    }, [historyPage, historyPageSize]);

    // Fetch all dashboard data on mount
    useEffect(() => {
        getMyPvpRating()
            .then(data => setRatingInfo(data))
            .catch(err => console.error('Failed to load rating', err))
            .finally(() => setRatingLoading(false));

        fetchLobbies();
        fetchLeaderboard();
    }, [fetchLeaderboard, fetchLobbies]);

    // Reload history when page changes
    useEffect(() => {
        fetchHistory();
    }, [fetchHistory]);
    const handleOpenDetail = (sessionId: number) => {
        setSelectedSessionId(sessionId);
        setDetailLoading(true);
        setDetailData(null);
        getBattleHistoryDetail(sessionId)
            .then(data => setDetailData(data))
            .catch(err => console.error('Failed to load detail', err))
            .finally(() => setDetailLoading(false));
    };

    const handleCloseDetail = () => {
        setSelectedSessionId(null);
        setDetailData(null);
    };

    const tierStyle = ratingInfo ? (TIER_COLORS[ratingInfo.tier] ?? TIER_COLORS.Bronze) : null;
    const winRate = ratingInfo && (ratingInfo.pvpWins + ratingInfo.pvpLosses) > 0
        ? Math.round((ratingInfo.pvpWins / (ratingInfo.pvpWins + ratingInfo.pvpLosses)) * 100)
        : null;
    const totalPages = Math.ceil(historyTotalCount / historyPageSize);

    // Simulate pet hp states round by round for detail view
    const renderRoundSummaryList = (detail: BattleHistoryDetailDto) => {
        const p1Pets = detail.p1.selectedPets.map(p => ({ ...p, currentHp: p.maxHp }));
        const p2Pets = detail.p2.selectedPets.map(p => ({ ...p, currentHp: p.maxHp }));

        return detail.rounds.map((round) => {
            const activeP1Idx = p1Pets.findIndex(p => p.currentHp > 0);
            const activeP2Idx = p2Pets.findIndex(p => p.currentHp > 0);

            const activeP1 = activeP1Idx !== -1 ? p1Pets[activeP1Idx] : null;
            const activeP2 = activeP2Idx !== -1 ? p2Pets[activeP2Idx] : null;

            let dmgText = '';
            let faintText = '';

            if (round.damageDealt > 0 && round.damagedPlayer > 0) {
                const targetPlayer = round.damagedPlayer;
                const activePet = targetPlayer === 1 ? activeP1 : activeP2;
                const attackerName = targetPlayer === 1 ? detail.p2.name : detail.p1.name;
                const defenderName = targetPlayer === 1 ? detail.p1.name : detail.p2.name;

                if (activePet) {
                    activePet.currentHp = Math.max(0, activePet.currentHp - round.damageDealt);
                    const isFainted = activePet.currentHp === 0;

                    let multText = '';
                    if (round.typeMultiplier > 1) {
                        multText = t('lobby.super_effective');
                    } else if (round.typeMultiplier < 1 && round.typeMultiplier > 0) {
                        multText = t('lobby.not_effective');
                    }

                    dmgText = t('lobby.dmg_text', {
                        attacker: attackerName,
                        dmg: round.damageDealt,
                        pet: activePet.displayName,
                        mult: multText,
                        hp: activePet.currentHp,
                        maxHp: activePet.maxHp,
                    });

                    if (isFainted) {
                        faintText = t('lobby.faint_text', { pet: activePet.displayName, defender: defenderName });
                    }
                }
            } else {
                dmgText = t('lobby.no_dmg');
            }

            const playersRound = [
                { name: detail.p1.name, correct: round.p1Correct, answer: round.p1Answer, ms: round.p1AnswerMs, score: round.p1Score },
                { name: detail.p2.name, correct: round.p2Correct, answer: round.p2Answer, ms: round.p2AnswerMs, score: round.p2Score },
            ];

            return (
                <div
                    key={round.roundIndex}
                    className="ledger-box p-3.5 space-y-2.5 font-noto"
                    style={{ background: 'var(--ws-paper-alt)' }}
                >
                    <div
                        className="flex justify-between items-center border-b pb-2"
                        style={{ borderColor: 'var(--ws-border-soft)' }}
                    >
                        <span className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-soul)' }}>
                            {t('lobby.round_num', { num: round.roundIndex + 1 })}
                        </span>
                        <div className="text-right">
                            <span className="font-pixel text-sm font-bold uppercase tracking-wide" style={{ color: 'var(--ws-ink)' }}>
                                {round.word}
                            </span>
                            <span className="text-xs ml-2" style={{ color: 'var(--ws-ink-muted)' }}>
                                ({round.meaning})
                            </span>
                        </div>
                    </div>

                    <div className="grid grid-cols-2 gap-3 text-xs">
                        {playersRound.map((p, idx) => (
                            <div
                                key={idx}
                                className="p-2.5 border"
                                style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}
                            >
                                <div className="font-pixel text-xs mb-1 truncate" style={{ color: 'var(--ws-ink-muted)' }}>
                                    {p.name.toUpperCase()}
                                </div>
                                <div className="flex flex-col">
                                    <span
                                        className="font-semibold"
                                        style={{ color: p.correct ? 'var(--ws-emerald)' : 'var(--ws-crimson)' }}
                                    >
                                        {p.correct ? '✓' : '✗'} {p.answer || t('lobby.no_answer')}
                                    </span>
                                    <span className="text-xs mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                                        {t('lobby.time_label', { ms: p.ms ? `${p.ms}ms` : '-' })}
                                    </span>
                                    <span className="text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                                        {t('lobby.round_score_label', { score: p.score ?? 0 })}
                                    </span>
                                </div>
                            </div>
                        ))}
                    </div>

                    <div
                        className="p-2.5 border text-xs space-y-1"
                        style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}
                    >
                        <div className="flex items-center gap-1.5" style={{ color: 'var(--ws-ink)' }}>
                            <PixelSwordIcon size={12} />
                            <span>{dmgText}</span>
                        </div>
                        {faintText && (
                            <div className="font-semibold" style={{ color: 'var(--ws-crimson)' }}>
                                {faintText}
                            </div>
                        )}
                    </div>
                </div>
            );
        });
    };

    return (
        <div className="space-y-4">
            {/* Personal Rating Card */}
            {!ratingLoading && ratingInfo && tierStyle && (
                <div className="double-ink p-3.5" style={{ background: 'var(--ws-paper-alt)' }}>
                    <div className="flex items-center gap-3 mb-3">
                        <div
                            className="w-11 h-11 shrink-0 flex items-center justify-center border-2"
                            style={{ background: 'var(--ws-paper)', borderColor: tierStyle.color }}
                        >
                            {renderTierIcon(ratingInfo.tier)}
                        </div>
                        <div>
                            <div className="font-pixel text-xs uppercase" style={{ color: 'var(--ws-ink-muted)' }}>
                                {t('lobby.tier_label')}
                            </div>
                            <div className="font-pixel text-lg font-bold" style={{ color: tierStyle.color }}>
                                {(TIER_LABEL_KEYS[ratingInfo.tier] ? t(TIER_LABEL_KEYS[ratingInfo.tier]) : ratingInfo.tier).toUpperCase()}
                            </div>
                        </div>
                        <div className="ml-auto text-right">
                            <div className="font-pixel text-xs uppercase" style={{ color: 'var(--ws-ink-muted)' }}>
                                {t('lobby.elo_label')}
                            </div>
                            <div className="font-pixel text-lg font-bold" style={{ color: 'var(--ws-ink)' }}>
                                {ratingInfo.pvpRating}
                            </div>
                        </div>
                    </div>

                    <div className="grid grid-cols-3 gap-2">
                        <div className="text-center py-1.5 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                            <div className="font-pixel text-xs" style={{ color: 'var(--ws-emerald)' }}>{t('lobby.wins_upper')}</div>
                            <div className="font-pixel text-base font-bold" style={{ color: 'var(--ws-ink)' }}>{ratingInfo.pvpWins}</div>
                        </div>
                        <div className="text-center py-1.5 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                            <div className="font-pixel text-xs" style={{ color: 'var(--ws-crimson)' }}>{t('lobby.losses_upper')}</div>
                            <div className="font-pixel text-base font-bold" style={{ color: 'var(--ws-ink)' }}>{ratingInfo.pvpLosses}</div>
                        </div>
                        <div className="text-center py-1.5 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                            <div className="font-pixel text-xs" style={{ color: 'var(--ws-soul)' }}>{t('lobby.winrate_upper')}</div>
                            <div className="font-pixel text-base font-bold" style={{ color: 'var(--ws-ink)' }}>
                                {winRate !== null ? `${winRate}%` : '-'}
                            </div>
                        </div>
                    </div>
                </div>
            )}
            {ratingLoading && (
                <div className="h-28 ledger-box animate-pulse" style={{ background: 'var(--ws-paper-alt)' }} />
            )}

            {/* Quick Matchmaking */}
            <div className="double-ink p-3.5" style={{ background: 'var(--ws-paper-alt)' }}>
                <div className="flex items-center justify-between gap-3">
                    <div>
                        <h3 className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-ink)' }}>
                            {t('lobby.ranked_title')}
                        </h3>
                        <p className="font-noto text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                            {t('lobby.ranked_desc')}
                        </p>
                    </div>
                    <button
                        id="btn-find-match"
                        type="button"
                        onClick={() => navigate('/pvp/pets?mode=matchmaking')}
                        className="px-4 py-2 font-pixel text-xs font-bold border transition-opacity hover:opacity-90 shrink-0"
                        style={{
                            background: 'var(--ws-crimson)',
                            borderColor: 'var(--ws-border)',
                            color: 'var(--ws-text-on-crimson)',
                        }}
                    >
                        {t('lobby.start_battle')}
                    </button>
                </div>
            </div>

            {/* Create Room + Join Room */}
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div className="ledger-box p-3 flex flex-col justify-between gap-2.5" style={{ background: 'var(--ws-paper-alt)' }}>
                    <div>
                        <h3 className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-ink)' }}>
                            {t('lobby.create_room_title')}
                        </h3>
                        <p className="font-noto text-xs sm:text-sm mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                            {t('lobby.create_room_desc')}
                        </p>
                    </div>
                    <button
                        id="btn-create-room"
                        type="button"
                        onClick={() => navigate('/pvp/pets?mode=create')}
                        className="w-full py-2 font-pixel text-sm font-bold border transition-colors"
                        style={{
                            background: 'var(--ws-paper)',
                            borderColor: 'var(--ws-border)',
                            color: 'var(--ws-ink)',
                        }}
                    >
                        {t('lobby.create_room_btn')}
                    </button>
                </div>

                <div className="ledger-box p-3 flex flex-col gap-2" style={{ background: 'var(--ws-paper-alt)' }}>
                    <div>
                        <h3 className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-ink)' }}>
                            {t('lobby.join_room_title')}
                        </h3>
                        <p className="font-noto text-xs sm:text-sm mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                            {t('lobby.join_room_desc')}
                        </p>
                    </div>
                    <div className="flex gap-1.5">
                        <input
                            id="input-room-code"
                            type="text"
                            value={joinCode}
                            onChange={e => setJoinCode(e.target.value.toUpperCase())}
                            placeholder={t('lobby.room_code_placeholder')}
                            maxLength={6}
                            className="flex-1 min-w-0 px-2.5 py-1.5 border font-pixel text-center text-base sm:text-xs uppercase tracking-widest"
                            style={{
                                background: 'var(--ws-paper)',
                                borderColor: 'var(--ws-border-soft)',
                                color: 'var(--ws-ink)',
                            }}
                        />
                        <button
                            id="btn-join-room"
                            type="button"
                            onClick={() => {
                                if (joinCode.trim().length === 6)
                                    navigate(`/pvp/pets?mode=join&code=${joinCode.trim()}`);
                            }}
                            disabled={joinCode.trim().length !== 6}
                            className="px-3 py-1.5 font-pixel text-xs font-bold border transition-opacity"
                            style={
                                joinCode.trim().length === 6
                                    ? {
                                        background: 'var(--ws-soul)',
                                        borderColor: 'var(--ws-border)',
                                        color: 'var(--ws-text-on-soul)',
                                        cursor: 'var(--ws-cursor-pointer)',
                                    }
                                    : {
                                        background: 'var(--ws-paper-deep)',
                                        borderColor: 'var(--ws-border-soft)',
                                        color: 'var(--ws-ink-muted)',
                                        cursor: 'not-allowed',
                                    }
                            }
                        >
                            {t('lobby.join_btn')}
                        </button>
                    </div>
                </div>
            </div>

            {/* Public Waiting Lobbies */}
            <div className="ledger-box p-3.5 space-y-2.5" style={{ background: 'var(--ws-paper-alt)' }}>
                <div className="flex justify-between items-center">
                    <h3 className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-ink)' }}>
                        {t('lobby.public_rooms_title')}
                    </h3>
                    <button
                        type="button"
                        onClick={fetchLobbies}
                        disabled={lobbiesLoading}
                        className="px-3 py-1 border font-pixel text-xs transition-colors"
                        style={{
                            background: 'var(--ws-paper)',
                            borderColor: 'var(--ws-border-soft)',
                            color: 'var(--ws-ink)',
                        }}
                    >
                        {lobbiesLoading ? t('lobby.loading') : t('lobby.refresh')}
                    </button>
                </div>

                {lobbiesLoading && (
                    <div className="h-14 border animate-pulse" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }} />
                )}

                {!lobbiesLoading && lobbies.length === 0 && (
                    <div className="text-center py-4 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                        <p className="font-noto text-sm" style={{ color: 'var(--ws-ink-muted)' }}>
                            {t('lobby.no_rooms')}
                        </p>
                    </div>
                )}

                {!lobbiesLoading && lobbies.length > 0 && (
                    <div className="space-y-1.5 max-h-[180px] overflow-y-auto pr-1">
                        {lobbies.map((room) => (
                            <div
                                key={room.sessionId}
                                className="p-2.5 border flex items-center justify-between gap-2"
                                style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}
                            >
                                <div className="min-w-0">
                                    <div className="flex items-center gap-2">
                                        <span className="font-pixel text-sm font-bold tracking-wider" style={{ color: 'var(--ws-brass)' }}>
                                            {room.roomCode}
                                        </span>
                                        <span className="font-noto text-sm font-semibold truncate" style={{ color: 'var(--ws-ink)' }}>
                                            {t('lobby.room_host', { host: room.hostUsername })}
                                        </span>
                                    </div>
                                    <div className="text-xs font-noto mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                                        ELO: {room.hostRating} · {new Date(room.createdAt).toLocaleTimeString(dateLocale)}
                                    </div>
                                </div>
                                <button
                                    type="button"
                                    onClick={() => navigate(`/pvp/pets?mode=join&code=${room.roomCode}`)}
                                    className="px-3 py-1.5 font-pixel text-xs font-bold border shrink-0"
                                    style={{
                                        background: 'var(--ws-soul)',
                                        borderColor: 'var(--ws-border)',
                                        color: 'var(--ws-text-on-soul)',
                                    }}
                                >
                                    {t('lobby.room_join')}
                                </button>
                            </div>
                        ))}
                    </div>
                )}
            </div>

            {/* Battle History List */}
            <div className="ledger-box p-3.5 space-y-2.5" style={{ background: 'var(--ws-paper-alt)' }}>
                <h3 className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-ink)' }}>
                    {t('lobby.history_title')}
                </h3>

                {historyLoading && (
                    <div className="space-y-2">
                        {[1, 2].map(n => (
                            <div key={n} className="h-14 border animate-pulse" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }} />
                        ))}
                    </div>
                )}

                {!historyLoading && historyList.length === 0 && (
                    <div className="text-center py-5 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                        <p className="font-noto text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                            {t('lobby.history_empty')}
                        </p>
                    </div>
                )}

                {!historyLoading && historyList.length > 0 && (
                    <div className="space-y-2.5">
                        <div className="space-y-1.5">
                            {historyList.map((match) => {
                                const isWin = match.currentUserWon;
                                const isAbandoned = match.lifecycleState === 'ABANDONED';

                                const resultText = isAbandoned ? t('lobby.history_abandoned') : isWin ? t('lobby.history_win') : t('lobby.history_loss');
                                const resultColor = isAbandoned
                                    ? 'var(--ws-ink-muted)'
                                    : isWin
                                        ? 'var(--ws-emerald)'
                                        : 'var(--ws-crimson)';

                                return (
                                    <div
                                        key={match.sessionId}
                                        className="p-2.5 border flex flex-col sm:flex-row sm:items-center justify-between gap-2 font-noto"
                                        style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}
                                    >
                                        <div className="space-y-0.5 min-w-0">
                                            <div className="flex items-center gap-2">
                                                <span
                                                    className="font-pixel text-xs px-2 py-0.5 border font-bold"
                                                    style={{ color: resultColor, borderColor: resultColor }}
                                                >
                                                    {resultText}
                                                </span>
                                                <span className="font-noto text-sm font-semibold truncate" style={{ color: 'var(--ws-ink)' }}>
                                                    {match.isCurrentUserP1 ? match.challengerUsername : match.opponentName}
                                                    <span className="font-normal mx-1" style={{ color: 'var(--ws-ink-muted)' }}>vs</span>
                                                    <span style={{ color: 'var(--ws-soul)' }}>
                                                        {match.isCurrentUserP1 ? match.opponentName : match.challengerUsername}
                                                    </span>
                                                </span>
                                            </div>
                                            <div className="text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                                                {t('lobby.history_correct')} <span className="font-mono font-semibold" style={{ color: 'var(--ws-ink)' }}>
                                                    {match.isCurrentUserP1 ? match.challengerCorrect : match.opponentCorrect}-{match.isCurrentUserP1 ? match.opponentCorrect : match.challengerCorrect}
                                                </span>
                                                <span className="mx-1.5">·</span>
                                                {t('lobby.history_score')} <span className="font-mono font-semibold" style={{ color: 'var(--ws-ink)' }}>
                                                    {match.isCurrentUserP1 ? match.challengerTotalScore : match.opponentTotalScore}-{match.isCurrentUserP1 ? match.opponentTotalScore : match.challengerTotalScore}
                                                </span>
                                                <span className="mx-1.5">·</span>
                                                <span>{new Date(match.startedAt).toLocaleString(dateLocale)}</span>
                                            </div>
                                        </div>

                                        <button
                                            type="button"
                                            onClick={() => handleOpenDetail(match.sessionId)}
                                            className="px-3 py-1 border font-pixel text-xs shrink-0 self-end sm:self-center transition-colors"
                                            style={{
                                                background: 'var(--ws-paper-alt)',
                                                borderColor: 'var(--ws-border-soft)',
                                                color: 'var(--ws-ink)',
                                            }}
                                        >
                                            {t('lobby.detail_btn')}
                                        </button>
                                    </div>
                                );
                            })}
                        </div>

                        {totalPages > 1 && (
                            <div
                                className="flex justify-between items-center p-2 border font-pixel text-xs"
                                style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}
                            >
                                <button
                                    type="button"
                                    onClick={() => setHistoryPage(prev => Math.max(1, prev - 1))}
                                    disabled={historyPage === 1}
                                    className="px-2.5 py-1 border disabled:opacity-40"
                                    style={{ borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                                >
                                    {t('lobby.prev_page')}
                                </button>
                                <span style={{ color: 'var(--ws-ink-muted)' }}>
                                    {t('lobby.page_of', { page: historyPage, total: totalPages })}
                                </span>
                                <button
                                    type="button"
                                    onClick={() => setHistoryPage(prev => Math.min(totalPages, prev + 1))}
                                    disabled={historyPage >= totalPages}
                                    className="px-2.5 py-1 border disabled:opacity-40"
                                    style={{ borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                                >
                                    {t('lobby.next_page')}
                                </button>
                            </div>
                        )}
                    </div>
                )}
            </div>

            {/* Compact PvP ELO Leaderboard */}
            <div className="ledger-box p-3.5 space-y-2.5" style={{ background: 'var(--ws-paper-alt)' }}>
                <h3 className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-ink)' }}>
                    {t('lobby.leaderboard_title')}
                </h3>

                {leaderboardLoading && (
                    <div className="space-y-1.5">
                        {[1, 2, 3].map(n => (
                            <div key={n} className="h-8 border animate-pulse" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }} />
                        ))}
                    </div>
                )}

                {!leaderboardLoading && leaderboard.length === 0 && (
                    <div className="text-center py-4 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                        <p className="font-noto text-xs" style={{ color: 'var(--ws-ink-muted)' }}>{t('lobby.leaderboard_empty')}</p>
                    </div>
                )}

                {!leaderboardLoading && leaderboard.length > 0 && (
                    <div className="border overflow-hidden font-noto" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                        <div
                            className="grid grid-cols-12 gap-1 px-3 py-1.5 font-pixel text-xs border-b"
                            style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink-muted)' }}
                        >
                            <div className="col-span-2">{t('lobby.col_rank')}</div>
                            <div className="col-span-7">{t('lobby.col_player')}</div>
                            <div className="col-span-3 text-right">{t('lobby.col_elo')}</div>
                        </div>
                        <div className="divide-y max-h-[220px] overflow-y-auto" style={{ borderColor: 'var(--ws-border-soft)' }}>
                            {leaderboard.slice(0, 20).map((player) => (
                                <div key={player.userId} className="grid grid-cols-12 gap-1 items-center px-3 py-2 text-sm">
                                    <div className="col-span-2 font-pixel font-bold tabular-nums" style={{ color: 'var(--ws-brass)' }}>
                                        #{player.rank}
                                    </div>
                                    <div className="col-span-7 flex items-center gap-1.5 min-w-0">
                                        {player.avatarUrl ? (
                                            <img
                                                src={player.avatarUrl}
                                                alt={player.userName}
                                                className="w-5 h-5 object-cover border shrink-0"
                                                style={{ borderColor: 'var(--ws-border-soft)' }}
                                            />
                                        ) : (
                                            <div
                                                className="w-5 h-5 flex items-center justify-center text-xs font-bold border shrink-0"
                                                style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                                            >
                                                {player.userName.charAt(0).toUpperCase()}
                                            </div>
                                        )}
                                        <span className="font-semibold truncate" style={{ color: 'var(--ws-ink)' }}>
                                            {player.userName}
                                        </span>
                                    </div>
                                    <div className="col-span-3 text-right font-pixel font-bold" style={{ color: 'var(--ws-soul)' }}>
                                        {player.pvpRating}
                                    </div>
                                </div>
                            ))}
                        </div>
                    </div>
                )}
            </div>

            {/* DETAIL REPLAY MODAL */}
            {selectedSessionId !== null && (
                <div className="fixed inset-0 bg-black/75 z-50 flex items-center justify-center p-4">
                    <div
                        className="double-ink p-5 max-w-3xl w-full max-h-[90vh] overflow-y-auto relative flex flex-col"
                        style={{ background: 'var(--ws-paper)', color: 'var(--ws-ink)' }}
                    >
                        <button
                            type="button"
                            onClick={handleCloseDetail}
                            className="absolute top-3 right-3 px-2 py-0.5 border font-pixel text-sm"
                            style={{
                                background: 'var(--ws-paper-alt)',
                                borderColor: 'var(--ws-border-soft)',
                                color: 'var(--ws-ink)',
                            }}
                        >
                            ✕
                        </button>

                        {detailLoading && (
                            <div className="py-16 text-center flex flex-col items-center justify-center gap-3">
                                <div
                                    className="w-8 h-8 border-2 border-t-transparent animate-spin"
                                    style={{ borderColor: 'var(--ws-soul)', borderTopColor: 'transparent' }}
                                />
                                <p className="font-pixel text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                                    {t('lobby.modal_loading')}
                                </p>
                            </div>
                        )}

                        {!detailLoading && detailData && (
                            <div className="space-y-5">
                                <div className="text-center border-b pb-3.5" style={{ borderColor: 'var(--ws-border-soft)' }}>
                                    <span className="font-pixel text-xs uppercase tracking-widest block mb-1" style={{ color: 'var(--ws-soul)' }}>
                                        {detailData.matchMode === 'PVE_SOLO' ? t('lobby.modal_tag_pve') : t('lobby.modal_tag_pvp')}
                                    </span>
                                    <h3 className="font-pixel text-xl font-bold mb-2" style={{ color: 'var(--ws-ink)' }}>
                                        {t('lobby.modal_title')}
                                    </h3>

                                    <div className="my-2 flex justify-center">
                                        {detailData.lifecycleState === 'ABANDONED' ? (
                                            <span
                                                className="px-5 py-1 border font-pixel text-sm"
                                                style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink-muted)' }}
                                            >
                                                {t('lobby.res_abandoned')}
                                            </span>
                                        ) : detailData.currentUserWon ? (
                                            <span
                                                className="px-5 py-1 border font-pixel text-sm font-bold"
                                                style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-emerald)', color: 'var(--ws-emerald)' }}
                                            >
                                                {t('lobby.res_win')}
                                            </span>
                                        ) : (
                                            <span
                                                className="px-5 py-1 border font-pixel text-sm font-bold"
                                                style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-crimson)', color: 'var(--ws-crimson)' }}
                                            >
                                                {t('lobby.res_loss')}
                                            </span>
                                        )}
                                    </div>

                                    <p className="text-xs font-noto mt-1" style={{ color: 'var(--ws-ink-muted)' }}>
                                        {t('lobby.started_at', { time: new Date(detailData.startedAt).toLocaleString(dateLocale) })}
                                        {detailData.completedAt && ` ${t('lobby.duration_sec', { seconds: Math.round((new Date(detailData.completedAt).getTime() - new Date(detailData.startedAt).getTime()) / 1000) })}`}
                                    </p>
                                </div>

                                <div className="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
                                    {[
                                        { data: detailData.p1, roleLabel: t('lobby.role_p1'), avatar: <PixelUserIcon size={18} /> },
                                        { data: detailData.p2, roleLabel: detailData.matchMode === 'PVE_SOLO' ? t('lobby.role_leader') : t('lobby.role_p2'), avatar: <PixelSwordIcon size={18} /> },
                                    ].map((side, sideIdx) => (
                                        <div
                                            key={sideIdx}
                                            className="ledger-box p-3.5 flex flex-col items-center text-center"
                                            style={{ background: 'var(--ws-paper-alt)' }}
                                        >
                                            <div
                                                className="w-9 h-9 border flex items-center justify-center text-base mb-1"
                                                style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}
                                            >
                                                {side.avatar}
                                            </div>
                                            <span className="font-bold text-sm truncate max-w-full" style={{ color: 'var(--ws-ink)' }}>
                                                {side.data.name}
                                            </span>
                                            <span className="text-xs font-pixel mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                                                {side.roleLabel}
                                            </span>

                                            <div className="mt-2.5 grid grid-cols-2 gap-2 w-full text-center">
                                                <div className="p-1.5 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                                                    <div className="text-xs font-pixel" style={{ color: 'var(--ws-ink-muted)' }}>{t('lobby.box_correct')}</div>
                                                    <div className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-emerald)' }}>
                                                        {side.data.correctCount} / {detailData.rounds.length}
                                                    </div>
                                                </div>
                                                <div className="p-1.5 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                                                    <div className="text-xs font-pixel" style={{ color: 'var(--ws-ink-muted)' }}>{t('lobby.box_total_score')}</div>
                                                    <div className="font-pixel text-sm font-bold tabular-nums" style={{ color: 'var(--ws-brass)' }}>
                                                        {side.data.totalScore}
                                                    </div>
                                                </div>
                                            </div>

                                            <div className="mt-3 w-full">
                                                <div className="text-xs font-pixel mb-1 text-left uppercase" style={{ color: 'var(--ws-ink-muted)' }}>
                                                    {t('lobby.team_label')}
                                                </div>
                                                <div className="grid grid-cols-3 gap-1">
                                                    {side.data.selectedPets.map((pet, idx) => (
                                                        <div
                                                            key={idx}
                                                            className={`relative p-1 border text-center ${pet.isFainted ? 'opacity-45 grayscale' : ''}`}
                                                            style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}
                                                        >
                                                            {pet.imageUrl ? (
                                                                <img src={pet.imageUrl} alt={pet.displayName} className="w-8 h-8 mx-auto object-contain pixel-art" />
                                                            ) : (
                                                                <div className="w-8 h-8 mx-auto flex items-center justify-center">
                                                                    <PixelCreatureIcon size={18} style={{ color: 'var(--ws-ink-muted)' }} />
                                                                </div>
                                                            )}
                                                            <div className="text-xs font-bold truncate mt-0.5" style={{ color: 'var(--ws-ink)' }}>
                                                                {pet.displayName}
                                                            </div>
                                                            <div className="w-full h-1 mt-0.5 overflow-hidden" style={{ background: 'var(--ws-paper-deep)' }}>
                                                                <div
                                                                    className="h-full transition-[width] duration-200"
                                                                    style={{ width: `${(pet.currentHp / pet.maxHp) * 100}%`, background: 'var(--ws-emerald)' }}
                                                                />
                                                            </div>
                                                            <div className="text-xs mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                                                                {pet.currentHp}/{pet.maxHp}
                                                            </div>
                                                            {pet.isFainted && (
                                                                <span className="absolute inset-0 flex items-center justify-center text-xs font-bold bg-black/50 text-white">
                                                                    KO
                                                                </span>
                                                            )}
                                                        </div>
                                                    ))}
                                                </div>
                                            </div>
                                        </div>
                                    ))}
                                </div>

                                <div className="space-y-3">
                                    <div
                                        className="font-pixel text-base font-bold border-b pb-1.5"
                                        style={{ borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                                    >
                                        {t('lobby.round_log_title')}
                                    </div>
                                    <div className="space-y-2.5">
                                        {renderRoundSummaryList(detailData)}
                                    </div>
                                </div>
                            </div>
                        )}
                    </div>
                </div>
            )}
        </div>
    );
}
