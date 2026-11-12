import React, { forwardRef } from 'react';

export type SoulCardVariant = 'raised' | 'flat' | 'sunken';
export type SoulCardPadding = 'none' | 'sm' | 'md' | 'lg';

export interface SoulCardProps extends Omit<React.HTMLAttributes<HTMLDivElement>, 'title'> {
  variant?: SoulCardVariant;
  notched?: boolean;
  title?: React.ReactNode;
  subtitle?: React.ReactNode;
  action?: React.ReactNode;
  footer?: React.ReactNode;
  padding?: SoulCardPadding;
}

const variantClasses: Record<SoulCardVariant, string> = {
  raised: 'pixel-frame-raised',
  flat: 'pixel-frame-flat',
  sunken: 'pixel-frame-sunken',
};

const paddingClasses: Record<SoulCardPadding, string> = {
  none: 'p-0',
  sm: 'p-3',
  md: 'p-5 sm:p-6',
  lg: 'p-6 sm:p-8',
};

export const SoulCard = forwardRef<HTMLDivElement, SoulCardProps>(({
  variant = 'raised',
  notched = false,
  title,
  subtitle,
  action,
  footer,
  padding = 'md',
  children,
  className = '',
  ...props
}, ref) => {
  const hasHeader = title || subtitle || action;

  return (
    <div
      ref={ref}
      className={`${variantClasses[variant]} ${notched ? 'pixel-notched' : ''} ${className}`}
      {...props}
    >
      {/* Header Slot */}
      {hasHeader && (
        <div
          className="flex flex-wrap items-center justify-between gap-3 px-4 py-2.5 journal-divider"
          style={{
            backgroundColor: 'var(--ws-paper-alt)',
          }}
        >
          <div className="flex items-start gap-2.5 min-w-0">
            <span
              aria-hidden="true"
              className="w-2 h-2 mt-2 shrink-0"
              style={{ backgroundColor: 'var(--ws-brass)' }}
            />
            <div className="min-w-0">
              {title && (
                <h3
                  className="font-pixel text-base sm:text-lg tracking-wide font-bold"
                  style={{ color: 'var(--ws-brass)' }}
                >
                  {title}
                </h3>
              )}
              {subtitle && (
                <p className="text-xs sm:text-sm mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                  {subtitle}
                </p>
              )}
            </div>
          </div>
          {action && <div className="shrink-0">{action}</div>}
        </div>
      )}

      {/* Body Content */}
      <div className={paddingClasses[padding]}>{children}</div>

      {/* Footer Slot */}
      {footer && (
        <div
          className="px-4 py-2.5 border-t-2 border-dotted flex items-center justify-between"
          style={{
            borderColor: 'var(--ws-border-soft)',
            backgroundColor: 'var(--ws-paper-alt)',
          }}
        >
          {footer}
        </div>
      )}
    </div>
  );
});

SoulCard.displayName = 'SoulCard';

export default SoulCard;
