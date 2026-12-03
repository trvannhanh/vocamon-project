import React from 'react';

export interface PixelIconProps extends React.SVGProps<SVGSVGElement> {
  size?: number;
}

const PixelSvg: React.FC<PixelIconProps> = ({
  size = 16,
  className = '',
  children,
  ...props
}) => (
  <svg
    width={size}
    height={size}
    viewBox="0 0 16 16"
    fill="currentColor"
    shapeRendering="crispEdges"
    aria-hidden="true"
    className={`inline-block shrink-0 ${className}`}
    {...props}
  >
    {children}
  </svg>
);

export const PixelBookIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Open hardcover book silhouette */}
    <rect x="1" y="3" width="6" height="10" opacity="0.22" />
    <rect x="9" y="3" width="6" height="10" opacity="0.14" />
    {/* Outer frame */}
    <rect x="1" y="2" width="6" height="1" />
    <rect x="9" y="2" width="6" height="1" />
    <rect x="0" y="3" width="1" height="10" />
    <rect x="15" y="3" width="1" height="10" />
    <rect x="1" y="13" width="6" height="1" />
    <rect x="9" y="13" width="6" height="1" />
    {/* Center spine */}
    <rect x="7" y="3" width="2" height="11" />
    {/* Page ruled ink ticks */}
    <rect x="2" y="5" width="4" height="1" />
    <rect x="2" y="7" width="3" height="1" />
    <rect x="2" y="9" width="4" height="1" />
    <rect x="10" y="5" width="4" height="1" />
    <rect x="10" y="7" width="3" height="1" />
    {/* Bookmark ribbon tip */}
    <rect x="11" y="13" width="2" height="2" />
  </PixelSvg>
);

export const PixelMoonIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Crescent moon */}
    <rect x="6" y="2" width="4" height="1" />
    <rect x="4" y="3" width="3" height="1" />
    <rect x="3" y="4" width="3" height="2" />
    <rect x="2" y="6" width="3" height="4" />
    <rect x="3" y="10" width="3" height="2" />
    <rect x="4" y="12" width="4" height="1" />
    <rect x="6" y="13" width="5" height="1" />
    <rect x="10" y="12" width="3" height="1" />
    {/* Twinkle stars */}
    <rect x="12" y="3" width="1" height="1" />
    <rect x="11" y="4" width="3" height="1" />
    <rect x="12" y="5" width="1" height="1" />
    <rect x="10" y="8" width="1" height="1" opacity="0.65" />
  </PixelSvg>
);

export const PixelSunIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Core */}
    <rect x="6" y="5" width="4" height="6" />
    <rect x="5" y="6" width="6" height="4" />
    {/* Cardinal rays */}
    <rect x="7" y="1" width="2" height="2" />
    <rect x="7" y="13" width="2" height="2" />
    <rect x="1" y="7" width="2" height="2" />
    <rect x="13" y="7" width="2" height="2" />
    {/* Diagonal rays */}
    <rect x="3" y="3" width="2" height="2" />
    <rect x="11" y="3" width="2" height="2" />
    <rect x="3" y="11" width="2" height="2" />
    <rect x="11" y="11" width="2" height="2" />
  </PixelSvg>
);

export const PixelBellIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="7" y="1" width="2" height="2" />
    <rect x="5" y="3" width="6" height="2" />
    <rect x="4" y="5" width="8" height="4" />
    <rect x="3" y="9" width="10" height="2" />
    <rect x="2" y="11" width="12" height="1" />
    <rect x="6" y="13" width="4" height="2" />
    {/* Highlight pixel */}
    <rect x="5" y="5" width="1" height="3" opacity="0.3" />
  </PixelSvg>
);

export const PixelGlobeIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="5" y="2" width="6" height="1" />
    <rect x="3" y="3" width="2" height="1" />
    <rect x="11" y="3" width="2" height="1" />
    <rect x="2" y="4" width="1" height="8" />
    <rect x="13" y="4" width="1" height="8" />
    <rect x="3" y="12" width="2" height="1" />
    <rect x="11" y="12" width="2" height="1" />
    <rect x="5" y="13" width="6" height="1" />
    {/* Grid lines */}
    <rect x="3" y="7" width="10" height="1" />
    <rect x="7" y="3" width="2" height="10" opacity="0.7" />
    <rect x="4" y="5" width="8" height="1" opacity="0.4" />
    <rect x="4" y="10" width="8" height="1" opacity="0.4" />
  </PixelSvg>
);

export const PixelUserIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Head */}
    <rect x="6" y="2" width="4" height="1" />
    <rect x="5" y="3" width="6" height="4" />
    <rect x="6" y="7" width="4" height="1" />
    {/* Shoulders / field cloak */}
    <rect x="4" y="9" width="8" height="1" />
    <rect x="3" y="10" width="10" height="4" />
    <rect x="7" y="10" width="2" height="3" opacity="0.28" />
  </PixelSvg>
);

