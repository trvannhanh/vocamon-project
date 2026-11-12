import { useTranslation } from 'react-i18next';
import type { UserVocabularySetDto } from '../../../types/UserDto';
import type { VocabularySetProgressDto } from '../../../types/VocabularySetDto';

interface VocabSetHeroSectionProps {
  title: string;
  description: string | null;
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
  title, description, isPublic,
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

  return (
    <div
      className="double-ink relative overflow-hidden p-5 sm:p-6 flex flex-col items-center justify-center text-center"
      style={{
        backgroundImage: "url(https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759257741/zl6vjhfc09aa1_leyauw.gif)",
        backgroundSize: 'cover',
        backgroundPosition: 'center',
      }}
    >
      {/* Dark scrim for crisp readability */}
      <div className="absolute inset-0 bg-black/65" />

      {/* Top-right management buttons */}
      <div className="relative z-10 w-full flex justify-end items-center gap-2 mb-2">
        {!isPublic && (
          <span className="text-xs font-pixel text-gray-200 px-2 py-0.5 border border-gray-400/60 bg-black/50">
            {t('hero.private_badge')}
          </span>
        )}
        {isLoggedIn && userSetInfo && progress && (
          <button
            type="button"
            title={showProgress ? t('hero.hide_progress') : t('hero.show_progress')}
            onClick={onToggleProgress}
            className="w-8 h-8 flex items-center justify-center border border-white/30 bg-black/50 hover:bg-black/70 text-white transition"
          >
            <svg className="w-3.5 h-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z" />
            </svg>
          </button>
        )}
        {isLoggedIn && userSetInfo && !isOwner && (
          <button
            type="button"
            title={unregistering ? t('hero.unregistering') : t('hero.unregister')}
            disabled={unregistering}
            onClick={onUnregister}
            className="w-8 h-8 flex items-center justify-center border border-red-400/50 bg-red-900/70 hover:bg-red-800 text-white transition disabled:opacity-50"
          >
            <svg className="w-3.5 h-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        )}
        {isOwner && (
          <button
            type="button"
            title={t('hero.edit_set')}
            onClick={onEdit}
            className="w-8 h-8 flex items-center justify-center border border-white/30 bg-black/50 hover:bg-black/70 text-white transition"
          >
            <svg className="w-3.5 h-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15.232 5.232l3.536 3.536M9 11l-6 6v3h3l6-6-3-3zm6-6l3 3" />
            </svg>
          </button>
        )}
        {isOwner && !isPublic && (
          <button
            type="button"
            title={publishing ? t('hero.publishing') : t('hero.publish_set')}
            disabled={publishing}
            onClick={onPublish}
            className="w-8 h-8 flex items-center justify-center border border-emerald-400/50 bg-emerald-800/80 hover:bg-emerald-700 text-white transition disabled:opacity-50"
          >
            <svg className="w-3.5 h-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M3.055 11H5a2 2 0 012 2v1a2 2 0 002 2 2 2 0 012 2v2.945M8 3.935V5.5A2.5 2.5 0 0010.5 8h.5a2 2 0 012 2 2 2 0 104 0 2 2 0 012-2h1.064M15 20.488V18a2 2 0 012-2h3.064" />
            </svg>
          </button>
        )}
      </div>

      {/* Center content */}
      <div className="relative z-10 flex flex-col items-center gap-2.5 max-w-xl">
        <h2 className="font-display-serif text-2xl font-bold text-white drop-shadow">{title}</h2>
        {description && (
          <p className="text-sm font-noto text-gray-200 leading-relaxed">{description}</p>
        )}

        <div className="flex items-center gap-3 mt-1.5 flex-wrap justify-center font-pixel">
          {isLoggedIn ? (
            <button
              type="button"
              disabled={isLoading || (userSetInfo?.isCompleted ?? false)}
              onClick={onLearnOrRegister}
              className="flex items-center gap-2 px-5 py-2 border border-amber-300 text-xs font-bold transition disabled:opacity-60"
              style={{ background: 'var(--ws-amber)', color: '#ffffff' }}
            >
              {isLoading ? t('hero.opening_session') : userSetInfo ? (userSetInfo.isCompleted ? t('hero.completed') : t('hero.enter_session')) : t('hero.register_and_learn')}
            </button>
          ) : (
            <button
              type="button"
              onClick={onNavigateToLogin}
              className="flex items-center gap-2 px-5 py-2 border border-amber-300 text-xs font-bold transition"
              style={{ background: 'var(--ws-amber)', color: '#ffffff' }}
            >
              {t('hero.login_to_learn')}
            </button>
          )}
          {isLoggedIn && (
            <button
              type="button"
              disabled={petsLoading}
              onClick={onShowPets}
              className="flex items-center gap-2 px-4 py-2 border border-white/40 bg-black/55 hover:bg-black/75 text-white text-xs font-bold transition disabled:opacity-60"
            >
              {petsLoading ? t('hero.loading_short') : t('hero.creatures_in_region')}
            </button>
          )}
        </div>
      </div>

      {/* Bottom: session progress bar */}
      {isLoggedIn && progress && (
        <div className="relative z-10 w-full max-w-lg mt-4 px-3 py-2 bg-black/55 border border-white/15">
          <div className="flex items-center gap-3">
            <span className="text-xs font-pixel text-gray-200 shrink-0 whitespace-nowrap">
              {t('hero.sessions_count', { count: n })}
              {nextMilestone && <span className="text-amber-300"> / {nextMilestone}</span>}
            </span>
            <div className="relative flex-1 h-1.5 bg-gray-700 overflow-visible">
              <div
                className="h-1.5 transition-all"
                style={{ width: `${barPct}%`, background: 'var(--ws-amber)' }}
              />
              {SESSION_MILESTONES.map(m => {
                const pos = (m / maxMilestone) * 100;
                const done = n >= m;
                return (
                  <div
                    key={m}
                    title={t('hero.sessions_count', { count: m })}
                    className={`absolute top-1/2 -translate-y-1/2 w-2 h-2 border ${done ? 'bg-amber-400 border-amber-200' : 'bg-gray-600 border-gray-500'}`}
                    style={{ left: `calc(${pos}% - 4px)` }}
                  />
                );
              })}
            </div>
            <span className="text-xs font-pixel text-gray-300 shrink-0">50</span>
          </div>
        </div>
      )}
    </div>
  );
};

export default VocabSetHeroSection;
