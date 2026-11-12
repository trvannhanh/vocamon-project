import React, { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { Bell, BookOpen, LogIn, LogOut, Moon, Sun, User, X } from 'lucide-react';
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
      <div className="shrink-0 w-full px-2.5 sm:px-4 pt-1.5 pb-1 flex items-center justify-between gap-2 z-40">
        {/* Top-Left Desk Corner: Crest + Current Chapter Indicator */}
        <div className="flex items-center gap-2 min-w-0">
          <Link
            to={user ? '/home' : '/'}
            className="desk-tool inline-flex items-center gap-2 px-3 py-1.5 no-underline shrink-0"
            title={appName}
          >
            <img src={appLogo} alt={appName} className="w-5 h-5 object-contain" />
            <span className="font-pixel text-sm sm:text-base font-bold tracking-wide">
              {appName}
            </span>
          </Link>

          <div
            className="hidden sm:inline-flex items-center gap-2 px-3 py-1.5 text-sm font-pixel border"
            style={{
              backgroundColor: 'var(--ws-paper-alt)',
              borderColor: 'var(--ws-border-soft)',
              color: 'var(--ws-ink)',
            }}
          >
            <BookOpen className="w-4 h-4" style={{ color: 'var(--ws-brass)' }} />
            <span className="font-bold" style={{ color: 'var(--ws-brass)' }}>
              {tCommon(chapter.shortKey)}
            </span>
            <span style={{ color: 'var(--ws-ink-muted)' }}>·</span>
            <span className="truncate max-w-[260px]" style={{ color: 'var(--ws-ink-muted)' }}>
              {isAppendix ? t('common:book.controls.appendix') : tCommon(chapter.titleKey)}
            </span>
          </div>
        </div>

        {/* Top-Right Desk Corner: Utilities Drawer & Toggles */}
        <div className="flex items-center gap-1.5 sm:gap-2 shrink-0">
          {user && (
            <button
              type="button"
              onClick={() => setIsNotifOpen(true)}
              className="desk-tool relative inline-flex items-center justify-center w-9 h-8 cursor-pointer"
              title={t('common:book.controls.notifications')}
              aria-label={t('common:book.controls.notifications')}
            >
              <Bell
                className="w-4 h-4"
                style={{ color: unreadCount > 0 ? 'var(--ws-amber)' : 'var(--ws-ink)' }}
              />
              {unreadCount > 0 && (
                <span
                  className="absolute -top-1.5 -right-1.5 min-w-[18px] h-[18px] px-1 flex items-center justify-center text-xs font-mono font-bold text-white"
                  style={{ backgroundColor: 'var(--ws-crimson)', border: '1px solid var(--ws-border)' }}
                >
                  {unreadCount}
                </span>
              )}
            </button>
          )}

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
            <>
              <Link
                to="/profile"
                className="desk-tool inline-flex items-center gap-1.5 px-3 py-1.5 text-sm font-pixel no-underline"
                title={t('common:book.controls.profile')}
              >
                <User className="w-4 h-4" style={{ color: 'var(--ws-soul)' }} />
                <span className="hidden sm:inline max-w-[140px] truncate font-bold">
                  {user.username}
                </span>
              </Link>

              <button
                type="button"
                onClick={handleLogout}
                className="desk-tool inline-flex items-center gap-1.5 px-3 py-1.5 text-sm font-pixel cursor-pointer"
                title={t('common:book.controls.logout')}
              >
                <LogOut className="w-4 h-4" style={{ color: 'var(--ws-crimson)' }} />
                <span className="hidden md:inline font-bold">{t('header:user.logout')}</span>
              </button>
            </>
          ) : (
            <Link
              to="/login"
              className="pixel-btn-base pixel-btn-amber !min-h-[36px] !py-1 !px-3.5 text-sm no-underline"
            >
              <LogIn className="w-4 h-4" />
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
                  className="desk-tool p-1 cursor-pointer"
                  aria-label={t('common:buttons.close')}
                >
                  <X className="w-4 h-4" />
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
