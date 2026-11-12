import i18n from '../../i18n';

const dynamicT = (key: string): unknown =>
  (i18n as unknown as { t: (k: string) => unknown }).t(key);

/**
 * WordSoul i18n Enum Bridge
 * Translates backend domain enums into localized strings with automatic fallback.
 */

export const translateTheme = (theme?: string | null): string => {
  if (!theme) return '';
  const key = `vocabulary:themes.${theme}`;
  const translated = dynamicT(key);
  return typeof translated === 'string' && translated !== key ? translated : theme;
};

export const translateDifficulty = (difficulty?: string | null): string => {
  if (!difficulty) return '';
  const key = `vocabulary:difficulties.${difficulty}`;
  const translated = dynamicT(key);
  return typeof translated === 'string' && translated !== key ? translated : difficulty;
};
