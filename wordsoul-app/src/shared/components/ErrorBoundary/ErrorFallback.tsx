import { useTranslation } from 'react-i18next';
import { PixelAlertIcon } from '../pixel-icons/PixelIcons';

interface ErrorFallbackProps {
  onRetry: () => void;
}

export const ErrorFallback = ({ onRetry }: ErrorFallbackProps) => {
  const { t } = useTranslation('common');
  return (
    <main
      className="flex min-h-[100dvh] items-center justify-center px-4"
      style={{ backgroundColor: 'var(--ws-desk, #12100e)', color: 'var(--ws-ink, #f1ece4)' }}
    >
      <section
        role="alert"
        className="w-full max-w-lg border-2 p-8 text-center"
        style={{
          backgroundColor: 'var(--ws-paper-alt, #1c1815)',
          borderColor: 'var(--ws-crimson, #c8102e)',
          boxShadow: '4px 4px 0 0 rgba(0, 0, 0, 0.6)',
        }}
      >
        <div className="flex justify-center mb-3">
          <PixelAlertIcon size={36} className="text-red-400" />
        </div>
        <p className="font-pixel text-xs tracking-wider uppercase text-red-400">{t('error_boundary.tag')}</p>
        <h1 className="mt-2 text-xl font-bold font-pixel" style={{ color: 'var(--ws-ink, #f1ece4)' }}>
          {t('error_boundary.title')}
        </h1>
        <p className="mt-3 text-xs leading-relaxed font-noto" style={{ color: 'var(--ws-ink-muted, #9c9284)' }}>
          {t('error_boundary.description')}
        </p>
        <div className="mt-6 flex flex-wrap justify-center gap-3">
          <button
            type="button"
            onClick={onRetry}
            className="border-2 px-4 py-2 font-pixel text-xs font-bold transition-transform hover:scale-105"
            style={{
              backgroundColor: 'var(--ws-amber, #e5a93b)',
              borderColor: 'var(--ws-border, #4a3e31)',
              color: '#1a140e',
            }}
          >
            {t('error_boundary.retry')}
          </button>
          <a
            href="/home"
            className="border-2 px-4 py-2 font-pixel text-xs font-bold transition-colors"
            style={{
              backgroundColor: 'var(--ws-paper, #25201b)',
              borderColor: 'var(--ws-border-soft, #3d3328)',
              color: 'var(--ws-ink, #f1ece4)',
            }}
          >
            {t('error_boundary.home')}
          </a>
          <button
            type="button"
            onClick={() => window.location.reload()}
            className="border-2 px-4 py-2 font-pixel text-xs font-bold transition-colors"
            style={{
              backgroundColor: 'var(--ws-paper, #25201b)',
              borderColor: 'var(--ws-border-soft, #3d3328)',
              color: 'var(--ws-ink, #f1ece4)',
            }}
          >
            {t('error_boundary.reload')}
          </button>
        </div>
      </section>
    </main>
  );
};
