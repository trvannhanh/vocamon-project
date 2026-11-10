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
    classes: 'bg-cyan-950/80 border-cyan-400 text-cyan-200 shadow-[0_0_8px_rgba(6,182,212,0.3)]',
  },
  b2: {
    classes: 'bg-purple-950/80 border-purple-400 text-purple-200 shadow-[0_0_8px_rgba(168,85,247,0.3)]',
  },
  c1: {
    classes: 'bg-amber-950/80 border-amber-400 text-amber-200 shadow-[0_0_8px_rgba(245,158,11,0.3)]',
  },
  easy: {
    classes: 'bg-emerald-950/80 border-emerald-500 text-emerald-200',
    defaultIcon: <CheckCircle2 className="w-3.5 h-3.5" strokeWidth={2.5} />,
  },
  medium: {
    classes: 'bg-amber-950/80 border-amber-500 text-amber-200',
    defaultIcon: <Star className="w-3.5 h-3.5" strokeWidth={2.5} />,
  },
  hard: {
    classes: 'bg-red-950/80 border-red-500 text-red-200',
    defaultIcon: <AlertTriangle className="w-3.5 h-3.5" strokeWidth={2.5} />,
  },
  streak: {
    classes: 'bg-amber-950/50 border-amber-500 text-amber-300',
    defaultIcon: <Flame className="w-3.5 h-3.5 text-amber-400" strokeWidth={2.5} />,
  },
  struggle: {
    classes: 'bg-red-950/30 border-red-700 text-red-300',
    defaultIcon: <AlertTriangle className="w-3.5 h-3.5 text-red-400" strokeWidth={2.5} />,
  },
  success: {
    classes: 'bg-emerald-950/40 border-emerald-500/70 text-emerald-300',
    defaultIcon: <CheckCircle2 className="w-3.5 h-3.5 text-emerald-400" strokeWidth={2.5} />,
  },
  soul: {
    classes: 'bg-cyan-950/60 border-cyan-500 text-cyan-300',
    defaultIcon: <Sparkles className="w-3.5 h-3.5 text-cyan-400" strokeWidth={2.5} />,
  },
  legendary: {
    classes: 'bg-purple-950/80 border-purple-400 text-purple-200 shadow-[0_0_10px_rgba(168,85,247,0.4)]',
    defaultIcon: <Sparkles className="w-3.5 h-3.5 text-purple-300" strokeWidth={2.5} />,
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