export const PixelCloseBookIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="3" y="2" width="10" height="12" opacity="0.16" />
    <rect x="3" y="2" width="10" height="1" />
    <rect x="2" y="3" width="2" height="10" />
    <rect x="12" y="3" width="1" height="10" />
    <rect x="3" y="13" width="10" height="1" />
    {/* Brass clasp */}
    <rect x="11" y="7" width="3" height="2" />
    {/* Spine tick */}
    <rect x="6" y="5" width="4" height="1" />
    <rect x="6" y="7" width="3" height="1" />
  </PixelSvg>
);

export const PixelCompassIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Outer ring */}
    <rect x="5" y="1" width="6" height="1" />
    <rect x="3" y="2" width="2" height="1" />
    <rect x="11" y="2" width="2" height="1" />
    <rect x="2" y="3" width="1" height="2" />
    <rect x="13" y="3" width="1" height="2" />
    <rect x="1" y="5" width="1" height="6" />
    <rect x="14" y="5" width="1" height="6" />
    <rect x="2" y="11" width="1" height="2" />
    <rect x="13" y="11" width="1" height="2" />
    <rect x="3" y="13" width="2" height="1" />
    <rect x="11" y="13" width="2" height="1" />
    <rect x="5" y="14" width="6" height="1" />
    {/* Needle NE / SW */}
    <rect x="9" y="4" width="3" height="2" />
    <rect x="8" y="6" width="2" height="2" />
    <rect x="6" y="8" width="2" height="2" opacity="0.55" />
    <rect x="4" y="10" width="3" height="2" opacity="0.55" />
    <rect x="7" y="7" width="2" height="2" />
  </PixelSvg>
);

export const PixelQuillIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Feather plume */}
    <rect x="10" y="1" width="4" height="2" />
    <rect x="8" y="2" width="5" height="3" />
    <rect x="6" y="4" width="5" height="3" />
    <rect x="5" y="6" width="4" height="3" />
    <rect x="4" y="8" width="3" height="2" />
    {/* Nib */}
    <rect x="3" y="10" width="2" height="2" />
    <rect x="2" y="12" width="2" height="2" />
    {/* Ink line */}
    <rect x="4" y="14" width="8" height="1" opacity="0.7" />
  </PixelSvg>
);

export const PixelCreatureIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Speckled monster egg / field glyph */}
    <rect x="6" y="2" width="4" height="1" />
    <rect x="4" y="3" width="8" height="2" />
    <rect x="3" y="5" width="10" height="6" />
    <rect x="4" y="11" width="8" height="2" />
    <rect x="6" y="13" width="4" height="1" />
    {/* Inner shine & spots */}
    <rect x="5" y="4" width="2" height="2" opacity="0.25" />
    <rect x="9" y="7" width="2" height="2" opacity="0.3" />
    <rect x="5" y="9" width="2" height="2" opacity="0.3" />
  </PixelSvg>
);

export const PixelSwordIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Diagonal blade */}
    <rect x="12" y="1" width="3" height="3" />
    <rect x="10" y="3" width="3" height="3" />
    <rect x="8" y="5" width="3" height="3" />
    <rect x="6" y="7" width="3" height="3" />
    {/* Crossguard */}
    <rect x="3" y="8" width="2" height="2" />
    <rect x="5" y="9" width="2" height="2" />
    <rect x="7" y="11" width="2" height="2" />
    {/* Hilt & pommel */}
    <rect x="3" y="11" width="2" height="2" />
    <rect x="1" y="12" width="3" height="3" />
  </PixelSvg>
);

export const PixelFlameIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="7" y="1" width="2" height="2" />
    <rect x="6" y="3" width="4" height="2" />
    <rect x="4" y="5" width="8" height="3" />
    <rect x="3" y="8" width="10" height="4" />
    <rect x="4" y="12" width="8" height="2" />
    <rect x="6" y="14" width="4" height="1" />
    {/* Inner bright core */}
    <rect x="6" y="9" width="4" height="4" opacity="0.32" />
  </PixelSvg>
);

export const PixelStarIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="7" y="1" width="2" height="14" />
    <rect x="1" y="7" width="14" height="2" />
    <rect x="5" y="5" width="6" height="6" />
    <rect x="3" y="3" width="2" height="2" opacity="0.55" />
    <rect x="11" y="3" width="2" height="2" opacity="0.55" />
    <rect x="3" y="11" width="2" height="2" opacity="0.55" />
    <rect x="11" y="11" width="2" height="2" opacity="0.55" />
  </PixelSvg>
);

