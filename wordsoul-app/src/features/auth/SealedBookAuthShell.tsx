import React from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { ArrowLeft, BookLock, Moon, Sun } from 'lucide-react';
import { useSettings } from '../../store/SettingsContext';
import { LanguageSwitcher } from '../../shared/components/LanguageSwitcher';

interface SealedBookAuthShellProps {
  title: string;
  children: React.ReactNode;
}

export const SealedBookAuthShell: React.FC<SealedBookAuthShellProps> = ({ title, children }) => {
  const { t } = useTranslation(['auth', 'common']);
  const { isDarkMode, toggleTheme, getSetting } = useSettings();
  const appName = getSetting('WebAppName') || 'WordSoul';

  return (
    <div className="min-h-[100dvh] w-screen desk-bg flex flex-col justify-between p-3 sm:p-6 overflow-y-auto">
      {/* Top Desk Corner Utilities */}
      <div className="w-full max-w-[1680px] mx-auto flex items-center justify-between gap-2">
        <Link
          to="/"
          className="desk-tool inline-flex items-center gap-1.5 px-3.5 py-1.5 text-sm font-pixel font-bold no-underline"
        >
          <ArrowLeft className="w-4 h-4" />
          <span>{t('auth:cover.back_home')}</span>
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
            aria-label="Toggle theme"
          >
            {isDarkMode ? (
              <Sun className="w-4 h-4" style={{ color: 'var(--ws-amber)' }} />
            ) : (
              <Moon className="w-4 h-4" style={{ color: 'var(--ws-ink)' }} />
            )}
          </button>
          <LanguageSwitcher />
        </div>
      </div>

      {/* Centered Sealed Hardcover Book */}
      <main className="my-auto py-6 flex items-center justify-center">
        <div className="book-cover relative w-full max-w-[540px] p-5 sm:p-8">
          {/* Brass Corner Caps */}
          <span
            aria-hidden="true"
            className="absolute top-0 left-0 w-5 h-5 border-b-2 border-r-2"
            style={{ borderColor: '#d97706', backgroundColor: 'rgba(217, 119, 6, 0.2)' }}
          />
          <span
            aria-hidden="true"
            className="absolute top-0 right-0 w-5 h-5 border-b-2 border-l-2"
            style={{ borderColor: '#d97706', backgroundColor: 'rgba(217, 119, 6, 0.2)' }}
          />
          <span
            aria-hidden="true"
            className="absolute bottom-0 left-0 w-5 h-5 border-t-2 border-r-2"
            style={{ borderColor: '#d97706', backgroundColor: 'rgba(217, 119, 6, 0.2)' }}
          />
          <span
            aria-hidden="true"
            className="absolute bottom-0 right-0 w-5 h-5 border-t-2 border-l-2"
            style={{ borderColor: '#d97706', backgroundColor: 'rgba(217, 119, 6, 0.2)' }}
          />

          {/* Spine Ribbing (Left side aesthetic strip) */}
          <div
            aria-hidden="true"
            className="hidden sm:block absolute left-3 top-4 bottom-4 w-2 border-r"
            style={{ borderColor: 'rgba(251, 191, 36, 0.25)' }}
          />

          {/* Cover Embossed Header */}
          <div className="text-center mb-5 space-y-1.5">
            <div className="inline-flex items-center gap-1.5 px-3 py-0.5 border border-amber-500/40 bg-black/20 text-xs font-mono tracking-widest text-amber-300">
              <BookLock className="w-3.5 h-3.5" />
              <span>{t('auth:cover.sealed_label')}</span>
            </div>
            <div className="font-pixel text-base tracking-widest text-[#f3ead8] uppercase">
              {appName} · {t('auth:cover.edition')}
            </div>
          </div>

          {/* Central Parchment Nameplate Plate */}
          <div className="page-left p-5 sm:p-7">
            <h1 className="font-pixel text-2xl sm:text-3xl font-bold text-center mb-5">
              {title}
            </h1>
            {children}
          </div>
        </div>
      </main>

      <div className="h-4" />
    </div>
  );
};

export default SealedBookAuthShell;
