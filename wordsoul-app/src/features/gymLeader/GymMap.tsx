import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import rootI18n from '../../i18n';
import { fetchGyms } from '../../services/gym';
import type { GymLeaderDto } from '../../types/GymTypes';
import { GymStatus } from '../../types/GymTypes';
import { translatePetType } from '../../shared/utils/i18nBridge';
import { PixelCreatureIcon } from '../../shared/components/pixel-icons/PixelIcons';

// ── Johto & Kanto Gym theme colors & type icons ─────────────────────────────────
const GYM_THEMES: Record<number, { color: string; glow: string; type: string; emoji: string }> = {
  // Johto (1-8)
  1: { color: '#a0c8f0', glow: 'shadow-blue-300', type: 'Flying', emoji: '🦅' },
  2: { color: '#a8b820', glow: 'shadow-lime-500', type: 'Bug', emoji: '🐛' },
  3: { color: '#a8a878', glow: 'shadow-gray-400', type: 'Normal', emoji: '⭐' },
  4: { color: '#705898', glow: 'shadow-purple-500', type: 'Ghost', emoji: '👻' },
  5: { color: '#c03028', glow: 'shadow-red-500', type: 'Fighting', emoji: '🥋' },
  6: { color: '#b8b8d0', glow: 'shadow-gray-300', type: 'Steel', emoji: '⚙️' },
  7: { color: '#98d8d8', glow: 'shadow-cyan-300', type: 'Ice', emoji: '❄️' },
  8: { color: '#7038f8', glow: 'shadow-indigo-500', type: 'Dragon', emoji: '🐉' },
  // Kanto (9-16)
  9: { color: '#b8a038', glow: 'shadow-yellow-600', type: 'Rock', emoji: '🪨' },
  10: { color: '#6890f0', glow: 'shadow-blue-500', type: 'Water', emoji: '💧' },
  11: { color: '#f8d030', glow: 'shadow-yellow-400', type: 'Electric', emoji: '⚡' },
  12: { color: '#78c850', glow: 'shadow-green-500', type: 'Grass', emoji: '🌿' },
  13: { color: '#a040a0', glow: 'shadow-purple-400', type: 'Poison', emoji: '☠️' },
  14: { color: '#f85888', glow: 'shadow-pink-400', type: 'Psychic', emoji: '🔮' },
  15: { color: '#f08030', glow: 'shadow-orange-500', type: 'Fire', emoji: '🔥' },
  16: { color: '#f85888', glow: 'shadow-red-400', type: 'Champion', emoji: '👑' },
};

const STATUS_KEY: Record<GymStatus, 'map.btn_defeated' | 'map.btn_unlocked' | 'map.btn_locked'> = {
  [GymStatus.Defeated]: 'map.btn_defeated',
  [GymStatus.Unlocked]: 'map.btn_unlocked',
  [GymStatus.Locked]: 'map.btn_locked',
};

// ── Badge images ───────────────
const BADGE_ICONS: Record<number, string> = {
  1: '🌪️', 2: '🐞', 3: '🥛', 4: '🌫️',
  5: '🌪️', 6: '🔩', 7: '🧊', 8: '🐉',
  9: '🏅', 10: '💧', 11: '⚡', 12: '🌸',
  13: '💜', 14: '👁️', 15: '🌋', 16: '🌍',
};