export const PixelShieldIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="3" y="2" width="10" height="2" />
    <rect x="2" y="4" width="12" height="5" />
    <rect x="3" y="9" width="10" height="2" />
    <rect x="5" y="11" width="6" height="2" />
    <rect x="7" y="13" width="2" height="2" />
    {/* Inner cross stripe */}
    <rect x="7" y="4" width="2" height="7" opacity="0.3" />
    <rect x="4" y="6" width="8" height="2" opacity="0.3" />
  </PixelSvg>
);

export const PixelArrowIcon: React.FC<PixelIconProps & { direction?: 'left' | 'right' }> = ({
  direction = 'right',
  ...props
}) => (
  <PixelSvg {...props}>
    {direction === 'right' ? (
      <>
        <rect x="5" y="2" width="2" height="2" />
        <rect x="7" y="4" width="2" height="2" />
        <rect x="9" y="6" width="2" height="4" />
        <rect x="7" y="10" width="2" height="2" />
        <rect x="5" y="12" width="2" height="2" />
      </>
    ) : (
      <>
        <rect x="9" y="2" width="2" height="2" />
        <rect x="7" y="4" width="2" height="2" />
        <rect x="5" y="6" width="2" height="4" />
        <rect x="7" y="10" width="2" height="2" />
        <rect x="9" y="12" width="2" height="2" />
      </>
    )}
  </PixelSvg>
);

export const PixelCheckIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="12" y="3" width="2" height="2" />
    <rect x="10" y="5" width="2" height="2" />
    <rect x="8" y="7" width="2" height="2" />
    <rect x="6" y="9" width="2" height="2" />
    <rect x="4" y="9" width="2" height="2" />
    <rect x="2" y="7" width="2" height="2" />
  </PixelSvg>
);

export const PixelAlertIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="7" y="2" width="2" height="2" />
    <rect x="5" y="4" width="6" height="3" />
    <rect x="3" y="7" width="10" height="4" />
    <rect x="2" y="11" width="12" height="2" />
    <rect x="7" y="5" width="2" height="4" opacity="0.28" />
    <rect x="7" y="10" width="2" height="2" opacity="0.28" />
  </PixelSvg>
);

export const PixelLockIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Shackle */}
    <rect x="5" y="2" width="6" height="2" />
    <rect x="4" y="4" width="2" height="3" />
    <rect x="10" y="4" width="2" height="3" />
    {/* Lock body */}
    <rect x="3" y="7" width="10" height="7" />
    {/* Keyhole */}
    <rect x="7" y="9" width="2" height="3" opacity="0.3" />
  </PixelSvg>
);

export const PixelTrophyIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Cup */}
    <rect x="4" y="2" width="8" height="2" />
    <rect x="5" y="4" width="6" height="4" />
    <rect x="6" y="8" width="4" height="2" />
    {/* Handles */}
    <rect x="2" y="3" width="2" height="3" />
    <rect x="12" y="3" width="2" height="3" />
    <rect x="3" y="6" width="2" height="1" />
    <rect x="11" y="6" width="2" height="1" />
    {/* Stem & pedestal */}
    <rect x="7" y="10" width="2" height="2" />
    <rect x="4" y="12" width="8" height="2" />
    <rect x="6" y="4" width="1" height="3" opacity="0.3" />
  </PixelSvg>
);

export const PixelMicIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Capsule */}
    <rect x="6" y="1" width="4" height="2" />
    <rect x="5" y="3" width="6" height="5" />
    <rect x="7" y="3" width="2" height="2" opacity="0.28" />
    {/* Cradle */}
    <rect x="3" y="6" width="2" height="3" />
    <rect x="11" y="6" width="2" height="3" />
    <rect x="4" y="9" width="8" height="2" />
    {/* Stand */}
    <rect x="7" y="11" width="2" height="2" />
    <rect x="5" y="13" width="6" height="2" />
  </PixelSvg>
);

export const PixelRefreshIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Top clockwise arc */}
    <rect x="5" y="2" width="6" height="2" />
    <rect x="3" y="4" width="2" height="3" />
    <rect x="11" y="3" width="2" height="3" />
    <rect x="9" y="5" width="4" height="2" />
    {/* Bottom clockwise arc */}
    <rect x="5" y="12" width="6" height="2" />
    <rect x="11" y="9" width="2" height="3" />
    <rect x="3" y="10" width="2" height="3" />
    <rect x="3" y="9" width="4" height="2" />
  </PixelSvg>
);

export const PixelPlusIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="7" y="3" width="2" height="10" />
    <rect x="3" y="7" width="10" height="2" />
  </PixelSvg>
);

export const PixelSearchIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="4" y="2" width="5" height="2" />
    <rect x="2" y="4" width="2" height="5" />
    <rect x="9" y="4" width="2" height="5" />
    <rect x="4" y="9" width="5" height="2" />
    <rect x="9" y="9" width="2" height="2" />
    <rect x="11" y="11" width="3" height="3" />
  </PixelSvg>
);

