import React, { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import {
  PixelArrowIcon,
  PixelBellIcon,
  PixelBookIcon,
  PixelCloseBookIcon,
  PixelCloseIcon,
  PixelMoonIcon,
  PixelSpeakerIcon,
  PixelSunIcon,
  PixelUserIcon,
} from '../pixel-icons/PixelIcons';
import { soundEngine, useAudioPreferences } from '../../audio/soundEngine';
import { useAuth } from '../../../hooks/Auth/useAuth';
import { useSettings } from '../../../store/SettingsContext';
import { useNotifications } from '../../../hooks/Notification/useNotifications';
import { useFCM } from '../../../hooks/useFCM';
import {
  deleteNotification,
  fetchNotifications,
  markReadAllNotifications,
  markReadNotifications,
} from '../../../services/notification';
import type { NotificationDto } from '../../../types/NotificationDto';
import { LanguageSwitcher } from '../LanguageSwitcher';
import type { BookChapterDef } from './bookChapters';

interface DeskCornerBarProps {
  chapter: BookChapterDef;
  isAppendix?: boolean;
  onBeforeCloseBook?: () => void;
}

export const DeskCornerBar: React.FC<DeskCornerBarProps> = ({
  chapter,
  isAppendix = false,
  onBeforeCloseBook,
}) => {
  const { t } = useTranslation(['common', 'header']);
  const { t: tCommon } = useTranslation('common');
  const { user, logout } = useAuth();
  const { getSetting, isDarkMode, toggleTheme } = useSettings();
  const { notifications, setNotifications } = useNotifications(user?.id);
  useFCM(!!user);

  const [isNotifOpen, setIsNotifOpen] = useState(false);
  const [isAudioOpen, setIsAudioOpen] = useState(false);
  const audioPrefs = useAudioPreferences();
  const navigate = useNavigate();

  const unreadCount = useMemo(
    () => notifications.filter((n) => !n.isRead).length,
    [notifications],
  );

  useEffect(() => {
    if (user?.id) {
      fetchNotifications()
        .then((data) => setNotifications(data))
        .catch((error) => console.error('Failed to fetch notifications:', error));
    }
  }, [user?.id, setNotifications]);

  const handleMarkRead = (id: number) => {
    markReadNotifications(id)
      .then(() => {
        setNotifications((prev) => prev.map((n) => (n.id === id ? { ...n, isRead: true } : n)));
      })
      .catch((error) => console.error('Failed to mark notification as read:', error));
  };

  const handleDelete = (id: number) => {
    deleteNotification(id)
      .then(() => {
        setNotifications((prev) => prev.filter((n) => n.id !== id));
      })
      .catch((error) => console.error('Failed to delete notification:', error));
  };

  const handleMarkAllRead = () => {
    markReadAllNotifications()
      .then(() => {
        setNotifications((prev) => prev.map((n) => ({ ...n, isRead: true })));
      })
      .catch((error) => console.error('Failed to mark all read:', error));
  };

  const handleActionClick = (notif: NotificationDto) => {
    if (!notif.isRead) {
      handleMarkRead(notif.id);
    }
    if (notif.actionUrl) {
      navigate(notif.actionUrl);
      setIsNotifOpen(false);
    }
  };

  const handleLogout = () => {
    onBeforeCloseBook?.();
    logout();
    navigate('/login');
  };

  const appName = getSetting('WebAppName') || 'WordSoul';
  const appLogo =
    getSetting('WebAppLogo') ||
    'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759222012/egg-logo_pflvdz.png';

  return (
    <>
      <div className="shrink-0 w-full px-2 sm:px-4 pt-[max(0.375rem,env(safe-area-inset-top))] pb-1 flex items-center justify-between gap-1 sm:gap-2 z-40">
        {/* Top-Left Desk Plate: Pixel Crest + Folio Tag */}
        <div className="flex items-center gap-2 min-w-0">
          <Link
            to={user ? '/home' : '/'}
            className="inline-flex items-center justify-center sm:justify-start gap-2 min-w-[44px] h-11 sm:min-w-0 sm:h-auto px-1 sm:px-1.5 py-0.5 no-underline shrink-0 group"
            title={appName}
            aria-label={appName}
          >
            <img src={appLogo} alt={appName} className="w-7 h-7 sm:w-6 sm:h-6 object-contain pixel-art group-hover:scale-105 transition-transform" />
            <span
              className="hidden min-[430px]:inline font-bitmap text-sm sm:text-base font-bold tracking-wider"
              style={{ color: 'var(--ws-ink)', textShadow: '1px 1px 0 var(--ws-paper-back)' }}
            >
              {appName}
            </span>
          </Link>

          <div
            className="hidden sm:inline-flex items-center gap-2 px-2.5 py-1 text-xs border-l-2"
            style={{
              borderColor: 'var(--ws-brass)',
              color: 'var(--ws-ink)',
            }}
          >
            <PixelBookIcon size={14} style={{ color: 'var(--ws-brass)' }} />
            <span className="font-bitmap text-[11px] font-bold" style={{ color: 'var(--ws-brass)' }}>
              {tCommon(chapter.shortKey)}
            </span>
            <span style={{ color: 'var(--ws-ink-muted)' }}>/</span>
            <span className="font-pixel text-xs font-semibold truncate max-w-[240px]" style={{ color: 'var(--ws-ink-muted)' }}>
              {isAppendix ? t('common:book.controls.appendix') : tCommon(chapter.titleKey)}
            </span>
          </div>
        </div>

        {/* Top-Right Desk Corner: Pixel Brass Desk Tools */}
        <div className="flex items-center gap-1 sm:gap-2 shrink-0">
          {user && (
            <button
              type="button"
              onClick={() => setIsNotifOpen(true)}
              className="desk-tool relative inline-flex items-center justify-center w-11 h-11 sm:w-9 sm:h-8 cursor-pointer"
              title={t('common:book.controls.notifications')}
              aria-label={t('common:book.controls.notifications')}
            >
              <PixelBellIcon
                size={15}
                style={{ color: unreadCount > 0 ? 'var(--ws-amber)' : 'var(--ws-ink)' }}
              />
              {unreadCount > 0 && (
                <span
                  className="absolute -top-1.5 -right-1.5 min-w-[18px] h-[18px] px-1 flex items-center justify-center text-[11px] font-mono font-bold tabular-nums text-white"
                  style={{ backgroundColor: 'var(--ws-crimson)', border: '2px solid var(--ws-border)' }}
                >
                  {unreadCount}
                </span>
              )}
            </button>
          )}

          {/* Quick Audio Control & Mixer Popover */}
          <div className="relative">
            <button
              type="button"
              onClick={() => setIsAudioOpen((open) => !open)}
              className="desk-tool relative inline-flex items-center justify-center w-11 h-11 sm:w-9 sm:h-8 cursor-pointer"
              title={t('common:book.controls.audio')}
              aria-label={t('common:book.controls.audio')}
              aria-expanded={isAudioOpen}
            >
              <PixelSpeakerIcon
                size={15}
                style={{ color: audioPrefs.muted ? 'var(--ws-ink-muted)' : 'var(--ws-brass)' }}
              />
              {audioPrefs.muted && (
                <span
                  aria-hidden="true"
                  className="absolute bottom-1 right-1 w-2 h-2"
                  style={{ backgroundColor: 'var(--ws-crimson)' }}
                />
              )}
            </button>

            {isAudioOpen && (
              <>
                <div
                  className="fixed inset-0 z-40"
                  onClick={() => setIsAudioOpen(false)}
                />
                <div
                  className="double-ink fixed right-2 left-2 top-14 sm:left-auto sm:top-auto sm:absolute sm:right-0 sm:mt-1.5 sm:w-64 p-3.5 z-50 space-y-3"
                  style={{ color: 'var(--ws-ink)' }}
                >
                  <div className="flex items-center justify-between gap-2">
                    <span className="font-pixel text-xs font-bold uppercase tracking-wider" style={{ color: 'var(--ws-brass)' }}>
                      {t('common:book.controls.audio')}
                    </span>
                    <button
                      type="button"
                      onClick={() => soundEngine.toggleMute()}
                      className="desk-tool px-2 py-0.5 text-[11px] font-pixel font-bold cursor-pointer"
                    >
                      {audioPrefs.muted
                        ? t('common:book.controls.audio_unmute')
                        : t('common:book.controls.audio_mute')}
                    </button>
                  </div>

                  <label className="block space-y-1">
                    <div className="flex items-center justify-between text-xs font-sans">
                      <span>{t('common:book.controls.audio_voice_label')}</span>
                      <span className="font-mono text-[11px]">{Math.round(audioPrefs.voiceVolume * 100)}%</span>
                    </div>
                    <input
                      type="range"
                      min={0}
                      max={100}
                      value={Math.round(audioPrefs.voiceVolume * 100)}
                      onChange={(e) =>
                        soundEngine.updatePreferences({ voiceVolume: Number(e.target.value) / 100 })
                      }
                      className="w-full accent-amber-600 cursor-pointer"
                    />
                  </label>

                  <label className="block space-y-1">
                    <div className="flex items-center justify-between text-xs font-sans">
                      <span>{t('common:book.controls.audio_ambience_label')}</span>
                      <span className="font-mono text-[11px]">
                        {audioPrefs.muted ? '0%' : `${Math.round(audioPrefs.ambienceVolume * 100)}%`}
                      </span>
                    </div>
                    <input
                      type="range"
                      min={0}
                      max={100}
                      value={Math.round(audioPrefs.ambienceVolume * 100)}
                      onChange={(e) =>
                        soundEngine.updatePreferences({
                          muted: false,
                          ambienceVolume: Number(e.target.value) / 100,
                        })
                      }
                      className="w-full accent-amber-600 cursor-pointer"
                    />
                  </label>

                  <div className="flex items-center justify-between pt-1 border-t" style={{ borderColor: 'var(--ws-border-soft)' }}>
                    <label className="inline-flex items-center gap-1.5 text-xs font-sans cursor-pointer">
                      <input
                        type="checkbox"
                        checked={audioPrefs.bgmEnabled}
                        onChange={(e) => soundEngine.updatePreferences({ bgmEnabled: e.target.checked })}
                      />
                      <span>{t('common:book.controls.audio_bgm_label')}</span>
                    </label>
                    <button
                      type="button"
                      onClick={() => soundEngine.playSfx('sfx_learn_correct', { comboCount: 2 })}
                      className="desk-tool px-2 py-0.5 text-[11px] font-pixel cursor-pointer"
                    >
                      {t('common:book.controls.audio_test_chime')}
                    </button>
                  </div>
                </div>
              </>
            )}
          </div>

          <button
            type="button"
            onClick={toggleTheme}
            className="desk-tool inline-flex items-center justify-center w-11 h-11 sm:w-9 sm:h-8 cursor-pointer"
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
              <PixelSunIcon size={15} style={{ color: 'var(--ws-amber)' }} />
            ) : (
              <PixelMoonIcon size={15} style={{ color: 'var(--ws-ink)' }} />
            )}
          </button>

          <LanguageSwitcher />

          {user ? (
            <>
              <Link
                to="/profile"
                className="desk-tool inline-flex items-center justify-center gap-1.5 w-11 h-11 sm:w-auto sm:h-8 sm:px-2.5 text-xs font-pixel no-underline"
                title={t('common:book.controls.profile')}
                aria-label={t('common:book.controls.profile')}
              >
                <PixelUserIcon size={14} style={{ color: 'var(--ws-soul)' }} />
                <span className="hidden sm:inline max-w-[140px] truncate font-bold">
                  {user.username}
                </span>
              </Link>

              <button
                type="button"
                onClick={handleLogout}
                className="desk-tool inline-flex items-center justify-center gap-1.5 w-11 h-11 sm:w-auto sm:h-8 sm:px-2.5 text-xs font-pixel cursor-pointer"
                title={t('common:book.controls.logout')}
                aria-label={t('common:book.controls.logout')}
              >
                <PixelCloseBookIcon size={14} style={{ color: 'var(--ws-crimson)' }} />
                <span className="hidden md:inline font-bold">{t('header:user.logout')}</span>
              </button>
            </>
          ) : (
            <Link
              to="/login"
              className="pixel-btn-base pixel-btn-amber sm:!min-h-[34px] !py-1 !px-3 text-xs no-underline"
            >
              <PixelArrowIcon direction="right" size={13} />
              <span>{t('header:user.login')}</span>
            </Link>
          )}
        </div>
      </div>

      {/* Notification Slide-out Sheet */}
      {isNotifOpen && (
        <div className="fixed inset-0 z-50 flex justify-end">
          <div
            className="absolute inset-0 bg-black/45"
            onClick={() => setIsNotifOpen(false)}
          />
          <aside
            className="relative w-full max-w-sm h-full flex flex-col border-l-2 shadow-2xl z-10"
            style={{
              backgroundColor: 'var(--ws-paper)',
              color: 'var(--ws-ink)',
              borderColor: 'var(--ws-border)',
            }}
          >
            <div
              className="flex items-center justify-between px-4 py-3 border-b"
              style={{
                backgroundColor: 'var(--ws-paper-alt)',
                borderColor: 'var(--ws-border-soft)',
              }}
            >
              <h3 className="font-pixel text-base font-bold">{t('header:notifications.title')}</h3>
              <div className="flex items-center gap-2">
                {notifications.length > 0 && (
                  <button
                    type="button"
                    onClick={handleMarkAllRead}
                    className="text-xs font-semibold underline cursor-pointer"
                    style={{ color: 'var(--ws-soul)' }}
                  >
                    {t('header:notifications.mark_all_read')}
                  </button>
                )}
                <button
                  type="button"
                  onClick={() => setIsNotifOpen(false)}
                  className="desk-tool p-1.5 cursor-pointer"
                  aria-label={t('common:buttons.close')}
                >
                  <PixelCloseIcon size={14} />
                </button>
              </div>
            </div>

            <div className="flex-1 overflow-y-auto book-scroll p-3 space-y-2.5">
              {notifications.length > 0 ? (
                notifications.map((notif) => (
                  <div
                    key={notif.id}
                    className="p-3 border transition-colors"
                    style={{
                      backgroundColor: notif.isRead ? 'var(--ws-paper-alt)' : 'var(--ws-paper)',
                      borderColor: notif.isRead ? 'var(--ws-border-soft)' : 'var(--ws-brass)',
                    }}
                  >
                    <div className="flex items-start justify-between gap-2">
                      <span className="font-pixel text-base font-bold">{notif.title}</span>
                      {!notif.isRead && (
                        <span
                          className="px-2 py-0.5 text-xs font-mono font-bold"
                          style={{ backgroundColor: 'var(--ws-amber)', color: 'var(--ws-amber-ink)' }}
                        >
                          {t('header:notifications.new_badge')}
                        </span>
                      )}
                    </div>
                    <p className="text-sm mt-1 leading-relaxed" style={{ color: 'var(--ws-ink-muted)' }}>
                      {notif.message}
                    </p>
                    <div className="text-xs font-mono mt-1.5" style={{ color: 'var(--ws-ink-muted)' }}>
                      {new Date(notif.createdAt).toLocaleString()}
                    </div>
                    <div className="flex flex-wrap gap-3 mt-2 text-sm font-semibold">
                      {notif.actionUrl && (
                        <button
                          type="button"
                          onClick={() => handleActionClick(notif)}
                          className="underline cursor-pointer"
                          style={{ color: 'var(--ws-emerald)' }}
                        >
                          {t('header:notifications.view_now')}
                        </button>
                      )}
                      {!notif.isRead && (
                        <button
                          type="button"
                          onClick={() => handleMarkRead(notif.id)}
                          className="underline cursor-pointer"
                          style={{ color: 'var(--ws-soul)' }}
                        >
                          {t('header:notifications.mark_read')}
                        </button>
                      )}
                      <button
                        type="button"
                        onClick={() => handleDelete(notif.id)}
                        className="underline cursor-pointer ml-auto"
                        style={{ color: 'var(--ws-crimson)' }}
                      >
                        {t('header:notifications.delete')}
                      </button>
                    </div>
                  </div>
                ))
              ) : (
                <div className="text-xs text-center py-10" style={{ color: 'var(--ws-ink-muted)' }}>
                  {t('header:notifications.no_notifications')}
                </div>
              )}
            </div>
          </aside>
        </div>
      )}
    </>
  );
};

export default DeskCornerBar;
