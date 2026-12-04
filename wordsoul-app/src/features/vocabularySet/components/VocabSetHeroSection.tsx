import { useTranslation } from 'react-i18next';
import type { UserVocabularySetDto } from '../../../types/UserDto';
import type { VocabularySetProgressDto } from '../../../types/VocabularySetDto';
import {
  PixelChartIcon,
  PixelCloseIcon,
  PixelEditIcon,
  PixelGlobeIcon,
  PixelLockIcon,
} from '../../../shared/components/pixel-icons/PixelIcons';
import { SoulButton } from '../../../shared/components/soul-ui/SoulButton';
import { resolveBiomeBackdrop } from '../../../shared/utils/biomeBackdrop';

interface VocabSetHeroSectionProps {
  title: string;
  description: string | null;
  theme?: string | null;
  imageUrl?: string | null;
  isPublic: boolean;
  isLoggedIn: boolean;
  // Primary actions
  userSetInfo: UserVocabularySetDto | null;
  isLoading: boolean;
  onLearnOrRegister: () => void;
  onNavigateToLogin: () => void;
  petsLoading: boolean;
  onShowPets: () => void;
  // Management (top-right)
  isOwner: boolean;
  unregistering: boolean;
  onUnregister: () => void;
  publishing: boolean;
  onPublish: () => void;
  onEdit: () => void;
  // Progress toggle
  progress: VocabularySetProgressDto | null;
  showProgress: boolean;
  onToggleProgress: () => void;
}

const SESSION_MILESTONES = [5, 10, 25, 50];