export const PixelCloseIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="3" y="3" width="2" height="2" />
    <rect x="11" y="3" width="2" height="2" />
    <rect x="5" y="5" width="2" height="2" />
    <rect x="9" y="5" width="2" height="2" />
    <rect x="7" y="7" width="2" height="2" />
    <rect x="5" y="9" width="2" height="2" />
    <rect x="9" y="9" width="2" height="2" />
    <rect x="3" y="11" width="2" height="2" />
    <rect x="11" y="11" width="2" height="2" />
  </PixelSvg>
);

export const PixelHeartIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="3" y="3" width="4" height="2" />
    <rect x="9" y="3" width="4" height="2" />
    <rect x="2" y="5" width="12" height="3" />
    <rect x="3" y="8" width="10" height="2" />
    <rect x="5" y="10" width="6" height="2" />
    <rect x="7" y="12" width="2" height="2" />
    <rect x="4" y="5" width="2" height="2" opacity="0.3" />
  </PixelSvg>
);

export const PixelBoltIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="8" y="1" width="4" height="2" />
    <rect x="6" y="3" width="4" height="3" />
    <rect x="4" y="6" width="8" height="2" />
    <rect x="6" y="8" width="4" height="3" />
    <rect x="4" y="11" width="4" height="2" />
    <rect x="4" y="13" width="2" height="2" />
  </PixelSvg>
);

export const PixelScrollIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="4" y="2" width="9" height="2" />
    <rect x="3" y="4" width="9" height="8" />
    <rect x="2" y="12" width="9" height="2" />
    <rect x="5" y="5" width="5" height="1" opacity="0.3" />
    <rect x="5" y="7" width="5" height="1" opacity="0.3" />
    <rect x="5" y="9" width="4" height="1" opacity="0.3" />
  </PixelSvg>
);

export const PixelClockIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="5" y="2" width="6" height="2" />
    <rect x="3" y="4" width="2" height="2" />
    <rect x="11" y="4" width="2" height="2" />
    <rect x="2" y="6" width="2" height="4" />
    <rect x="12" y="6" width="2" height="4" />
    <rect x="3" y="10" width="2" height="2" />
    <rect x="11" y="10" width="2" height="2" />
    <rect x="5" y="12" width="6" height="2" />
    {/* Clock hands */}
    <rect x="7" y="5" width="2" height="4" />
    <rect x="9" y="7" width="2" height="2" />
  </PixelSvg>
);

export const PixelWaxSealIcon: React.FC<PixelIconProps> = ({
  size = 24,
  className = '',
  style,
  ...props
}) => (
  <svg
    width={size}
    height={size}
    viewBox="0 0 24 24"
    fill="none"
    shapeRendering="crispEdges"
    aria-hidden="true"
    className={`inline-block shrink-0 ${className}`}
    style={style}
    {...props}
  >
    {/* Ribbon tails */}
    <rect x="7" y="17" width="3" height="6" fill="#7f1d1d" />
    <rect x="14" y="17" width="3" height="6" fill="#7f1d1d" />
    <rect x="7" y="21" width="1" height="2" fill="#450a0a" />
    <rect x="16" y="21" width="1" height="2" fill="#450a0a" />
    {/* Crimson scalloped wax body */}
    <rect x="7" y="2" width="10" height="2" fill="#991b1b" />
    <rect x="4" y="4" width="16" height="3" fill="#b91c1c" />
    <rect x="3" y="7" width="18" height="8" fill="#b91c1c" />
    <rect x="4" y="15" width="16" height="3" fill="#991b1b" />
    <rect x="7" y="18" width="10" height="2" fill="#7f1d1d" />
    {/* Inner gold crest ring + star */}
    <rect x="6" y="6" width="12" height="10" fill="#dc2626" />
    <rect x="11" y="7" width="2" height="8" fill="#fbbf24" />
    <rect x="7" y="10" width="10" height="2" fill="#fbbf24" />
    <rect x="9" y="8" width="6" height="6" fill="#f59e0b" />
    <rect x="11" y="10" width="2" height="2" fill="#fef3c7" />
  </svg>
);

export const PixelMedalIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Ribbon V-stripe */}
    <rect x="4" y="1" width="2" height="6" />
    <rect x="10" y="1" width="2" height="6" />
    <rect x="6" y="4" width="4" height="3" />
    {/* Medal round frame */}
    <rect x="5" y="7" width="6" height="1" />
    <rect x="3" y="8" width="10" height="6" />
    <rect x="5" y="14" width="6" height="1" />
    {/* Star inside medal */}
    <rect x="7" y="9" width="2" height="4" opacity="0.35" />
    <rect x="5" y="10" width="6" height="2" opacity="0.35" />
  </PixelSvg>
);

