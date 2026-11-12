import React from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { ArrowLeft } from 'lucide-react';

interface AppendixPageFrameProps {
  title: React.ReactNode;
  subtitle?: React.ReactNode;
  backPath?: string;
  backLabel?: string;
  headerActions?: React.ReactNode;
  children: React.ReactNode;
}

export const AppendixPageFrame: React.FC<AppendixPageFrameProps> = ({
  title,
  subtitle,
  backPath,
  backLabel,
  headerActions,
  children,
}) => {
  const { t } = useTranslation('common');
  const navigate = useNavigate();

  const handleBack = () => {
    if (backPath) {
      navigate(backPath);
    } else {
      navigate(-1);
    }
  };

  return (
    <div className="page-right h-full w-full min-h-0 flex flex-col overflow-hidden">
      <header
        className="shrink-0 px-4 sm:px-6 py-3 border-b flex flex-wrap items-center justify-between gap-3"
        style={{
          backgroundColor: 'var(--ws-paper-alt)',
          borderColor: 'var(--ws-border-soft)',
        }}
      >
        <div className="flex items-center gap-3 min-w-0">
          <button
            type="button"
            onClick={handleBack}
            className="desk-tool inline-flex items-center gap-1.5 px-3.5 py-1.5 text-sm font-pixel font-bold cursor-pointer shrink-0"
          >
            <ArrowLeft className="w-4 h-4" />
            <span>{backLabel ?? t('book.back_to_chapter')}</span>
          </button>
          <div className="min-w-0">
            <h1 className="font-pixel text-xl sm:text-2xl font-bold truncate">{title}</h1>
            {subtitle && (
              <p className="text-sm truncate mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                {subtitle}
              </p>
            )}
          </div>
        </div>
        {headerActions && <div className="flex items-center gap-2 shrink-0">{headerActions}</div>}
      </header>

      <div className="flex-1 min-h-0 overflow-y-auto book-scroll p-4 sm:p-6">
        {children}
      </div>
    </div>
  );
};

export default AppendixPageFrame;
