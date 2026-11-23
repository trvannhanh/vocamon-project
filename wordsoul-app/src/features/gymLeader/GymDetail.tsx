import { useEffect, useState, useCallback } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import rootI18n from '../../i18n';
import { fetchGymDetail } from '../../services/gym';
import type { GymLeaderDto } from '../../types/GymTypes';
import { GymStatus } from '../../types/GymTypes';
import { getBattleHistory, getBattleHistoryDetail } from '../../services/pvp';
import type { BattleHistoryEntryDto, BattleHistoryDetailDto } from '../../services/pvp';
import { AppendixPageFrame } from '../../shared/components/book-shell';
import { translateTheme } from '../../shared/utils/i18nBridge';
import {
  PixelCreatureIcon,
  PixelCrossedSwordsIcon,
  PixelMedalIcon,
  PixelUserIcon,
} from '../../shared/components/pixel-icons/PixelIcons';


const THEME_COLORS: Record<string, string> = {
  DailyLife: '#a8a878', Nature: '#78c850', Food: '#f08030', Weather: '#a0c8f0',
  Technology: '#f8d030', Travel: '#e0c068', Health: '#ee99ac', Sports: '#c03028',
  Business: '#b8b8d0', Science: '#f85888', Art: '#a8b820', Communication: '#6890f0',
  Mystery: '#705898', Dark: '#705848', Academic: '#98d8d8',
  Challenge: '#b8a038', TrapWords: '#a040a0', System: '#7038f8', Custom: '#a8a8a8',
};

function useCooldownTimer(cooldownEndsAt?: string) {
  const [remaining, setRemaining] = useState('');
  useEffect(() => {
    if (!cooldownEndsAt) return;
    const tick = () => {
      const diff = new Date(cooldownEndsAt).getTime() - Date.now();
      if (diff <= 0) { setRemaining(''); return; }
      const h = Math.floor(diff / 3600000);
      const m = Math.floor((diff % 3600000) / 60000);
      const s = Math.floor((diff % 60000) / 1000);
      setRemaining(`${h}h ${m}m ${s}s`);
    };
    tick();
    const id = setInterval(tick, 1000);
    return () => clearInterval(id);
  }, [cooldownEndsAt]);
  return remaining;
}