export const PixelCrownIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Crown band */}
    <rect x="2" y="12" width="12" height="2" />
    <rect x="3" y="11" width="10" height="1" />
    {/* 3 peaks */}
    <rect x="2" y="6" width="2" height="5" />
    <rect x="7" y="4" width="2" height="7" />
    <rect x="12" y="6" width="2" height="5" />
    {/* Connecting webbing */}
    <rect x="4" y="9" width="3" height="2" />
    <rect x="9" y="9" width="3" height="2" />
    {/* Jewels */}
    <rect x="2" y="5" width="2" height="1" opacity="0.5" />
    <rect x="7" y="3" width="2" height="1" opacity="0.5" />
    <rect x="12" y="5" width="2" height="1" opacity="0.5" />
  </PixelSvg>
);

export const PixelCrossedSwordsIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Blade 1 (TL to BR) */}
    <rect x="2" y="2" width="2" height="2" />
    <rect x="4" y="4" width="2" height="2" />
    <rect x="6" y="6" width="4" height="4" />
    <rect x="10" y="10" width="2" height="2" />
    <rect x="12" y="12" width="2" height="2" />
    {/* Blade 2 (TR to BL) */}
    <rect x="12" y="2" width="2" height="2" />
    <rect x="10" y="4" width="2" height="2" />
    <rect x="4" y="10" width="2" height="2" />
    <rect x="2" y="12" width="2" height="2" />
    {/* Guards */}
    <rect x="11" y="9" width="2" height="1" />
    <rect x="9" y="11" width="1" height="2" />
    <rect x="3" y="9" width="2" height="1" />
    <rect x="5" y="11" width="1" height="2" />
  </PixelSvg>
);

export const PixelSparkleIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* 4-point magic rune sparkle */}
    <rect x="7" y="1" width="2" height="14" />
    <rect x="1" y="7" width="14" height="2" />
    <rect x="5" y="5" width="6" height="6" />
    <rect x="6" y="6" width="4" height="4" opacity="0.3" />
  </PixelSvg>
);

export const PixelPawIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Main pad */}
    <rect x="4" y="8" width="8" height="5" />
    <rect x="5" y="7" width="6" height="7" />
    {/* Toe beans */}
    <rect x="2" y="4" width="2" height="3" />
    <rect x="5" y="2" width="2" height="3" />
    <rect x="9" y="2" width="2" height="3" />
    <rect x="12" y="4" width="2" height="3" />
  </PixelSvg>
);

export const PixelAntennaIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    {/* Center mast & beacon */}
    <rect x="7" y="1" width="2" height="2" />
    <rect x="7" y="3" width="2" height="11" />
    <rect x="4" y="14" width="8" height="2" />
    {/* Wave arcs */}
    <rect x="4" y="2" width="1" height="2" />
    <rect x="11" y="2" width="1" height="2" />
    <rect x="3" y="4" width="1" height="4" />
    <rect x="12" y="4" width="1" height="4" />
    <rect x="1" y="3" width="1" height="6" opacity="0.6" />
    <rect x="14" y="3" width="1" height="6" opacity="0.6" />
  </PixelSvg>
);

export interface PixelElementIconProps extends PixelIconProps {
  type: string;
}

