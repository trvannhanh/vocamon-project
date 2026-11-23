
import { useEffect, useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import type { BattleResultDto } from '../../types/GymTypes';
import { AppendixPageFrame } from '../../shared/components/book-shell';
import { PixelTrophyIcon, PixelSwordIcon, PixelMedalIcon } from '../../shared/components/pixel-icons/PixelIcons';

const THEME_COLORS: Record<number, string> = {
  1: '#a0c8f0', 2: '#a8b820', 3: '#a8a878', 4: '#705898',
  5: '#c03028', 6: '#b8b8d0', 7: '#98d8d8', 8: '#7038f8',
  9: '#b8a038', 10: '#6890f0', 11: '#f8d030', 12: '#78c850',
  13: '#a040a0', 14: '#f85888', 15: '#f08030', 16: '#f85888',
};

interface LocationState { result: BattleResultDto; gymLeaderId: number }

function useCooldownTimer(cooldownEndsAt?: string) {
  const [remaining, setRemaining] = useState('');
  useEffect(() => {
    if (!cooldownEndsAt) return;
    const tick = () => {
      const diff = new Date(cooldownEndsAt).getTime() - Date.now();
      if (diff <= 0) { setRemaining('READY'); return; }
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

export default function GymResult() {
  const { t } = useTranslation('gym');
  const location = useLocation();
  const navigate = useNavigate();
  const state = location.state as LocationState | undefined;

  const result = state?.result;
  const gymLeaderId = state?.gymLeaderId ?? 1;
  const color = THEME_COLORS[gymLeaderId] ?? '#f6e05e';
  const cooldown = useCooldownTimer(result?.cooldownEndsAt);

  const [showReview, setShowReview] = useState(false);
  const [animate, setAnimate] = useState(false);

  useEffect(() => {
    if (!result) navigate('/gym');
    else setTimeout(() => setAnimate(true), 100);
  }, [result, navigate]);

  if (!result) return null;

  const { isVictory, scorePercent, correctAnswers, totalQuestions,
          passRatePercent, xpEarned, badgeEarned, badgeName, badgeImageUrl, gymLeaderName,
          answerResults, bestScore } = result;

  const accentColor = isVictory ? 'var(--ws-emerald)' : 'var(--ws-crimson)';

  return (
    <AppendixPageFrame
      title={t('result.page_title')}
      subtitle={gymLeaderName}
      backPath={`/gym/${gymLeaderId}`}
    >
      <div className="max-w-lg mx-auto flex flex-col items-center gap-5 font-noto">
        {/* Victory / Defeat card */}
        <div
          className={`w-full double-ink p-6 text-center transition-all duration-500 ${animate ? 'opacity-100 translate-y-0' : 'opacity-0 translate-y-4'}`}
          style={{ background: 'var(--ws-paper-alt)', borderColor: accentColor }}
        >
          <div className="flex justify-center mb-2">
            {isVictory ? (
              <PixelTrophyIcon size={40} className="text-amber-500" />
            ) : (
              <PixelSwordIcon size={40} className="text-zinc-400" />
            )}
          </div>
          <h2 className="font-display-serif text-xl font-bold mb-1" style={{ color: accentColor }}>
            {isVictory ? t('result.victory') : t('result.defeat')}
          </h2>
          <p className="text-xs mb-5" style={{ color: 'var(--ws-ink-muted)' }}>
            {isVictory ? t('result.win_desc', { name: gymLeaderName }) : t('result.loss_desc', { name: gymLeaderName })}
          </p>

          {/* Score ring */}
          <div className="relative mx-auto w-28 h-28 mb-4">
            <svg className="w-full h-full -rotate-90" viewBox="0 0 100 100">
              <circle cx="50" cy="50" r="44" fill="none" stroke="var(--ws-border-soft)" strokeWidth="8" />
              <circle
                cx="50"
                cy="50"
                r="44"
                fill="none"
                stroke={accentColor}
                strokeWidth="8"
                strokeDasharray={`${2 * Math.PI * 44}`}
                strokeDashoffset={`${2 * Math.PI * 44 * (1 - scorePercent / 100)}`}
                strokeLinecap="square"
                style={{ transition: 'stroke-dashoffset 1.2s ease' }}
              />
            </svg>
            <div className="absolute inset-0 flex flex-col items-center justify-center">
              <span className="font-pixel text-lg font-bold" style={{ color: accentColor }}>{scorePercent}%</span>
              <span className="text-xs font-mono" style={{ color: 'var(--ws-ink-muted)' }}>{correctAnswers}/{totalQuestions}</span>
            </div>
          </div>

          <p className="text-xs mb-4" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('result.pass_and_best', { pass: passRatePercent, best: bestScore })}
          </p>

          {/* Rewards */}
          {isVictory && (
            <div className="space-y-2 mb-2">
              {xpEarned > 0 && (
                <div className="flex items-center justify-center gap-2 py-2 px-4 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-amber)' }}>
                  <span className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-amber)' }}>+{xpEarned} XP</span>
                </div>
              )}
              {badgeEarned && (
                <div className="flex items-center justify-center gap-2 py-2 px-4 border" style={{ background: 'var(--ws-paper)', borderColor: color }}>
                  {badgeImageUrl ? (
                    <img src={badgeImageUrl} alt={badgeName} className="w-6 h-6 object-contain pixel-art" />
                  ) : (
                    <PixelMedalIcon size={24} className="text-amber-500" />
                  )}
                  <span className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-ink)' }}>{t('result.badge_earned', { name: badgeName })}</span>
                </div>
              )}
            </div>
          )}

          {/* Cooldown */}
          {!isVictory && result.isOnCooldown && cooldown && (
            <div className="mt-3 py-2.5 px-4 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-crimson)' }}>
              <p className="font-pixel text-xs" style={{ color: 'var(--ws-crimson)' }}>{t('result.cooldown_label')}</p>
              <p className="font-pixel text-base font-bold mt-0.5" style={{ color: 'var(--ws-crimson)' }}>
                {cooldown === 'READY' ? t('result.ready') : cooldown}
              </p>
            </div>
          )}
        </div>

        {/* Actions */}
        <div className="w-full flex flex-col gap-2.5">
          <button
            type="button"
            onClick={() => setShowReview(r => !r)}
            className="w-full py-2.5 border font-pixel text-xs transition-colors"
            style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
          >
            {showReview ? t('result.hide_review') : t('result.show_review')}
          </button>
          <button
            type="button"
            onClick={() => navigate(`/gym/${gymLeaderId}`)}
            className="w-full py-2.5 border font-pixel text-xs font-bold text-white"
            style={{ background: 'var(--ws-amber)', borderColor: 'var(--ws-border)' }}
          >
            {t('result.back_to_gym')}
          </button>
          <button
            type="button"
            onClick={() => navigate('/gym')}
            className="w-full py-2.5 border font-pixel text-xs"
            style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink-muted)' }}
          >
            {t('result.back_to_arena_tab')}
          </button>
        </div>

        {/* Answer review */}
        {showReview && (
          <div className="w-full space-y-2">
            <h3 className="font-pixel text-xs font-bold uppercase" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('result.answer_list_title')}
            </h3>
            {answerResults.map((ar) => (
              <div
                key={ar.vocabularyId}
                className="flex items-center gap-3 p-3 border text-sm"
                style={{
                  background: 'var(--ws-paper-alt)',
                  borderColor: ar.isCorrect ? 'var(--ws-emerald)' : 'var(--ws-crimson)',
                }}
              >
                <span className="font-bold" style={{ color: ar.isCorrect ? 'var(--ws-emerald)' : 'var(--ws-crimson)' }}>
                  {ar.isCorrect ? '✓' : '✗'}
                </span>
                <div className="flex-1 min-w-0">
                  <p className="font-display-serif text-sm font-bold truncate" style={{ color: 'var(--ws-ink)' }}>{ar.word}</p>
                  <p className="text-xs truncate" style={{ color: 'var(--ws-ink-muted)' }}>{ar.meaning}</p>
                </div>
                {!ar.isCorrect && ar.userAnswer && (
                  <span className="text-xs truncate ml-1" style={{ color: 'var(--ws-crimson)' }}>"{ar.userAnswer}"</span>
                )}
              </div>
            ))}
          </div>
        )}
      </div>
    </AppendixPageFrame>
  );
}