export default function GymDetail() {
  const { t, i18n } = useTranslation('gym');
  const { gymId } = useParams<{ gymId: string }>();
  const dateLocale = i18n.language?.startsWith('en') ? 'en-US' : 'vi-VN';
  const navigate = useNavigate();
  const [gym, setGym] = useState<GymLeaderDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // History state
  const [historyList, setHistoryList] = useState<BattleHistoryEntryDto[]>([]);
  const [historyLoading, setHistoryLoading] = useState(false);
  const [historyPage, setHistoryPage] = useState(1);
  const [historyTotalCount, setHistoryTotalCount] = useState(0);
  const historyPageSize = 5;

  // Detail Modal state
  const [selectedSessionId, setSelectedSessionId] = useState<number | null>(null);
  const [detailData, setDetailData] = useState<BattleHistoryDetailDto | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);

  const cooldownRemaining = useCooldownTimer(gym?.cooldownEndsAt);
  const color = gym ? (THEME_COLORS[gym.theme] ?? '#a8a8a8') : '#a8a8a8';

  const load = useCallback(async () => {
    if (!gymId) return;
    try {
      const data = await fetchGymDetail(Number(gymId));
      setGym(data);
    } catch {
      setError(rootI18n.t('gym:detail.load_error'));
    } finally {
      setLoading(false);
    }
  }, [gymId]);

  const loadHistory = useCallback(async () => {
    if (!gymId) return;
    setHistoryLoading(true);
    try {
      const data = await getBattleHistory('GymBattle', historyPage, historyPageSize, Number(gymId));
      setHistoryList(data.items);
      setHistoryTotalCount(data.totalCount);
    } catch (err) {
      console.error('Failed to load gym battle history', err);
    } finally {
      setHistoryLoading(false);
    }
  }, [gymId, historyPage]);

  useEffect(() => { load(); }, [load]);
  useEffect(() => { loadHistory(); }, [loadHistory]);

  const handleStart = () => {
    if (!gym) return;
    navigate(`/gym/${gym.id}/pets`);
  };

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


  if (loading) {
    return (
      <AppendixPageFrame title={t('detail.frame_title')} backPath="/gym">
        <DetailSkeleton />
      </AppendixPageFrame>
    );
  }
  if (!gym) {
    return (
      <AppendixPageFrame title={t('detail.frame_title')} backPath="/gym">
        <div className="ledger-box p-6 text-center max-w-md mx-auto" style={{ background: 'var(--ws-paper-alt)', color: 'var(--ws-crimson)' }}>
          <p className="font-pixel text-xs">{t('detail.not_found')}</p>
        </div>
      </AppendixPageFrame>
    );
  }

  const levelPct = Math.min(100, Math.round((gym.currentLevel / Math.max(1, gym.requiredLevel)) * 100));
  const masteredPct = gym.requiredSrsMasteredWords === 0
    ? 100
    : Math.min(100, Math.round((gym.currentSrsMasteredWords / gym.requiredSrsMasteredWords) * 100));
  const canBattle = gym.isActive && gym.status === GymStatus.Unlocked && !gym.isOnCooldown;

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
            multText = t('detail.super_effective');
          } else if (round.typeMultiplier < 1 && round.typeMultiplier > 0) {
            multText = t('detail.not_effective');
          }

          dmgText = t('detail.dmg_text', {
            attacker: attackerName,
            dmg: round.damageDealt,
            pet: activePet.displayName,
            mult: multText,
            hp: activePet.currentHp,
            maxHp: activePet.maxHp,
          });

          if (isFainted) {
            faintText = t('detail.faint_text', { pet: activePet.displayName, defender: defenderName });
          }
        }
      } else {
        dmgText = t('detail.no_dmg');
      }

      const playersRound = [
        { name: detail.p1.name, correct: round.p1Correct, answer: round.p1Answer, ms: round.p1AnswerMs, score: round.p1Score },
        { name: detail.p2.name, correct: round.p2Correct, answer: round.p2Answer, ms: round.p2AnswerMs, score: round.p2Score },
      ];

      return (
        <div key={round.roundIndex} className="ledger-box p-3.5 space-y-2.5 font-noto" style={{ background: 'var(--ws-paper-alt)' }}>
          <div className="flex justify-between items-center border-b pb-2" style={{ borderColor: 'var(--ws-border-soft)' }}>
            <span className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-soul)' }}>
              {t('detail.round_num', { num: round.roundIndex + 1 })}
            </span>
            <div className="text-right">
              <span className="font-display-serif text-sm font-bold uppercase tracking-wide" style={{ color: 'var(--ws-ink)' }}>
                {round.word}
              </span>
              <span className="text-xs ml-2" style={{ color: 'var(--ws-ink-muted)' }}>({round.meaning})</span>
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3 text-xs">
            {playersRound.map((p, idx) => (
              <div key={idx} className="p-2.5 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                <div className="font-pixel text-xs mb-1 truncate" style={{ color: 'var(--ws-ink-muted)' }}>
                  {p.name.toUpperCase()}
                </div>
                <div className="flex flex-col">
                  <span className="font-semibold" style={{ color: p.correct ? 'var(--ws-emerald)' : 'var(--ws-crimson)' }}>
                    {p.correct ? '✓' : '✗'} {p.answer || t('detail.no_answer')}
                  </span>
                  <span className="text-xs mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                    {t('detail.time_label', { ms: p.ms ? `${p.ms}ms` : '-' })}
                  </span>
                  <span className="text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                    {t('detail.round_score_label', { score: p.score ?? 0 })}
                  </span>
                </div>
              </div>
            ))}
          </div>

          <div className="p-2.5 border text-xs space-y-1" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
            <div className="flex items-center gap-1.5" style={{ color: 'var(--ws-ink)' }}>
              <PixelCrossedSwordsIcon size={12} className="shrink-0" style={{ color: 'var(--ws-crimson)' }} />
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
    <AppendixPageFrame
      title={gym.name}
      subtitle={t('detail.subtitle', { order: gym.gymOrder, title: gym.title })}
      backPath="/gym"
    >
      <div className="max-w-5xl mx-auto space-y-5 font-noto">
        {/* Compact Banner */}
        <div className="double-ink p-5 flex flex-col sm:flex-row items-center gap-4" style={{ background: 'var(--ws-paper-alt)' }}>
          <div
            className="w-20 h-20 shrink-0 border-2 flex items-center justify-center text-4xl overflow-hidden"
            style={{ borderColor: color, background: 'var(--ws-paper)' }}
          >
            {gym.avatarUrl ? (
              <img src={gym.avatarUrl} alt={gym.name} className="w-full h-full object-cover pixel-art" />
            ) : (
              <PixelMedalIcon size={36} className="text-amber-500" />
            )}
          </div>
          <div className="text-center sm:text-left min-w-0 flex-1">
            <div className="flex flex-wrap items-center justify-center sm:justify-start gap-2 mb-1">
              <h2 className="font-display-serif text-xl sm:text-2xl font-bold" style={{ color: 'var(--ws-ink)' }}>
                {gym.name}
              </h2>
              <span
                className="px-2.5 py-0.5 border font-pixel text-xs"
                style={{
                  background: 'var(--ws-paper)',
                  borderColor: gym.status === GymStatus.Defeated ? 'var(--ws-emerald)' : gym.status === GymStatus.Unlocked ? 'var(--ws-amber)' : 'var(--ws-border-soft)',
                  color: gym.status === GymStatus.Defeated ? 'var(--ws-emerald)' : gym.status === GymStatus.Unlocked ? 'var(--ws-amber)' : 'var(--ws-ink-muted)',
                }}
              >
                {!gym.isActive ? t('detail.status_inactive') : gym.status === GymStatus.Defeated ? t('detail.status_defeated') : gym.status === GymStatus.Unlocked ? t('detail.status_unlocked') : t('detail.status_locked')}
              </span>
            </div>
            <p className="text-sm font-pixel" style={{ color: 'var(--ws-amber)' }}>{gym.title}</p>
            <p className="text-sm mt-1.5 leading-relaxed" style={{ color: 'var(--ws-ink-muted)' }}>
              {gym.description}
            </p>
          </div>
        </div>

        {/* Stats row */}
        <div className="grid grid-cols-3 gap-3">
          {[
            { label: t('detail.stat_theme'), value: translateTheme(gym.theme) },
            { label: t('detail.stat_cefr'), value: gym.requiredCefrLevel },
            { label: t('detail.stat_questions'), value: gym.questionCount.toString() },
          ].map(({ label, value }) => (
            <div key={label} className="ledger-box p-3 text-center" style={{ background: 'var(--ws-paper-alt)' }}>
              <p className="text-xs mb-1" style={{ color: 'var(--ws-ink-muted)' }}>{label}</p>
              <p className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-ink)' }}>{value}</p>
            </div>
          ))}
        </div>

        {/* Unlock conditions */}
        <div className="ledger-box p-4 space-y-3" style={{ background: 'var(--ws-paper-alt)' }}>
          <h3 className="font-display-serif text-base font-bold" style={{ color: 'var(--ws-ink)' }}>
            {t('detail.unlock_title')}
          </h3>
          <Condition
            label={t('detail.cond_level', { current: gym.currentLevel, required: gym.requiredLevel })}
            pct={levelPct} color={color} met={gym.currentLevel >= gym.requiredLevel}
          />
          <Condition
            label={t('detail.cond_srs', { current: gym.currentSrsMasteredWords, required: gym.requiredSrsMasteredWords })}
            pct={masteredPct} color={color} met={gym.currentSrsMasteredWords >= gym.requiredSrsMasteredWords}
          />
          {gym.effectivePrerequisiteRoomId != null && (
            <div className="flex items-center gap-2 text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
              <span style={{ color: !gym.missingPrerequisites.some(item => item.code === 'PREREQUISITE_ROOM_REQUIRED') ? 'var(--ws-emerald)' : 'var(--ws-crimson)' }}>
                {!gym.missingPrerequisites.some(item => item.code === 'PREREQUISITE_ROOM_REQUIRED') ? '✓' : '✗'}
              </span>
              {t('detail.cond_prereq', { id: gym.effectivePrerequisiteRoomId })}
              {gym.prerequisiteRoomId !== gym.effectivePrerequisiteRoomId && ` ${t('detail.cond_prereq_skipped')}`}
            </div>
          )}
          {gym.missingPrerequisites.map(requirement => (
            <p key={requirement.code} className="text-xs" style={{ color: 'var(--ws-crimson)' }}>
              {requirement.message}
            </p>
          ))}
          <p className="text-xs font-mono" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('detail.checked_at', { version: gym.unlockCriteriaVersion, time: new Date(gym.unlockEvaluatedAtUtc).toLocaleString(dateLocale) })}
          </p>
        </div>

        {/* Battle record */}
        {gym.totalAttempts > 0 && (
          <div className="grid grid-cols-2 sm:grid-cols-3 gap-3">
            <Stat label={t('detail.rec_attempts')} value={gym.totalAttempts.toString()} />
            <Stat label={t('detail.rec_highscore')} value={`${gym.highScore}%`} />
            <Stat label={t('detail.rec_stars')} value={gym.bestStarRating > 0 ? `${'★'.repeat(gym.bestStarRating)}${'☆'.repeat(3 - gym.bestStarRating)}` : '—'} />
            <Stat label={t('detail.rec_clears')} value={gym.totalClearsCount.toString()} />
            {gym.firstClearedAtUtc && (
              <Stat label={t('detail.rec_first_clear')} value={new Date(gym.firstClearedAtUtc).toLocaleDateString(dateLocale)} />
            )}
            <Stat label={t('detail.rec_pass_rate')} value={`${gym.passRatePercent}%`} />
          </div>
        )}

        {/* Reward preview */}
        <div className="ledger-box p-4" style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-brass)' }}>
          <p className="font-pixel text-xs font-bold mb-1.5" style={{ color: 'var(--ws-amber)' }}>
            {t('detail.reward_preview')}
          </p>
          <div className="flex items-center gap-4 text-sm" style={{ color: 'var(--ws-ink)' }}>
            <span className="font-semibold">+{gym.xpReward} XP</span>
            <span className="flex items-center gap-2">
              ·
              {gym.badgeImageUrl && <img src={gym.badgeImageUrl} alt={gym.badgeName} className="w-6 h-6 object-contain pixel-art" />}
              {gym.badgeName}
            </span>
          </div>
          <p className="mt-1.5 text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('detail.reward_note')}
          </p>
        </div>

        {/* Cooldown warning */}
        {gym.isOnCooldown && cooldownRemaining && (
          <div className="ledger-box p-4 text-center" style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-crimson)' }}>
            <p className="font-pixel text-xs" style={{ color: 'var(--ws-crimson)' }}>{t('detail.cooldown_title')}</p>
            <p className="font-pixel text-xl font-bold mt-1" style={{ color: 'var(--ws-crimson)' }}>{cooldownRemaining}</p>
            <p className="text-xs mt-1" style={{ color: 'var(--ws-ink-muted)' }}>{t('detail.cooldown_hint')}</p>
          </div>
        )}

        {/* Battle history */}
        <div className="ledger-box p-4 space-y-3" style={{ background: 'var(--ws-paper-alt)' }}>
          <h3 className="font-display-serif text-base font-bold" style={{ color: 'var(--ws-ink)' }}>
            {t('detail.history_title')}
          </h3>

          {historyLoading && (
            <div className="space-y-2 py-2">
              {[1, 2].map(n => (
                <div key={n} className="h-14 border animate-pulse" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }} />
              ))}
            </div>
          )}

          {!historyLoading && historyList.length === 0 && (
            <div className="text-center py-5 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
              <p className="text-xs" style={{ color: 'var(--ws-ink-muted)' }}>{t('detail.history_empty')}</p>
            </div>
          )}

          {!historyLoading && historyList.length > 0 && (
            <div className="space-y-3">
              <div className="space-y-2">
                {historyList.map((match) => {
                  const isWin = match.currentUserWon;
                  const isAbandoned = match.lifecycleState === 'ABANDONED';
                  const resultText = isAbandoned ? t('detail.history_abandoned') : isWin ? t('detail.history_win') : t('detail.history_loss');
                  const resultColor = isAbandoned ? 'var(--ws-ink-muted)' : isWin ? 'var(--ws-emerald)' : 'var(--ws-crimson)';

                  return (
                    <div
                      key={match.sessionId}
                      className="p-3 border flex flex-col sm:flex-row sm:items-center justify-between gap-2"
                      style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}
                    >
                      <div className="space-y-0.5 text-left">
                        <div className="flex items-center gap-2">
                          <span className="font-pixel text-xs px-2 py-0.5 border font-bold" style={{ color: resultColor, borderColor: resultColor }}>
                            {resultText}
                          </span>
                          <span className="font-pixel text-sm font-semibold" style={{ color: 'var(--ws-amber)' }}>
                            #{gym.gymOrder} {gym.name}
                          </span>
                        </div>
                        <div className="text-sm font-semibold" style={{ color: 'var(--ws-ink)' }}>
                          {match.challengerUsername} <span className="font-normal mx-1" style={{ color: 'var(--ws-ink-muted)' }}>vs</span> {match.opponentName}
                        </div>
                        <div className="text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                          {t('detail.history_correct')} <span className="font-mono font-semibold" style={{ color: 'var(--ws-ink)' }}>{match.challengerCorrect}-{match.opponentCorrect}</span>
                          <span className="mx-1.5">·</span>
                          {t('detail.history_score')} <span className="font-mono font-semibold" style={{ color: 'var(--ws-ink)' }}>{match.challengerTotalScore}-{match.opponentTotalScore}</span>
                          <span className="mx-1.5">·</span>
                          <span>{new Date(match.startedAt).toLocaleString(dateLocale)}</span>
                        </div>
                      </div>

                      <button
                        type="button"
                        onClick={() => handleOpenDetail(match.sessionId)}
                        className="px-3 py-1.5 border font-pixel text-xs self-end sm:self-center"
                        style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                      >
                        {t('detail.history_detail_btn')}
                      </button>
                    </div>
                  );
                })}
              </div>

              {historyTotalCount > historyPageSize && (
                <div className="flex justify-between items-center p-2 border font-pixel text-xs" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                  <button
                    type="button"
                    onClick={() => setHistoryPage(prev => Math.max(1, prev - 1))}
                    disabled={historyPage === 1}
                    className="px-2.5 py-1 border disabled:opacity-40"
                    style={{ borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                  >
                    {t('common.prev_page')}
                  </button>
                  <span style={{ color: 'var(--ws-ink-muted)' }}>
                    {t('common.page_of', { page: historyPage, total: Math.ceil(historyTotalCount / historyPageSize) })}
                  </span>
                  <button
                    type="button"
                    onClick={() => setHistoryPage(prev => Math.min(Math.ceil(historyTotalCount / historyPageSize), prev + 1))}
                    disabled={historyPage >= Math.ceil(historyTotalCount / historyPageSize)}
                    className="px-2.5 py-1 border disabled:opacity-40"
                    style={{ borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                  >
                    {t('common.next_page')}
                  </button>
                </div>
              )}
            </div>
          )}
        </div>

        {error && (
          <div className="p-3 border text-center text-sm" style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-crimson)', color: 'var(--ws-crimson)' }}>
            {error}
          </div>
        )}

        {/* Action button */}
        {!gym.isActive && (
          <button disabled className="w-full py-3.5 border font-pixel text-sm cursor-not-allowed" style={{ background: 'var(--ws-paper-deep)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink-muted)' }}>
            {t('detail.btn_inactive')}
          </button>
        )}
        {gym.isActive && gym.status === GymStatus.Locked && (
          <button disabled className="w-full py-3.5 border font-pixel text-sm cursor-not-allowed" style={{ background: 'var(--ws-paper-deep)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink-muted)' }}>
            {t('detail.btn_locked')}
          </button>
        )}
        {gym.isActive && gym.status === GymStatus.Defeated && (
          <button type="button" onClick={handleStart} className="w-full py-3.5 border font-pixel text-sm font-bold text-white" style={{ background: 'var(--ws-emerald)', borderColor: 'var(--ws-border)' }}>
            {t('detail.btn_rematch')}
          </button>
        )}
        {canBattle && (
          <button type="button" onClick={handleStart} className="w-full py-3.5 border font-pixel text-sm font-bold text-white transition-opacity hover:opacity-90" style={{ background: 'var(--ws-amber)', borderColor: 'var(--ws-border)' }}>
            {t('detail.btn_challenge', { name: gym.name })}
          </button>
        )}
        {gym.isActive && gym.status === GymStatus.Unlocked && gym.isOnCooldown && (
          <button disabled className="w-full py-3.5 border font-pixel text-sm cursor-not-allowed" style={{ background: 'var(--ws-paper-deep)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink-muted)' }}>
            {t('detail.btn_cooldown')}
          </button>
        )}
      </div>

      {/* DETAIL REPLAY MODAL */}
      {selectedSessionId !== null && (
        <div className="fixed inset-0 bg-black/75 z-50 flex items-center justify-center p-4 font-noto">
          <div className="double-ink p-5 max-w-3xl w-full max-h-[90vh] overflow-y-auto relative flex flex-col" style={{ background: 'var(--ws-paper)', color: 'var(--ws-ink)' }}>
            <button
              type="button"
              onClick={handleCloseDetail}
              className="absolute top-3 right-3 px-2 py-0.5 border font-pixel text-sm"
              style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
            >
              ✕
            </button>

            {detailLoading && (
              <div className="py-16 text-center flex flex-col items-center justify-center gap-3">
                <div className="w-8 h-8 border-2 border-t-transparent rounded-full animate-spin" style={{ borderColor: 'var(--ws-soul)', borderTopColor: 'transparent' }} />
                <p className="font-pixel text-xs" style={{ color: 'var(--ws-ink-muted)' }}>{t('detail.modal_loading')}</p>
              </div>
            )}

            {!detailLoading && detailData && (
              <div className="space-y-5">
                <div className="text-center border-b pb-3.5" style={{ borderColor: 'var(--ws-border-soft)' }}>
                  <span className="font-pixel text-xs uppercase tracking-widest block mb-1" style={{ color: 'var(--ws-soul)' }}>
                    {t('detail.modal_tag')}
                  </span>
                  <h3 className="font-display-serif text-xl font-bold mb-2" style={{ color: 'var(--ws-ink)' }}>{t('detail.modal_title')}</h3>

                  <div className="my-2 flex justify-center">
                    {detailData.lifecycleState === 'ABANDONED' ? (
                      <span className="px-5 py-1 border font-pixel text-sm" style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink-muted)' }}>
                        {t('detail.res_abandoned')}
                      </span>
                    ) : detailData.currentUserWon ? (
                      <span className="px-5 py-1 border font-pixel text-sm font-bold" style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-emerald)', color: 'var(--ws-emerald)' }}>
                        {t('detail.res_win')}
                      </span>
                    ) : (
                      <span className="px-5 py-1 border font-pixel text-sm font-bold" style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-crimson)', color: 'var(--ws-crimson)' }}>
                        {t('detail.res_loss')}
                      </span>
                    )}
                  </div>

                  <p className="text-xs mt-1 text-center" style={{ color: 'var(--ws-ink-muted)' }}>
                    {t('detail.started_at', { time: new Date(detailData.startedAt).toLocaleString(dateLocale) })}
                    {detailData.completedAt && ` ${t('detail.duration_sec', { seconds: Math.round((new Date(detailData.completedAt).getTime() - new Date(detailData.startedAt).getTime()) / 1000) })}`}
                  </p>
                </div>

                <div className="grid grid-cols-1 md:grid-cols-2 gap-3.5">
                  {[
                    { data: detailData.p1, role: t('detail.role_challenger'), icon: <PixelUserIcon size={16} /> },
                    { data: detailData.p2, role: t('detail.role_leader'), icon: <PixelCrossedSwordsIcon size={16} /> },
                  ].map((side, idx) => (
                    <div key={idx} className="ledger-box p-3.5 flex flex-col items-center text-center" style={{ background: 'var(--ws-paper-alt)' }}>
                      <div className="w-9 h-9 border flex items-center justify-center text-base mb-1" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                        {side.icon}
                      </div>
                      <span className="font-bold text-sm truncate max-w-full" style={{ color: 'var(--ws-ink)' }}>{side.data.name}</span>
                      <span className="text-xs font-pixel mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>{side.role}</span>

                      <div className="mt-2.5 grid grid-cols-2 gap-2 w-full text-center">
                        <div className="p-1.5 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                          <div className="text-xs font-pixel" style={{ color: 'var(--ws-ink-muted)' }}>{t('detail.box_correct')}</div>
                          <div className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-emerald)' }}>{side.data.correctCount} / {detailData.rounds.length}</div>
                        </div>
                        <div className="p-1.5 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                          <div className="text-xs font-pixel" style={{ color: 'var(--ws-ink-muted)' }}>{t('detail.box_total_score')}</div>
                          <div className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-amber)' }}>{side.data.totalScore}</div>
                        </div>
                      </div>

                      <div className="mt-3 w-full">
                        <div className="text-xs font-pixel mb-1 text-left uppercase" style={{ color: 'var(--ws-ink-muted)' }}>{t('detail.team_label')}</div>
                        <div className="grid grid-cols-3 gap-1">
                          {side.data.selectedPets.map((pet, pIdx) => (
                            <div
                              key={pIdx}
                              className={`relative p-1 border text-center ${pet.isFainted ? 'opacity-45 grayscale' : ''}`}
                              style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}
                            >
                              {pet.imageUrl ? (
                                <img src={pet.imageUrl} alt={pet.displayName} className="w-8 h-8 mx-auto object-contain pixel-art" />
                              ) : (
                                <div className="w-8 h-8 mx-auto flex items-center justify-center text-base">
                                  <PixelCreatureIcon size={16} />
                                </div>
                              )}
                              <div className="text-xs font-bold truncate mt-0.5" style={{ color: 'var(--ws-ink)' }}>{pet.displayName}</div>
                              <div className="w-full h-1 mt-0.5 overflow-hidden" style={{ background: 'var(--ws-paper-deep)' }}>
                                <div className="h-full transition-all" style={{ width: `${(pet.currentHp / pet.maxHp) * 100}%`, background: 'var(--ws-emerald)' }} />
                              </div>
                              <div className="text-xs mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>{pet.currentHp}/{pet.maxHp}</div>
                              {pet.isFainted && (
                                <span className="absolute inset-0 flex items-center justify-center text-xs font-bold bg-black/50 text-white">KO</span>
                              )}
                            </div>
                          ))}
                        </div>
                      </div>
                    </div>
                  ))}
                </div>

                <div className="space-y-3">
                  <div className="font-display-serif text-base font-bold border-b pb-1.5 text-left" style={{ borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}>
                    {t('detail.round_log_title')}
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
    </AppendixPageFrame>
  );
}