export const PixelElementIcon: React.FC<PixelElementIconProps> = ({ type, ...props }) => {
  const normType = type.toLowerCase();
  if (normType === 'fire') {
    return (
      <PixelSvg {...props}>
        <rect x="7" y="2" width="2" height="2" fill="#d04648" />
        <rect x="5" y="4" width="6" height="3" fill="#d27d2c" />
        <rect x="4" y="7" width="8" height="4" fill="#d27d2c" />
        <rect x="3" y="11" width="10" height="3" fill="#d04648" />
        <rect x="6" y="8" width="4" height="4" fill="#dad45e" />
      </PixelSvg>
    );
  }
  if (normType === 'water') {
    return (
      <PixelSvg {...props}>
        <rect x="7" y="2" width="2" height="2" fill="#4d9be6" />
        <rect x="6" y="4" width="4" height="2" fill="#4d9be6" />
        <rect x="5" y="6" width="6" height="3" fill="#597dce" />
        <rect x="4" y="9" width="8" height="4" fill="#597dce" />
        <rect x="6" y="13" width="4" height="1" fill="#30346d" />
        <rect x="6" y="7" width="2" height="3" fill="#deeed6" opacity="0.8" />
      </PixelSvg>
    );
  }
  if (normType === 'grass') {
    return (
      <PixelSvg {...props}>
        <rect x="4" y="3" width="3" height="3" fill="#6daa2c" />
        <rect x="9" y="3" width="3" height="3" fill="#6daa2c" />
        <rect x="5" y="6" width="6" height="3" fill="#346524" />
        <rect x="7" y="9" width="2" height="5" fill="#346524" />
        <rect x="3" y="14" width="10" height="1" fill="#854c30" />
      </PixelSvg>
    );
  }
  if (normType === 'electric') {
    return (
      <PixelSvg {...props}>
        <rect x="8" y="1" width="3" height="4" fill="#dad45e" />
        <rect x="6" y="5" width="4" height="3" fill="#dad45e" />
        <rect x="4" y="8" width="8" height="2" fill="#d27d2c" />
        <rect x="5" y="10" width="4" height="3" fill="#dad45e" />
        <rect x="6" y="13" width="2" height="2" fill="#dad45e" />
      </PixelSvg>
    );
  }
  if (normType === 'ice') {
    return (
      <PixelSvg {...props}>
        <rect x="7" y="1" width="2" height="14" fill="#98d8d8" />
        <rect x="1" y="7" width="14" height="2" fill="#98d8d8" />
        <rect x="4" y="4" width="2" height="2" fill="#deeed6" />
        <rect x="10" y="4" width="2" height="2" fill="#deeed6" />
        <rect x="4" y="10" width="2" height="2" fill="#deeed6" />
        <rect x="10" y="10" width="2" height="2" fill="#deeed6" />
      </PixelSvg>
    );
  }
  if (normType === 'flying') {
    return (
      <PixelSvg {...props}>
        <rect x="2" y="5" width="5" height="2" fill="#8595a1" />
        <rect x="9" y="5" width="5" height="2" fill="#8595a1" />
        <rect x="4" y="7" width="3" height="2" fill="#deeed6" />
        <rect x="9" y="7" width="3" height="2" fill="#deeed6" />
        <rect x="6" y="9" width="4" height="4" fill="#4d9be6" />
      </PixelSvg>
    );
  }
  if (normType === 'bug') {
    return (
      <PixelSvg {...props}>
        <rect x="5" y="2" width="2" height="2" fill="#a8b820" />
        <rect x="9" y="2" width="2" height="2" fill="#a8b820" />
        <rect x="6" y="4" width="4" height="3" fill="#6daa2c" />
        <rect x="5" y="7" width="6" height="5" fill="#346524" />
        <rect x="3" y="8" width="2" height="1" fill="#a8b820" />
        <rect x="11" y="8" width="2" height="1" fill="#a8b820" />
        <rect x="6" y="12" width="4" height="2" fill="#6daa2c" />
      </PixelSvg>
    );
  }
  if (normType === 'rock' || normType === 'ground') {
    return (
      <PixelSvg {...props}>
        <rect x="5" y="3" width="6" height="3" fill="#854c30" />
        <rect x="3" y="6" width="10" height="5" fill="#757161" />
        <rect x="4" y="11" width="8" height="3" fill="#854c30" />
        <rect x="6" y="6" width="3" height="3" fill="#d2a474" opacity="0.6" />
      </PixelSvg>
    );
  }
  if (normType === 'ghost' || normType === 'poison' || normType === 'psychic') {
    return (
      <PixelSvg {...props}>
        <rect x="5" y="2" width="6" height="3" fill="#705898" />
        <rect x="4" y="5" width="8" height="6" fill="#7038f8" />
        <rect x="6" y="6" width="1" height="2" fill="#deeed6" />
        <rect x="9" y="6" width="1" height="2" fill="#deeed6" />
        <rect x="3" y="11" width="3" height="3" fill="#442434" />
        <rect x="7" y="11" width="2" height="3" fill="#442434" />
        <rect x="10" y="11" width="3" height="3" fill="#442434" />
      </PixelSvg>
    );
  }
  if (normType === 'fighting') {
    return (
      <PixelSvg {...props}>
        <rect x="5" y="2" width="6" height="4" fill="#c03028" />
        <rect x="4" y="6" width="8" height="4" fill="#d04648" />
        <rect x="5" y="10" width="6" height="4" fill="#854c30" />
      </PixelSvg>
    );
  }
  if (normType === 'steel') {
    return (
      <PixelSvg {...props}>
        <rect x="3" y="3" width="10" height="3" fill="#b8b8d0" />
        <rect x="5" y="6" width="6" height="5" fill="#8595a1" />
        <rect x="2" y="11" width="12" height="3" fill="#4e4a4e" />
      </PixelSvg>
    );
  }
  if (normType === 'dragon' || normType === 'champion') {
    return (
      <PixelSvg {...props}>
        <rect x="2" y="11" width="12" height="2" fill="#b45309" />
        <rect x="2" y="6" width="2" height="5" fill="#f59e0b" />
        <rect x="7" y="4" width="2" height="7" fill="#f59e0b" />
        <rect x="12" y="6" width="2" height="5" fill="#f59e0b" />
        <rect x="4" y="9" width="3" height="2" fill="#b45309" />
        <rect x="9" y="9" width="3" height="2" fill="#b45309" />
        <rect x="7" y="3" width="2" height="1" fill="#dc2626" />
      </PixelSvg>
    );
  }
  // Normal / Fallback
  return (
    <PixelSvg {...props}>
      <rect x="6" y="2" width="4" height="2" fill="#757161" />
      <rect x="4" y="4" width="8" height="8" fill="#a8a878" />
      <rect x="6" y="12" width="4" height="2" fill="#757161" />
      <rect x="6" y="6" width="4" height="4" fill="#deeed6" opacity="0.6" />
    </PixelSvg>
  );
};

