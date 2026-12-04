import {
  useCallback,
  useEffect,
  useMemo,
  useState,
  type PropsWithChildren,
} from 'react';
import {
  consumeQueuedToast,
  subscribeToToasts,
  toast,
  type ToastItem,
  type ToastVariant,
} from './toast';
import { ToastContext } from './ToastContext';
import { useTranslation } from 'react-i18next';
import { PixelCloseIcon } from '../components/pixel-icons/PixelIcons';

const MAX_VISIBLE_TOASTS = 4;
const DEFAULT_DURATION = 4500;

const variantAccents: Record<ToastVariant, string> = {
  success: 'var(--ws-emerald)',
  error: 'var(--ws-crimson)',
  warning: 'var(--ws-brass)',
  info: 'var(--ws-soul)',
};

export const ToastProvider = ({ children }: PropsWithChildren) => {
  const { t } = useTranslation('common');
  const [items, setItems] = useState<ToastItem[]>([]);

  const variantLabels: Record<ToastVariant, string> = {
    success: t('status.success'),
    error: t('status.error'),
    warning: t('status.warning'),
    info: t('status.info'),
  };

  const dismiss = useCallback((id: string) => {
    setItems((current) => current.filter((item) => item.id !== id));
  }, []);

  useEffect(() => {
    const unsubscribe = subscribeToToasts((nextToast) => {
        setItems((current) => {
          const withoutDuplicate = current.filter(
            (item) =>
              item.id !== nextToast.id &&
              !(
                item.variant === nextToast.variant &&
                item.message === nextToast.message
              ),
          );
          return [...withoutDuplicate, nextToast].slice(-MAX_VISIBLE_TOASTS);
        });

        window.setTimeout(
          () => dismiss(nextToast.id),
          nextToast.duration ?? DEFAULT_DURATION,
        );
      });

    const queuedToast = consumeQueuedToast();
    if (queuedToast) {
      toast[queuedToast.variant](queuedToast.message, queuedToast);
    }

    return unsubscribe;
  }, [dismiss]);

  const value = useMemo(() => toast, []);

  return (
    <ToastContext.Provider value={value}>
      {children}
      <div
        className="pointer-events-none fixed right-4 top-4 z-[70] flex w-[min(24rem,calc(100vw-2rem))] flex-col gap-2.5"
        aria-live="polite"
        aria-label={t('toast.region_aria')}
      >
        {items.map((item) => {
          const accent = variantAccents[item.variant];
          return (
            <div
              key={item.id}
              role={item.variant === 'error' ? 'alert' : 'status'}
              className="pointer-events-auto pixel-frame-raised px-4 py-3 font-noto"
              style={{
                backgroundColor: 'var(--ws-paper)',
                borderColor: accent,
                color: 'var(--ws-ink)',
              }}
            >
              <div className="flex items-start gap-3">
                <span
                  aria-hidden="true"
                  className="mt-1 h-2.5 w-2.5 shrink-0 border"
                  style={{ backgroundColor: accent, borderColor: 'var(--ws-border)' }}
                />
                <div className="min-w-0 flex-1">
                  <p className="font-pixel text-xs font-bold" style={{ color: accent }}>
                    {variantLabels[item.variant]}
                  </p>
                  <p className="mt-1 break-words text-sm leading-snug" style={{ color: 'var(--ws-ink)' }}>
                    {item.message}
                  </p>
                  {item.description && (
                    <p className="mt-1 break-all text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                      {item.description}
                    </p>
                  )}
                </div>
                <button
                  type="button"
                  onClick={() => dismiss(item.id)}
                  className="desk-tool inline-flex h-8 w-8 shrink-0 items-center justify-center cursor-pointer"
                  aria-label={t('toast.close_aria')}
                >
                  <PixelCloseIcon size={12} />
                </button>
              </div>
            </div>
          );
        })}
      </div>
    </ToastContext.Provider>
  );
};
