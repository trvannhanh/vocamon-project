import React from 'react';
import { PixelBoltIcon, PixelHeartIcon, PixelStarIcon } from '../pixel-icons/PixelIcons';

export type SoulBarType = 'hp' | 'mana' | 'exp';

export interface SoulProgressBarProps extends React.HTMLAttributes<HTMLDivElement> {
  type?: SoulBarType;
  value: number;
  max: number;
  label?: string;
  showValue?: boolean;
  unit?: string;
  icon?: React.ReactNode;
}

const defaultIcons: Record<SoulBarType, React.ReactNode> = {
  hp: <PixelHeartIcon size={14} className="text-red-500" />,
  mana: <PixelBoltIcon size={14} className="text-cyan-600 dark:text-cyan-400" />,
  exp: <PixelStarIcon size={14} className="text-amber-500 dark:text-amber-400" />,
};

const labelColors: Record<SoulBarType, string> = {
  hp: 'text-red-700 dark:text-red-400',
  mana: 'text-cyan-800 dark:text-cyan-400',
  exp: 'text-amber-800 dark:text-amber-400',
};

const fillClasses: Record<SoulBarType, string> = {
  hp: 'pixel-bar-fill-hp',
  mana: 'pixel-bar-fill-mana',
  exp: 'pixel-bar-fill-exp',
};

export const SoulProgressBar: React.FC<SoulProgressBarProps> = ({
  type = 'exp',
  value,
  max,
  label,
  showValue = true,
  unit = '',
  icon,
  className = '',
  ...props
}) => {
  const safeMax = max > 0 ? max : 1;
  const clampedValue = Math.min(Math.max(value, 0), safeMax);
  const percentage = Math.round((clampedValue / safeMax) * 100);
  const displayIcon = icon ?? defaultIcons[type];

  return (
    <div className={`space-y-1.5 ${className}`} {...props}>
      {(label || showValue) && (
        <div className="flex items-center justify-between text-xs font-pixel">
          <span className={`flex items-center gap-1.5 ${labelColors[type]}`}>
            {displayIcon}
            {label && <span>{label}</span>}
          </span>
          {showValue && (
            <span className="font-mono font-bold" style={{ color: 'var(--ws-ink)' }}>
              {clampedValue} / {safeMax} {unit} ({percentage}%)
            </span>
          )}
        </div>
      )}

      {/* Vial Track with Dual-Tick Segments */}
      <div className="pixel-bar-track">
        <div
          className={fillClasses[type]}
          style={{ width: `${percentage}%` }}
          role="progressbar"
          aria-valuenow={clampedValue}
          aria-valuemin={0}
          aria-valuemax={safeMax}
        />
      </div>
    </div>
  );
};

export default SoulProgressBar;
