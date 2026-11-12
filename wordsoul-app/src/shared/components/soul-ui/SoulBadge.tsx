import React from 'react';
import { Flame, AlertTriangle, CheckCircle2, Sparkles, Star } from 'lucide-react';

export type SoulBadgeVariant =
  | 'b1' | 'b2' | 'c1'
  | 'easy' | 'medium' | 'hard'
  | 'streak' | 'struggle' | 'success'
  | 'soul' | 'legendary';

export type SoulBadgeSize = 'sm' | 'md';

export interface SoulBadgeProps extends React.HTMLAttributes<HTMLSpanElement> {
  variant?: SoulBadgeVariant;
  size?: SoulBadgeSize;
  icon?: React.ReactNode;
}

const variantStyles: Record<SoulBadgeVariant, { classes: string; defaultIcon?: React.ReactNode }> = {
  b1: {
    classes: 'bg-cyan-50 border-cyan-700 text-cyan-900 dark:bg-cyan-950/80 dark:border-cyan-400 dark:text-cyan-200',
  },
  b2: {
    classes: 'bg-purple-50 border-purple-700 text-purple-900 dark:bg-purple-950/80 dark:border-purple-400 dark:text-purple-200',
  },
  c1: {
    classes: 'bg-amber-50 border-amber-700 text-amber-900 dark:bg-amber-950/80 dark:border-amber-400 dark:text-amber-200',
  },
  easy: {
    classes: 'bg-emerald-50 border-emerald-700 text-emerald-900 dark:bg-emerald-950/80 dark:border-emerald-500 dark:text-emerald-200',
    defaultIcon: <CheckCircle2 className="w-3.5 h-3.5" strokeWidth={2.5} />,
  },
  medium: {
    classes: 'bg-amber-50 border-amber-700 text-amber-900 dark:bg-amber-950/80 dark:border-amber-500 dark:text-amber-200',
    defaultIcon: <Star className="w-3.5 h-3.5" strokeWidth={2.5} />,
  },
  hard: {
    classes: 'bg-red-50 border-red-700 text-red-900 dark:bg-red-950/80 dark:border-red-500 dark:text-red-200',
    defaultIcon: <AlertTriangle className="w-3.5 h-3.5" strokeWidth={2.5} />,
  },
  streak: {
    classes: 'bg-amber-100/90 border-amber-700 text-amber-950 dark:bg-amber-950/60 dark:border-amber-500 dark:text-amber-300',
    defaultIcon: <Flame className="w-3.5 h-3.5 text-amber-600 dark:text-amber-400" strokeWidth={2.5} />,
  },
  struggle: {
    classes: 'bg-red-50 border-red-700 text-red-900 dark:bg-red-950/40 dark:border-red-700 dark:text-red-300',
    defaultIcon: <AlertTriangle className="w-3.5 h-3.5 text-red-600 dark:text-red-400" strokeWidth={2.5} />,
  },
  success: {
    classes: 'bg-emerald-50 border-emerald-700 text-emerald-900 dark:bg-emerald-950/40 dark:border-emerald-500/70 dark:text-emerald-300',
    defaultIcon: <CheckCircle2 className="w-3.5 h-3.5 text-emerald-600 dark:text-emerald-400" strokeWidth={2.5} />,
  },
  soul: {
    classes: 'bg-cyan-50 border-cyan-700 text-cyan-900 dark:bg-cyan-950/60 dark:border-cyan-500 dark:text-cyan-300',
    defaultIcon: <Sparkles className="w-3.5 h-3.5 text-cyan-600 dark:text-cyan-400" strokeWidth={2.5} />,
  },
  legendary: {
    classes: 'bg-purple-50 border-purple-700 text-purple-900 dark:bg-purple-950/80 dark:border-purple-400 dark:text-purple-200',
    defaultIcon: <Sparkles className="w-3.5 h-3.5 text-purple-600 dark:text-purple-300" strokeWidth={2.5} />,
  },
};

const sizeClasses: Record<SoulBadgeSize, string> = {
  sm: 'px-2 py-0.5 text-[10px]',
  md: 'px-2.5 py-1 text-xs',
};

export const SoulBadge: React.FC<SoulBadgeProps> = ({
  variant = 'soul',
  size = 'md',
  icon,
  children,
  className = '',
  ...props
}) => {
  const { classes, defaultIcon } = variantStyles[variant];
  const activeIcon = icon ?? defaultIcon;

  return (
    <span
      className={`inline-flex items-center gap-1.5 font-pixel border-2 border-solid select-none ${classes} ${sizeClasses[size]} ${className}`}
      {...props}
    >
      {activeIcon && <span className="inline-flex shrink-0">{activeIcon}</span>}
      {children && <span>{children}</span>}
    </span>
  );
};

export default SoulBadge;
