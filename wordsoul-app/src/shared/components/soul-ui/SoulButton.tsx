import React, { forwardRef } from 'react';
import { useTranslation } from 'react-i18next';

export type SoulButtonVariant = 'amber' | 'soul' | 'ghost' | 'danger';
export type SoulButtonSize = 'sm' | 'md' | 'lg';

export interface SoulButtonProps extends React.ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: SoulButtonVariant;
  size?: SoulButtonSize;
  isLoading?: boolean;
  leftIcon?: React.ReactNode;
  rightIcon?: React.ReactNode;
  fullWidth?: boolean;
}

const variantClasses: Record<SoulButtonVariant, string> = {
  amber: 'pixel-btn-amber',
  soul: 'pixel-btn-soul',
  ghost: 'pixel-btn-ghost',
  danger: 'pixel-btn-danger',
};

const sizeClasses: Record<SoulButtonSize, string> = {
  sm: 'px-3.5 py-1.5 text-sm min-h-[44px] sm:min-h-[38px]',
  md: 'px-4 py-2 text-sm md:text-base min-h-[44px]',
  lg: 'px-6 py-3 text-base md:text-lg min-h-[52px]',
};

export const SoulButton = forwardRef<HTMLButtonElement, SoulButtonProps>(({
  variant = 'soul',
  size = 'md',
  isLoading = false,
  leftIcon,
  rightIcon,
  fullWidth = false,
  disabled,
  children,
  className = '',
  ...props
}, ref) => {
  const { t } = useTranslation('common');
  const isDisabled = disabled || isLoading;

  return (
    <button
      ref={ref}
      disabled={isDisabled}
      className={`pixel-btn-base ${variantClasses[variant]} ${sizeClasses[size]} ${
        fullWidth ? 'w-full' : ''
      } ${className}`}
      {...props}
    >
      {isLoading ? (
        <span className="flex items-center gap-1.5 font-pixel text-xs animate-pulse">
          <span className="w-1.5 h-1.5 bg-current" />
          <span className="w-1.5 h-1.5 bg-current" />
          <span className="w-1.5 h-1.5 bg-current" />
          <span className="ml-1">{t('buttons.processing')}</span>
        </span>
      ) : (
        <>
          {leftIcon && <span className="inline-flex shrink-0">{leftIcon}</span>}
          <span>{children}</span>
          {rightIcon && <span className="inline-flex shrink-0">{rightIcon}</span>}
        </>
      )}
    </button>
  );
});

SoulButton.displayName = 'SoulButton';

export default SoulButton;
