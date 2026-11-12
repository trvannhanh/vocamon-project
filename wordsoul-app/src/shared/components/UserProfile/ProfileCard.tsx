import React from 'react';
import { Link } from 'react-router-dom';
import { Award, Shield, Flame, UserCheck } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useAuth } from '../../../hooks/Auth/useAuth';
import { SoulCard } from '../soul-ui/SoulCard';
import { SoulButton } from '../soul-ui/SoulButton';
import { SoulBadge } from '../soul-ui/SoulBadge';

const ProfileCard: React.FC = () => {
  const { t } = useTranslation(['dashboard', 'common']);
  const { user } = useAuth();

  return (
    <SoulCard
      variant="raised"
      notched
      padding="sm"
      title={t('dashboard:profile.title')}
      subtitle={t('dashboard:profile.subtitle')}
      action={
        <SoulBadge variant="b1" size="sm">
          {t('dashboard:profile.level', { level: user?.level ?? 1 })}
        </SoulBadge>
      }
      footer={
        <Link to="/profile" className="w-full">
          <SoulButton variant="ghost" fullWidth size="sm">
            {t('dashboard:profile.detail_btn')}
          </SoulButton>
        </Link>
      }
    >
      {/* Avatar & Trainer Info */}
      <div className="flex items-center gap-3 mb-3 pb-3 border-b border-[var(--ws-border-color)]">
        <div className="w-12 h-12 shrink-0 border-2 border-[var(--ws-border-color)] overflow-hidden bg-[var(--ws-bg-inset)] pixel-frame-sunken">
          <img
            src={
              user?.avatarUrl ??
              'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1779778616/subtitute_jg49qb.jpg'
            }
            alt={t('common:fallbacks.avatar')}
            className="w-full h-full object-cover pixel-art"
          />
        </div>
        <div className="min-w-0 flex-1">
          <h4 className="font-pixel text-sm sm:text-base font-bold text-[var(--ws-brass)] truncate">
            {user?.username ?? t('common:fallbacks.trainer')}
          </h4>
          <span className="text-xs text-[var(--ws-text-secondary)] font-sans">
            WordSoul
          </span>
        </div>
      </div>

      {/* 4 Core Stats Grid */}
      <div className="grid grid-cols-2 gap-2 text-sm">
        <div className="p-2.5 bg-[var(--ws-bg-inset)] border border-[var(--ws-border-color)]">
          <div className="flex items-center gap-1 text-xs text-[var(--ws-text-secondary)] mb-0.5">
            <Award className="w-3.5 h-3.5 text-[var(--ws-brass)]" />
            <span>{t('dashboard:profile.xp')}</span>
          </div>
          <div className="font-pixel text-base font-bold text-[var(--ws-brass)]">
            {user?.totalXP?.toLocaleString() ?? 0}
          </div>
        </div>

        <div className="p-2.5 bg-[var(--ws-bg-inset)] border border-[var(--ws-border-color)]">
          <div className="flex items-center gap-1 text-xs text-[var(--ws-text-secondary)] mb-0.5">
            <Shield className="w-3.5 h-3.5 text-[var(--ws-soul)]" />
            <span>{t('dashboard:profile.ap')}</span>
          </div>
          <div className="font-pixel text-base font-bold text-[var(--ws-soul)]">
            {user?.totalAP?.toLocaleString() ?? 0}
          </div>
        </div>

        <div className="p-2.5 bg-[var(--ws-bg-inset)] border border-[var(--ws-border-color)]">
          <div className="flex items-center gap-1 text-xs text-[var(--ws-text-secondary)] mb-0.5">
            <UserCheck className="w-3.5 h-3.5 text-[var(--ws-emerald)]" />
            <span>{t('dashboard:profile.pets')}</span>
          </div>
          <div className="font-pixel text-base font-bold text-[var(--ws-emerald)]">
            {user?.petCount ?? 0}
          </div>
        </div>

        <div className="p-2.5 bg-[var(--ws-bg-inset)] border border-[var(--ws-border-color)]">
          <div className="flex items-center gap-1 text-xs text-[var(--ws-text-secondary)] mb-0.5">
            <Flame className="w-3.5 h-3.5 text-[var(--ws-amber)]" />
            <span>{t('dashboard:profile.streak')}</span>
          </div>
          <div className="font-pixel text-base font-bold text-[var(--ws-amber)]">
            {user?.streakDays ?? 0}
          </div>
        </div>
      </div>
    </SoulCard>
  );
};

export default ProfileCard;
