import React from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useAuth } from '../../../hooks/Auth/useAuth';
import { SoulButton } from '../soul-ui/SoulButton';
import {
  PixelArrowIcon,
  PixelCreatureIcon,
  PixelFlameIcon,
  PixelShieldIcon,
  PixelStarIcon,
} from '../pixel-icons/PixelIcons';

const ProfileCard: React.FC = () => {
  const { t } = useTranslation(['dashboard', 'common']);
  const { user } = useAuth();

  const stats = [
    {
      key: 'xp',
      label: t('dashboard:profile.xp'),
      value: user?.totalXP?.toLocaleString() ?? 0,
      color: 'var(--ws-brass)',
      icon: <PixelStarIcon size={13} className="shrink-0 text-[var(--ws-brass)]" />,
    },
    {
      key: 'ap',
      label: t('dashboard:profile.ap'),
      value: user?.totalAP?.toLocaleString() ?? 0,
      color: 'var(--ws-soul)',
      icon: <PixelShieldIcon size={13} className="shrink-0 text-[var(--ws-soul)]" />,
    },
    {
      key: 'pets',
      label: t('dashboard:profile.pets'),
      value: user?.petCount ?? 0,
      color: 'var(--ws-emerald)',
      icon: <PixelCreatureIcon size={13} className="shrink-0 text-[var(--ws-emerald)]" />,
    },
    {
      key: 'streak',
      label: t('dashboard:profile.streak'),
      value: user?.streakDays ?? 0,
      color: 'var(--ws-brass)',
      icon: <PixelFlameIcon size={13} className="shrink-0 text-[var(--ws-brass)]" />,
    },
  ];

  return (
    <section className="specimen-mount p-2.5 md:p-4 md:pt-5 relative">
      <span className="hidden md:block washi-tape -top-2 right-6 rotate-2" aria-hidden="true" />

      {/* Ledger Pass Header (Desktop) */}
      <div className="hidden md:flex items-start justify-between gap-2 pb-2.5 mb-3 journal-divider">
        <div className="min-w-0">
          <div className="flex items-center gap-1.5">
            <span className="w-2 h-2 bg-[var(--ws-brass)] shrink-0" />
            <h3 className="font-pixel text-sm sm:text-base font-bold text-[var(--ws-ink)] truncate">
              {t('dashboard:profile.title')}
            </h3>
          </div>
          <p className="text-xs text-[var(--ws-text-secondary)] font-sans mt-0.5 truncate">
            {t('dashboard:profile.subtitle')}
          </p>
        </div>
        <span className="ink-stamp shrink-0 font-pixel text-[11px] font-bold">
          {t('dashboard:profile.level', { level: user?.level ?? 1 })}
        </span>
      </div>

      {/* Avatar & Trainer Identity */}
      <div className="flex items-center justify-between gap-2.5 pb-2 md:pb-3 mb-2 md:mb-3 border-b border-dotted border-[var(--ws-border-color)]">
        <div className="flex items-center gap-2.5 md:gap-3 min-w-0">
          <div className="w-9 h-9 md:w-12 md:h-12 shrink-0 border-2 border-[var(--ws-border-color)] overflow-hidden bg-[var(--ws-bg-inset)] pixel-frame-sunken">
            <img
              src={
                user?.avatarUrl ??
                'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1779778616/subtitute_jg49qb.jpg'
              }
              alt={t('common:fallbacks.avatar')}
              className="w-full h-full object-cover pixel-art"
            />
          </div>
          <div className="min-w-0">
            <h4 className="font-pixel text-sm md:text-base font-bold text-[var(--ws-brass)] truncate">
              {user?.username ?? t('common:fallbacks.trainer')}
            </h4>
            <span className="md:hidden font-pixel text-[11px] font-bold" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('dashboard:profile.level', { level: user?.level ?? 1 })}
            </span>
          </div>
        </div>

        <Link to="/profile" className="md:hidden shrink-0 no-underline">
          <SoulButton
            variant="ghost"
            size="sm"
            rightIcon={<PixelArrowIcon size={11} />}
            className="!py-1 !px-2.5 !text-xs"
          >
            {t('common:book.controls.profile')}
          </SoulButton>
        </Link>
      </div>

      {/* Ruled Ledger Stats: 4-col compact row on Mobile, 2x2 dotted ledger on Desktop */}
      <div className="grid grid-cols-4 md:grid-cols-2 gap-1.5 md:gap-x-4 md:gap-y-2 md:mb-3 text-sm">
        {stats.map((stat) => (
          <div
            key={stat.key}
            className="flex flex-col md:flex-row items-center md:justify-between gap-0.5 md:gap-2 py-1 md:py-1.5 md:border-b md:border-dotted border-[var(--ws-border-color)]"
          >
            <div className="flex items-center gap-1 md:gap-1.5 min-w-0 text-[11px] md:text-xs text-[var(--ws-text-secondary)]">
              {stat.icon}
              <span className="truncate">{stat.label}</span>
            </div>
            <span
              className="font-mono text-xs md:text-sm font-bold shrink-0 tabular-nums"
              style={{ color: stat.color }}
            >
              {stat.value}
            </span>
          </div>
        ))}
      </div>

      {/* Pass Detail Action (Desktop) */}
      <div className="hidden md:block pt-2 border-t border-dotted border-[var(--ws-border-color)]">
        <Link to="/profile" className="w-full block">
          <SoulButton
            variant="ghost"
            fullWidth
            size="sm"
            rightIcon={<PixelArrowIcon size={11} />}
          >
            {t('dashboard:profile.detail_btn')}
          </SoulButton>
        </Link>
      </div>
    </section>
  );
};

export default ProfileCard;
