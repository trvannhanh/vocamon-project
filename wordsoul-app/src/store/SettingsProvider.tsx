import React, { useState, useEffect, useCallback } from 'react';
import { SettingsContext } from './SettingsContext';
import api from '../services/api';
import i18n from '../i18n';

function getInitialDarkMode(): boolean {
  if (typeof window === 'undefined') return false;
  const saved = localStorage.getItem('theme');
  if (saved === 'dark') return true;
  if (saved === 'light') return false;
  return false; // Default to Daylight Parchment for first-time visitors
}

function applyThemeClass(dark: boolean) {
  if (typeof document === 'undefined') return;
  document.documentElement.classList.toggle('dark', dark);
  document.documentElement.classList.toggle('ws-midnight', dark);
  document.documentElement.classList.toggle('ws-daylight', !dark);
}

export const SettingsProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [settings, setSettings] = useState<Record<string, string>>({});
  const [loading, setLoading] = useState(true);
  const [isDarkMode, setIsDarkMode] = useState<boolean>(() => {
    const initial = getInitialDarkMode();
    applyThemeClass(initial);
    return initial;
  });

  useEffect(() => {
    applyThemeClass(isDarkMode);
    if (typeof window !== 'undefined') {
      localStorage.setItem('theme', isDarkMode ? 'dark' : 'light');
    }
  }, [isDarkMode]);

  const toggleTheme = useCallback(() => {
    setIsDarkMode((prev) => !prev);
  }, []);

  const setDarkMode = useCallback((dark: boolean) => {
    setIsDarkMode(dark);
  }, []);

  useEffect(() => {
    const fetchPublicSettings = async () => {
      try {
        const { data } = await api.get<Array<{ key: string; value: string }>>('/settings/public');
        const map: Record<string, string> = {};
        data.forEach((s) => {
          map[s.key] = s.value;
        });
        setSettings(map);

        const appName = map['WebAppName'] || 'WordSoul';
        const appSubtitle = map['WebAppSubtitle'] || i18n.t('common:app.default_subtitle');
        document.title = `${appName} - ${appSubtitle}`;

        const favicon = map['WebAppFavicon'];
        if (favicon) {
          let link = document.querySelector("link[rel~='icon']") as HTMLLinkElement;
          if (!link) {
            link = document.createElement('link');
            link.rel = 'icon';
            document.head.appendChild(link);
          }
          link.href = favicon;
        }
      } catch (error) {
        console.error('Failed to load system settings:', error);
      } finally {
        setLoading(false);
      }
    };

    fetchPublicSettings();
  }, []);

  const getSetting = (key: string, defaultValue = '') => {
    return settings[key] ?? defaultValue;
  };

  return (
    <SettingsContext.Provider
      value={{ settings, loading, getSetting, isDarkMode, toggleTheme, setDarkMode }}
    >
      {children}
    </SettingsContext.Provider>
  );
};
