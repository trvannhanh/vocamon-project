import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { BookOpen, Compass, LogIn, Moon, Sun } from 'lucide-react';
import Card from '../shared/components/Card';
import { fetchVocabularySets } from '../services/vocabularySet';
import Skeleton from '../shared/components/Skeleton';
import type { VocabularySetDto } from '../types/VocabularySetDto';
import OnboardingFlow from '../features/onboarding/OnboardingFlow';
import { useAuth } from '../hooks/Auth/useAuth';
import { useSettings } from '../store/SettingsContext';
import { getLocalizedErrorMessage } from '../utils/errorMapper';
import { LanguageSwitcher } from '../shared/components/LanguageSwitcher';

const Home: React.FC = () => {
  const { t } = useTranslation(['common', 'vocabulary', 'header']);
  const { user } = useAuth();
  const { getSetting, isDarkMode, toggleTheme } = useSettings();
  const [vocabularySets, setVocabularySets] = useState<VocabularySetDto[]>([]);
  const [loading, setLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);
  const [showOnboarding, setShowOnboarding] = useState(false);

  useEffect(() => {
    setLoading(true);
    fetchVocabularySets()
      .then((data) => {
        setVocabularySets(data);
        setLoading(false);
      })
      .catch((err) => {
        setError(getLocalizedErrorMessage(err));
        setLoading(false);
        console.error('Error fetching vocabulary sets:', err);
      });
  }, []);

  const appName = getSetting('WebAppName') || 'WordSoul';
  const appLogo =
    getSetting('WebAppLogo') ||
    'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759222012/egg-logo_pflvdz.png';

  return (
    <div className="min-h-[100dvh] w-full desk-bg flex flex-col">
      {/* Top Desk Corners (Lightweight entry bar, no bulky header) */}
      <header className="w-full max-w-[1680px] mx-auto px-3 sm:px-6 py-3 flex items-center justify-between gap-3">
        <Link to="/" className="desk-tool inline-flex items-center gap-2 px-3 py-1.5 no-underline">
          <img src={appLogo} alt={appName} className="w-6 h-6 object-contain" />
          <span className="font-pixel text-base font-bold tracking-wide">{appName}</span>
        </Link>

        <div className="flex items-center gap-2">
          <button
            type="button"
            onClick={toggleTheme}
            className="desk-tool inline-flex items-center justify-center w-9 h-8 cursor-pointer"
            title={
              isDarkMode
                ? t('common:book.controls.theme_midnight')
                : t('common:book.controls.theme_daylight')
            }
            aria-label={
              isDarkMode
                ? t('common:book.controls.theme_midnight')
                : t('common:book.controls.theme_daylight')
            }
          >
            {isDarkMode ? (
              <Sun className="w-4 h-4" style={{ color: 'var(--ws-amber)' }} />
            ) : (
              <Moon className="w-4 h-4" style={{ color: 'var(--ws-ink)' }} />
            )}
          </button>

          <LanguageSwitcher />

          {user ? (
            <Link
              to="/home"
              className="pixel-btn-base pixel-btn-amber !min-h-[36px] !py-1 !px-3.5 text-sm no-underline"
            >
              <BookOpen className="w-4 h-4" />
              <span>{t('common:landing.cta_enter_book')}</span>
            </Link>
          ) : (
            <Link
              to="/login"
              className="desk-tool inline-flex items-center gap-1.5 px-3.5 py-1.5 text-sm font-pixel font-bold no-underline"
            >
              <LogIn className="w-4 h-4" style={{ color: 'var(--ws-brass)' }} />
              <span>{t('common:landing.cta_open_atlas')}</span>
            </Link>
          )}
        </div>
      </header>

      {/* Presentation Hero Plate */}
      <section className="w-full max-w-[1680px] mx-auto px-3 sm:px-6 pt-2 pb-6">
        <div className="book-cover p-2 sm:p-2.5">
          <div className="page-right ruled-bg p-6 sm:p-10 grid grid-cols-1 lg:grid-cols-12 gap-6 items-center">
            <div className="lg:col-span-8 space-y-4">
              <div
                className="inline-flex items-center gap-2 px-3 py-1 text-sm font-pixel font-bold border"
                style={{
                  backgroundColor: 'var(--ws-paper-alt)',
                  borderColor: 'var(--ws-border-soft)',
                  color: 'var(--ws-brass)',
                }}
              >
                <Compass className="w-3.5 h-3.5" />
                <span>{t('common:landing.eyebrow')}</span>
              </div>

              <h1 className="font-pixel text-2xl sm:text-3xl lg:text-4xl font-bold leading-tight">
                {t('common:landing.headline')}
              </h1>

              <p
                className="font-sans text-base sm:text-lg max-w-3xl leading-relaxed"
                style={{ color: 'var(--ws-ink-muted)' }}
              >
                {t('common:landing.subline')}
              </p>

              <div className="pt-2 flex flex-wrap items-center gap-3">
                {user ? (
                  <Link to="/home" className="pixel-btn-base pixel-btn-amber no-underline">
                    <BookOpen className="w-4 h-4" />
                    <span>{t('common:landing.cta_enter_book')}</span>
                  </Link>
                ) : (
                  <>
                    <button
                      type="button"
                      onClick={() => setShowOnboarding(true)}
                      className="pixel-btn-base pixel-btn-amber"
                    >
                      <Compass className="w-4 h-4" />
                      <span>{t('common:landing.cta_field')}</span>
                    </button>

                    <Link to="/login" className="pixel-btn-base pixel-btn-ghost no-underline">
                      <LogIn className="w-4 h-4" />
                      <span>{t('common:landing.cta_open_atlas')}</span>
                    </Link>
                  </>
                )}
              </div>
            </div>

            {/* Right Sanctuary Stamp Preview */}
            <div className="lg:col-span-4 dot-bg p-5 flex flex-col items-center justify-center text-center gap-3">
              <div className="flex items-center gap-4">
                <img
                  src="https://img.pokemondb.net/sprites/black-white/anim/normal/bulbasaur.gif"
                  alt="Bulbasaur"
                  className="w-14 h-14 object-contain pixel-art sprite-bob"
                />
                <img
                  src="https://img.pokemondb.net/sprites/black-white/anim/normal/charmander.gif"
                  alt="Charmander"
                  className="w-14 h-14 object-contain pixel-art sprite-bob"
                  style={{ animationDelay: '0.4s' }}
                />
                <img
                  src="https://img.pokemondb.net/sprites/black-white/anim/normal/squirtle.gif"
                  alt="Squirtle"
                  className="w-14 h-14 object-contain pixel-art sprite-bob"
                  style={{ animationDelay: '0.8s' }}
                />
              </div>
              <div className="font-mono text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                SRS SM-2 · Vocadex · Battle Arena
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* Region Vocabulary Sets Preview */}
      <main className="w-full max-w-[1680px] mx-auto px-3 sm:px-6 pb-8 flex-1">
        <div
          className="page-left p-5 sm:p-6 space-y-5"
          style={{ borderColor: 'var(--ws-border)' }}
        >
          <div
            className="flex flex-wrap items-baseline justify-between gap-2 pb-3 border-b"
            style={{ borderColor: 'var(--ws-border-soft)' }}
          >
            <div>
              <h2 className="font-pixel text-xl sm:text-2xl font-bold">
                {t('common:landing.catalog_title')}
              </h2>
              <p className="text-sm mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                {t('common:landing.catalog_subtitle')}
              </p>
            </div>
            <Link
              to="/vocabularySet"
              className="font-pixel text-sm font-bold underline"
              style={{ color: 'var(--ws-soul)' }}
            >
              {t('common:buttons.see_more')}
            </Link>
          </div>

          {loading ? (
            <Skeleton type="cards" />
          ) : error ? (
            <div className="py-6 text-center text-base" style={{ color: 'var(--ws-crimson)' }}>
              {error}
            </div>
          ) : (
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-4">
              {vocabularySets.slice(0, 9).map((vocabularySet) => (
                <Card
                  key={vocabularySet.id}
                  title={vocabularySet.title}
                  description={vocabularySet.description || t('vocabulary:no_description')}
                  theme={vocabularySet.theme}
                  difficultyLevel={vocabularySet.difficultyLevel}
                  image={vocabularySet.imageUrl || ''}
                  vocabularySetid={vocabularySet.id}
                  isPublic={vocabularySet.isPublic}
                  isOwned={vocabularySet.isOwned}
                  createdByUsername={vocabularySet.createdByUsername || 'WordSoul'}
                />
              ))}
            </div>
          )}
        </div>
      </main>

      {showOnboarding && <OnboardingFlow onClose={() => setShowOnboarding(false)} />}
    </div>
  );
};

export default Home;