export default function GymMap() {
  const { t } = useTranslation('gym');
  const [gyms, setGyms] = useState<GymLeaderDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const navigate = useNavigate();

  useEffect(() => {
    fetchGyms()
      .then(setGyms)
      .catch(() => setError(rootI18n.t('gym:map.load_error')))
      .finally(() => setLoading(false));
  }, []);

  const defeatedCount = gyms.filter(g => g.status === GymStatus.Defeated).length;

  if (loading) return <GymMapSkeleton />;
  if (error) {
    return (
      <div
        className="ledger-box p-5 text-center"
        style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-crimson)' }}
      >
        <p className="font-pixel text-xs" style={{ color: 'var(--ws-crimson)' }}>{error}</p>
      </div>
    );
  }

  return (
    <div className="space-y-4">
      {/* ── Compact Banner & Badge Case ── */}
      <div
        className="double-ink p-3.5"
        style={{ background: 'var(--ws-paper-alt)' }}
      >
        <div className="flex flex-wrap items-center justify-between gap-2 mb-2">
          <div>
            <h2
              className="font-display-serif text-base font-bold leading-tight"
              style={{ color: 'var(--ws-ink)' }}
            >
              {t('map.banner_title')}
            </h2>
            <p className="font-noto text-xs mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('map.banner_subtitle')}
            </p>
          </div>
          <span
            className="font-pixel text-xs px-2.5 py-1 border"
            style={{
              background: 'var(--ws-paper)',
              borderColor: 'var(--ws-amber)',
              color: 'var(--ws-amber)',
            }}
          >
            {t('map.badge_progress', { count: defeatedCount })}
          </span>
        </div>

        {/* Badge Case */}
        <div
          className="flex flex-wrap gap-1.5 p-2 border"
          style={{
            background: 'var(--ws-paper)',
            borderColor: 'var(--ws-border-soft)',
          }}
        >
          {gyms.map(gym => (
            <span
              key={gym.id}
              title={gym.badgeName}
              className={`w-7 h-7 flex items-center justify-center text-base transition-all duration-300 ${
                gym.status === GymStatus.Defeated ? 'scale-105' : 'grayscale opacity-35'
              }`}
            >
              {gym.badgeImageUrl ? (
                <img src={gym.badgeImageUrl} alt={gym.badgeName} className="w-full h-full object-contain pixel-art" />
              ) : (
                BADGE_ICONS[gym.gymOrder] || '🛡️'
              )}
            </span>
          ))}
        </div>
      </div>

      {/* ── 2-column Gym Ledger Grid ── */}
      <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
        {gyms.map(gym => {
          const theme = GYM_THEMES[gym.gymOrder] ?? { color: '#b4742a', glow: '', type: 'Normal', emoji: '⚔' };
          const isUnlocked = gym.isActive && gym.status === GymStatus.Unlocked;
          const isDefeated = gym.isActive && gym.status === GymStatus.Defeated;
          const isLocked = !gym.isActive || gym.status === GymStatus.Locked;
          const levelPct = Math.min(100, Math.round((gym.currentLevel / Math.max(1, gym.requiredLevel)) * 100));
          const masteredPct = gym.requiredSrsMasteredWords === 0
            ? 100
            : Math.min(100, Math.round((gym.currentSrsMasteredWords / gym.requiredSrsMasteredWords) * 100));

          const statusTagText = !gym.isActive
            ? t('map.status_inactive')
            : isDefeated
              ? t('map.status_tag_defeated')
              : isUnlocked
                ? t('map.status_tag_unlocked')
                : t('map.status_tag_locked');
          const typeDisplay = theme.type === 'Champion'
            ? t('map.champion_type')
            : translatePetType(theme.type);

          return (
            <div
              key={gym.id}
              onClick={() => navigate(`/gym/${gym.id}`)}
              className={`relative ledger-box p-3 cursor-pointer transition-all duration-200 hover:-translate-y-0.5 ${
                isLocked ? 'opacity-65' : ''
              }`}
              style={{
                background: 'var(--ws-paper-alt)',
                borderColor: isDefeated
                  ? 'var(--ws-emerald)'
                  : isUnlocked
                    ? 'var(--ws-amber)'
                    : 'var(--ws-border-soft)',
              }}
            >
              {/* Top row: Order + Type + Status */}
              <div className="flex items-center justify-between gap-2 mb-2.5">
                <span
                  className="font-pixel text-xs sm:text-sm px-2 py-0.5 border"
                  style={{
                    background: 'var(--ws-paper)',
                    borderColor: 'var(--ws-border-soft)',
                    color: 'var(--ws-ink)',
                  }}
                >
                  #{gym.gymOrder} · {typeDisplay}
                </span>
                <span
                  className="font-pixel text-xs sm:text-sm px-2 py-0.5 border"
                  style={{
                    background: isDefeated
                      ? 'rgba(47,125,90,0.12)'
                      : isUnlocked
                        ? 'rgba(180,116,42,0.14)'
                        : 'var(--ws-paper)',
                    borderColor: isDefeated
                      ? 'var(--ws-emerald)'
                      : isUnlocked
                        ? 'var(--ws-amber)'
                        : 'var(--ws-border-soft)',
                    color: isDefeated
                      ? 'var(--ws-emerald)'
                      : isUnlocked
                        ? 'var(--ws-amber)'
                        : 'var(--ws-ink-muted)',
                  }}
                >
                  {statusTagText}
                </span>
              </div>

              {/* Avatar & Name */}
              <div className="flex items-center gap-2.5 mb-2.5">
                <div
                  className="w-12 h-12 shrink-0 flex items-center justify-center text-2xl border-2 overflow-hidden"
                  style={{
                    background: 'var(--ws-paper)',
                    borderColor: theme.color,
                  }}
                >
                  {gym.avatarUrl ? (
                    <img src={gym.avatarUrl} alt={gym.name} className="w-full h-full object-cover pixel-art" />
                  ) : (
                    <PixelCreatureIcon size={24} style={{ color: theme.color }} />
                  )}
                </div>
                <div className="min-w-0">
                  <p className="font-display-serif text-sm font-bold truncate" style={{ color: 'var(--ws-ink)' }}>
                    {gym.name}
                  </p>
                  <p className="font-noto text-xs truncate" style={{ color: 'var(--ws-ink-muted)' }}>
                    {gym.title}
                  </p>
                </div>
              </div>

              {/* Progress bars */}
              {!isDefeated && (
                <div className="space-y-1.5 mb-2.5">
                  <ProgressBar
                    label={t('map.level_label')}
                    value={levelPct}
                    color={theme.color}
                    tooltip={`${gym.currentLevel} / ${gym.requiredLevel}`}
                  />
                  <ProgressBar
                    label={t('map.srs_label')}
                    value={masteredPct}
                    color={theme.color}
                    tooltip={t('map.srs_tooltip', { current: gym.currentSrsMasteredWords, required: gym.requiredSrsMasteredWords })}
                  />
                  {gym.status === GymStatus.Locked && gym.missingPrerequisites.length > 0 && (
                    <p className="text-xs sm:text-sm font-noto line-clamp-2 pt-0.5" style={{ color: 'var(--ws-crimson)' }}>
                      {gym.missingPrerequisites.map(item => item.message).join(' · ')}
                    </p>
                  )}
                </div>
              )}

              {/* Action button */}
              <button
                type="button"
                disabled={isLocked}
                onClick={e => {
                  e.stopPropagation();
                  navigate(`/gym/${gym.id}`);
                }}
                className="w-full py-1.5 font-pixel text-xs border transition-colors"
                style={
                  isLocked
                    ? {
                        background: 'var(--ws-paper-deep)',
                        borderColor: 'var(--ws-border-soft)',
                        color: 'var(--ws-ink-muted)',
                        cursor: 'not-allowed',
                      }
                    : isDefeated
                      ? {
                          background: 'var(--ws-emerald)',
                          borderColor: 'var(--ws-emerald)',
                          color: '#ffffff',
                        }
                      : {
                          background: 'var(--ws-amber)',
                          borderColor: 'var(--ws-border)',
                          color: '#ffffff',
                        }
                }
              >
                {!gym.isActive ? t('map.status_inactive') : t(STATUS_KEY[gym.status])}
              </button>
            </div>
          );
        })}
      </div>
    </div>
  );
}

function ProgressBar({ label, value, color, tooltip }: { label: string; value: number; color: string; tooltip: string }) {
  return (
    <div title={tooltip}>
      <div className="flex justify-between text-xs mb-0.5 font-noto" style={{ color: 'var(--ws-ink-muted)' }}>
        <span>{label}</span>
        <span>{value}%</span>
      </div>
      <div className="h-1.5 overflow-hidden border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
        <div
          className="h-full transition-all duration-500"
          style={{ width: `${value}%`, background: color }}
        />
      </div>
    </div>
  );
}

function GymMapSkeleton() {
  return (
    <div className="space-y-4">
      <div className="h-24 ledger-box animate-pulse" style={{ background: 'var(--ws-paper-alt)' }} />
      <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
        {[...Array(6)].map((_, i) => (
          <div key={i} className="h-44 ledger-box animate-pulse" style={{ background: 'var(--ws-paper-alt)' }} />
        ))}
      </div>
    </div>
  );
}