const VocabSetHeroSection: React.FC<VocabSetHeroSectionProps> = ({
  title, description, theme, imageUrl, isPublic,
  isLoggedIn, userSetInfo, isLoading, onLearnOrRegister, onNavigateToLogin,
  petsLoading, onShowPets,
  isOwner, unregistering, onUnregister, publishing, onPublish, onEdit,
  progress, showProgress, onToggleProgress,
}) => {
  const { t } = useTranslation('vocabulary');
  const n = progress?.totalCompletedSession ?? 0;
  const maxMilestone = SESSION_MILESTONES[SESSION_MILESTONES.length - 1];
  const barPct = Math.min((n / maxMilestone) * 100, 100);
  const nextMilestone = SESSION_MILESTONES.find(m => m > n);
  const backdrop = resolveBiomeBackdrop(theme, imageUrl);

  return (
    <div
      className="double-ink relative overflow-hidden p-5 sm:p-6 flex flex-col items-center justify-center text-center"
      style={
        backdrop?.imageUrl
          ? {
              backgroundImage: `url(${backdrop.imageUrl})`,
              backgroundSize: 'cover',
              backgroundPosition: 'center',
            }
          : {
              backgroundImage: backdrop?.fallbackGradient,
              backgroundColor: 'var(--ws-cover)',
            }
      }
    >
      {/* Scrim for crisp readability */}
      <div className="absolute inset-0 bg-[#0d111a]/65" />

      {/* Top-right management buttons */}
      <div className="relative z-10 w-full flex justify-end items-center gap-2 mb-2">
        {!isPublic && (
          <span className="inline-flex items-center gap-1.5 text-xs font-pixel text-[#fbf7ed] px-2.5 py-1 border border-amber-200/45 bg-[#0d111a]/60">
            <PixelLockIcon size={12} />
            <span>{t('hero.private_badge')}</span>
          </span>
        )}
        {isLoggedIn && userSetInfo && progress && (
          <button
            type="button"
            title={showProgress ? t('hero.hide_progress') : t('hero.show_progress')}
            aria-label={showProgress ? t('hero.hide_progress') : t('hero.show_progress')}
            onClick={onToggleProgress}
            className="w-11 h-11 sm:w-9 sm:h-9 flex items-center justify-center border-2 border-amber-100/45 bg-[#0d111a]/65 hover:bg-[#0d111a]/85 text-[#fbf7ed] transition-colors cursor-pointer"
          >
            <PixelChartIcon size={15} />
          </button>
        )}
        {isLoggedIn && userSetInfo && !isOwner && (
          <button
            type="button"
            title={unregistering ? t('hero.unregistering') : t('hero.unregister')}
            aria-label={unregistering ? t('hero.unregistering') : t('hero.unregister')}
            disabled={unregistering}
            onClick={onUnregister}
            className="w-11 h-11 sm:w-9 sm:h-9 flex items-center justify-center border-2 border-red-400/60 bg-red-900/80 hover:bg-red-800 text-[#fff7ed] transition-colors disabled:opacity-50 cursor-pointer"
          >
            <PixelCloseIcon size={15} />
          </button>
        )}
        {isOwner && (
          <button
            type="button"
            title={t('hero.edit_set')}
            aria-label={t('hero.edit_set')}
            onClick={onEdit}
            className="w-11 h-11 sm:w-9 sm:h-9 flex items-center justify-center border-2 border-amber-100/45 bg-[#0d111a]/65 hover:bg-[#0d111a]/85 text-[#fbf7ed] transition-colors cursor-pointer"
          >
            <PixelEditIcon size={15} />
          </button>
        )}
        {isOwner && !isPublic && (
          <button
            type="button"
            title={publishing ? t('hero.publishing') : t('hero.publish_set')}
            aria-label={publishing ? t('hero.publishing') : t('hero.publish_set')}
            disabled={publishing}
            onClick={onPublish}
            className="w-11 h-11 sm:w-9 sm:h-9 flex items-center justify-center border-2 border-emerald-400/60 bg-emerald-800/85 hover:bg-emerald-700 text-[#fbf7ed] transition-colors disabled:opacity-50 cursor-pointer"
          >
            <PixelGlobeIcon size={15} />
          </button>
        )}
      </div>

      {/* Center content */}
      <div className="relative z-10 flex flex-col items-center gap-2.5 max-w-xl">
        <h2 className="font-pixel text-2xl font-bold text-[#fbf7ed] drop-shadow">{title}</h2>
        {description && (
          <p className="text-sm font-noto text-[#ede2cb] leading-relaxed">{description}</p>
        )}

        <div className="flex items-center gap-3 mt-1.5 flex-wrap justify-center">
          {isLoggedIn ? (
            <SoulButton
              type="button"
              variant="amber"
              size="sm"
              disabled={isLoading || (userSetInfo?.isCompleted ?? false)}
              onClick={onLearnOrRegister}
            >
              {isLoading ? t('hero.opening_session') : userSetInfo ? (userSetInfo.isCompleted ? t('hero.completed') : t('hero.enter_session')) : t('hero.register_and_learn')}
            </SoulButton>
          ) : (
            <SoulButton
              type="button"
              variant="amber"
              size="sm"
              onClick={onNavigateToLogin}
            >
              {t('hero.login_to_learn')}
            </SoulButton>
          )}
          {isLoggedIn && (
            <SoulButton
              type="button"
              variant="soul"
              size="sm"
              disabled={petsLoading}
              onClick={onShowPets}
            >
              {petsLoading ? t('hero.loading_short') : t('hero.creatures_in_region')}
            </SoulButton>
          )}
        </div>
      </div>

      {/* Bottom: session progress bar */}
      {isLoggedIn && progress && (
        <div className="relative z-10 w-full max-w-lg mt-4 px-3 py-2 bg-[#0d111a]/60 border-2 border-amber-100/30">
          <div className="flex items-center gap-3">
            <span className="text-xs font-pixel text-[#f3ead8] shrink-0 whitespace-nowrap tabular-nums">
              {t('hero.sessions_count', { count: n })}
              {nextMilestone && <span className="text-amber-300"> / {nextMilestone}</span>}
            </span>
            <div className="relative flex-1 h-2 bg-[#0d111a]/70 border border-amber-100/30 overflow-visible">
              <div
                className="h-full transition-[width] duration-300"
                style={{ width: `${barPct}%`, background: 'var(--ws-amber)' }}
              />
              {SESSION_MILESTONES.map(m => {
                const pos = (m / maxMilestone) * 100;
                const done = n >= m;
                return (
                  <div
                    key={m}
                    title={t('hero.sessions_count', { count: m })}
                    className={`absolute top-1/2 -translate-y-1/2 w-2.5 h-2.5 border ${done ? 'bg-amber-400 border-amber-200' : 'bg-stone-700 border-stone-500'}`}
                    style={{ left: `calc(${pos}% - 5px)` }}
                  />
                );
              })}
            </div>
            <span className="text-xs font-mono font-bold text-[#ede2cb] shrink-0 tabular-nums">50</span>
          </div>
        </div>
      )}
    </div>
  );
};

export default VocabSetHeroSection;
