import i18n from '../../i18n';

/**
 * WordSoul i18n Enum Bridge
 * Translates backend domain enums into localized strings with automatic fallback.
 */

export const translateTheme = (theme?: string | null): string => {
  if (!theme) return '';
  const key = `vocabulary:themes.${theme}`;
  // Typecast key for dynamic enum lookup against i18next type registry
  const translated = i18n.t(key as any);
  return typeof translated === 'string' && translated !== key ? translated : theme;
};

export const translateDifficulty = (difficulty?: string | null): string => {
  if (!difficulty) return '';
  const key = `vocabulary:difficulties.${difficulty}`;
  const translated = i18n.t(key as any);
  return typeof translated === 'string' && translated !== key ? translated : difficulty;
};