export interface PixelGymBadgeIconProps extends PixelIconProps {
  order: number;
  defeated?: boolean;
}

export const PixelGymBadgeIcon: React.FC<PixelGymBadgeIconProps> = ({ order, defeated = true, size = 16, className = '', ...props }) => {
  const badgeColors: Record<number, { outer: string; inner: string; core: string }> = {
    1: { outer: '#4d9be6', inner: '#cfe9f7', core: '#ffffff' }, // Zephyr (Flying)
    2: { outer: '#6daa2c', inner: '#a8b820', core: '#dad45e' }, // Hive (Bug)
    3: { outer: '#a8a878', inner: '#deeed6', core: '#ffffff' }, // Plain (Normal)
    4: { outer: '#7038f8', inner: '#442434', core: '#c084fc' }, // Fog (Ghost)
    5: { outer: '#c03028', inner: '#d04648', core: '#fef08a' }, // Storm (Fighting)
    6: { outer: '#8595a1', inner: '#b8b8d0', core: '#ffffff' }, // Mineral (Steel)
    7: { outer: '#98d8d8', inner: '#cfe9f7', core: '#67e8f9' }, // Glacier (Ice)
    8: { outer: '#7038f8', inner: '#d27d2c', core: '#fbbf24' }, // Rising (Dragon)
    9: { outer: '#854c30', inner: '#b45309', core: '#f59e0b' }, // Boulder (Rock)
    10: { outer: '#30346d', inner: '#4d9be6', core: '#a5f3fc' }, // Cascade (Water)
    11: { outer: '#b45309', inner: '#dad45e', core: '#fef08a' }, // Thunder (Electric)
    12: { outer: '#346524', inner: '#6daa2c', core: '#ec4899' }, // Rainbow (Grass)
    13: { outer: '#442434', inner: '#9333ea', core: '#f43f5e' }, // Soul (Poison)
    14: { outer: '#9333ea', inner: '#f43f5e', core: '#fef08a' }, // Marsh (Psychic)
    15: { outer: '#b91c1c', inner: '#d27d2c', core: '#fbbf24' }, // Volcano (Fire)
    16: { outer: '#b45309', inner: '#346524', core: '#38bdf8' }, // Earth (Ground/Champion)
  };

  const scheme = badgeColors[order] ?? { outer: '#b45309', inner: '#f59e0b', core: '#fef08a' };

  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 16 16"
      shapeRendering="crispEdges"
      aria-hidden="true"
      className={`inline-block shrink-0 ${!defeated ? 'grayscale opacity-35' : ''} ${className}`}
      {...props}
    >
      {/* Outer faceted metal crest */}
      <rect x="5" y="1" width="6" height="1" fill={scheme.outer} />
      <rect x="3" y="2" width="10" height="2" fill={scheme.outer} />
      <rect x="2" y="4" width="12" height="8" fill={scheme.outer} />
      <rect x="3" y="12" width="10" height="2" fill={scheme.outer} />
      <rect x="5" y="14" width="6" height="1" fill={scheme.outer} />

      {/* Gem inlay */}
      <rect x="4" y="4" width="8" height="8" fill={scheme.inner} />

      {/* Center jewel core & specular highlight */}
      <rect x="6" y="6" width="4" height="4" fill={scheme.core} />
      <rect x="5" y="5" width="2" height="2" fill="#ffffff" opacity="0.9" />
    </svg>
  );
};

export interface PixelBookClaspProps extends React.SVGProps<SVGSVGElement> {
  corner: 'tl' | 'tr' | 'bl' | 'br';
  size?: number;
}