function Condition({ label, pct, color, met }: { label: string; pct: number; color: string; met: boolean }) {
  return (
    <div>
      <div className="flex justify-between text-xs font-noto mb-1" style={{ color: 'var(--ws-ink)' }}>
        <span className="flex items-center gap-1.5">
          <span style={{ color: met ? 'var(--ws-emerald)' : 'var(--ws-ink-muted)' }}>{met ? '✓' : '○'}</span>
          {label}
        </span>
        <span className="font-mono">{pct}%</span>
      </div>
      <div className="h-2 border overflow-hidden" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
        <div
          className="h-full transition-all duration-700"
          style={{ width: `${pct}%`, background: met ? 'var(--ws-emerald)' : color }}
        />
      </div>
    </div>
  );
}

function Stat({ label, value }: { label: string; value: string }) {
  return (
    <div className="ledger-box p-3 text-center" style={{ background: 'var(--ws-paper-alt)' }}>
      <p className="text-xs mb-1" style={{ color: 'var(--ws-ink-muted)' }}>{label}</p>
      <p className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-ink)' }}>{value}</p>
    </div>
  );
}

function DetailSkeleton() {
  return (
    <div className="max-w-3xl mx-auto space-y-4">
      <div className="h-28 ledger-box animate-pulse" style={{ background: 'var(--ws-paper-alt)' }} />
      {[...Array(3)].map((_, i) => (
        <div key={i} className="h-24 ledger-box animate-pulse" style={{ background: 'var(--ws-paper-alt)' }} />
      ))}
    </div>
  );
}
