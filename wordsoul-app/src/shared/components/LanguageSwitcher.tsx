import React from 'react';
import { useTranslation } from 'react-i18next';
import { PixelGlobeIcon } from './pixel-icons/PixelIcons';

export const LanguageSwitcher: React.FC<{ className?: string }> = ({ className = '' }) => {
  const { i18n } = useTranslation();
  const currentLang = i18n.language || 'vi';

  const toggleLanguage = () => {
    const nextLang = currentLang.startsWith('vi') ? 'en' : 'vi';
    i18n.changeLanguage(nextLang);
  };

  const isVi = currentLang.startsWith('vi');

  return (
    <button
      onClick={toggleLanguage}
      className={`desk-tool inline-flex items-center gap-1.5 px-2.5 h-8 text-xs font-bitmap font-bold cursor-pointer select-none ${className}`}
      title={isVi ? 'Switch to English' : 'Chuyển sang Tiếng Việt'}
      type="button"
    >
      <PixelGlobeIcon size={13} style={{ color: 'var(--ws-brass)' }} />
      <span>{isVi ? 'VI' : 'EN'}</span>
    </button>
  );
};

export default LanguageSwitcher;