export const PixelBookClasp: React.FC<PixelBookClaspProps> = ({
  corner,
  size = 28,
  className = '',
  ...props
}) => {
  const rotation = {
    tl: '',
    tr: 'rotate(90deg)',
    br: 'rotate(180deg)',
    bl: 'rotate(270deg)',
  }[corner];

  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 28 28"
      shapeRendering="crispEdges"
      aria-hidden="true"
      style={{ transform: rotation, transformOrigin: 'center' }}
      className={`inline-block pointer-events-none ${className}`}
      {...props}
    >
      {/* Outer stepped brass rim */}
      <rect x="0" y="0" width="28" height="4" fill="#78350f" />
      <rect x="0" y="0" width="4" height="28" fill="#78350f" />
      <rect x="0" y="0" width="26" height="2" fill="#fbbf24" />
      <rect x="0" y="0" width="2" height="26" fill="#fbbf24" />

      {/* Main bracket body with decorative cutouts */}
      <rect x="4" y="4" width="20" height="4" fill="#b45309" />
      <rect x="4" y="4" width="4" height="20" fill="#b45309" />
      <rect x="8" y="8" width="12" height="4" fill="#d97706" />
      <rect x="8" y="8" width="4" height="12" fill="#d97706" />
      <rect x="12" y="12" width="6" height="4" fill="#b45309" />
      <rect x="12" y="12" width="4" height="6" fill="#b45309" />

      {/* Corner notch teeth */}
      <rect x="24" y="0" width="4" height="8" fill="#78350f" />
      <rect x="0" y="24" width="8" height="4" fill="#78350f" />
      <rect x="24" y="0" width="2" height="6" fill="#fbbf24" />
      <rect x="0" y="24" width="6" height="2" fill="#fbbf24" />

      {/* Pierced runic center cutout */}
      <rect x="10" y="10" width="4" height="4" fill="rgba(0,0,0,0.4)" />

      {/* 3 Heavy brass rivets with specular highlight */}
      <rect x="3" y="3" width="4" height="4" fill="#451a03" />
      <rect x="4" y="4" width="2" height="2" fill="#fef08a" />
      <rect x="18" y="2" width="4" height="4" fill="#451a03" />
      <rect x="19" y="3" width="2" height="2" fill="#fef08a" />
      <rect x="2" y="18" width="4" height="4" fill="#451a03" />
      <rect x="3" y="19" width="2" height="2" fill="#fef08a" />
    </svg>
  );
};

export interface PixelPageCornerProps extends React.SVGProps<SVGSVGElement> {
  corner: 'tl' | 'tr' | 'bl' | 'br';
  size?: number;
}

export const PixelPageCorner: React.FC<PixelPageCornerProps> = ({
  corner,
  size = 14,
  className = '',
  ...props
}) => {
  const rotation = {
    tl: '',
    tr: 'rotate(90deg)',
    br: 'rotate(180deg)',
    bl: 'rotate(270deg)',
  }[corner];

  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 14 14"
      shapeRendering="crispEdges"
      aria-hidden="true"
      style={{ transform: rotation, transformOrigin: 'center' }}
      className={`inline-block pointer-events-none opacity-60 ${className}`}
      {...props}
    >
      {/* Outer L boundary */}
      <rect x="0" y="0" width="14" height="2" fill="var(--ws-border-soft)" />
      <rect x="0" y="0" width="2" height="14" fill="var(--ws-border-soft)" />
      {/* Inner tick */}
      <rect x="3" y="3" width="8" height="1" fill="var(--ws-border-soft)" />
      <rect x="3" y="3" width="1" height="8" fill="var(--ws-border-soft)" />
      {/* Corner diamond gem flourish */}
      <rect x="5" y="5" width="2" height="2" fill="var(--ws-brass)" />
    </svg>
  );
};

export const PixelSpeakerIcon: React.FC<PixelIconProps & { active?: boolean }> = ({
  active = false,
  ...props
}) => (
  <PixelSvg {...props}>
    {/* Speaker body */}
    <rect x="2" y="6" width="3" height="4" />
    <rect x="5" y="4" width="2" height="8" />
    <rect x="7" y="2" width="2" height="12" />
    {/* Sound waves */}
    <rect x="11" y="5" width="1" height="6" opacity={active ? 1 : 0.75} />
    <rect x="13" y="3" width="1" height="10" opacity={active ? 1 : 0.45} />
  </PixelSvg>
);

export const PixelEditIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="11" y="2" width="3" height="3" />
    <rect x="9" y="4" width="3" height="3" />
    <rect x="7" y="6" width="3" height="3" />
    <rect x="5" y="8" width="3" height="3" />
    <rect x="3" y="10" width="3" height="3" />
    <rect x="2" y="12" width="2" height="2" />
    <rect x="2" y="14" width="12" height="1" opacity="0.55" />
  </PixelSvg>
);

export const PixelChartIcon: React.FC<PixelIconProps> = (props) => (
  <PixelSvg {...props}>
    <rect x="2" y="9" width="3" height="5" />
    <rect x="6" y="5" width="3" height="9" />
    <rect x="10" y="2" width="3" height="12" />
    <rect x="1" y="14" width="14" height="1" />
  </PixelSvg>
);
