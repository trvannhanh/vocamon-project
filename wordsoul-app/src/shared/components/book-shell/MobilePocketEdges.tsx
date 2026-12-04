import React from 'react';

interface MobileForeEdgeProps {
  position: 'top' | 'bottom';
}

/**
 * Physical horizontal stitched leather spine crease for mobile ("Vertical Pocket Grimoire").
 * Sits between the Top Page (01) and Bottom Page (02), or at the top edge of Appendix sheets.
 */
export const MobileHorizontalSpine: React.FC = () => {
  return (
    <div
      aria-hidden="true"
      className="flex md:hidden mobile-h-spine w-full shrink-0 items-center justify-around px-10 select-none pointer-events-none z-20"
    >
      {/* Horizontal sewn binding thread */}
      <div className="mobile-h-spine-stitches absolute inset-x-2 top-1/2 -translate-y-1/2 h-[2px]" />

      {/* 3 Raised Leather Binding Bands */}
      <div className="mobile-h-spine-band relative z-10" />
      <div className="mobile-h-spine-band relative z-10" />
      <div className="mobile-h-spine-band relative z-10" />

      {/* Compact Hanging Crimson Silk Ribbon Bookmark centered on the horizontal spine */}
      <svg
        width="12"
        height="24"
        viewBox="0 0 12 24"
        shapeRendering="crispEdges"
        className="absolute top-[2px] left-1/2 -translate-x-1/2 drop-shadow-[1px_2px_0_rgba(0,0,0,0.42)] z-30"
      >
        <rect x="2" y="0" width="8" height="3" fill="#7f1d1d" />
        <rect x="1" y="3" width="10" height="12" fill="var(--ws-crimson)" />
        <rect x="1" y="3" width="1" height="12" fill="#7f1d1d" />
        <rect x="5" y="3" width="2" height="11" fill="#fbbf24" opacity="0.85" />
        <rect x="1" y="15" width="10" height="3" fill="var(--ws-crimson)" />
        <rect x="1" y="18" width="4" height="3" fill="var(--ws-crimson)" />
        <rect x="7" y="18" width="4" height="3" fill="var(--ws-crimson)" />
        <rect x="1" y="21" width="2" height="3" fill="var(--ws-crimson)" />
        <rect x="9" y="21" width="2" height="3" fill="var(--ws-crimson)" />
      </svg>
    </div>
  );
};

/**
 * Compact horizontal stepped parchment fore-edge stack on the unbound top/bottom outer edge.
 */
export const MobileForeEdgeHorizontal: React.FC<MobileForeEdgeProps> = ({ position }) => {
  return (
    <div
      aria-hidden="true"
      className={`block md:hidden w-full shrink-0 pointer-events-none ${
        position === 'top' ? 'mobile-fore-edge-top' : 'mobile-fore-edge-bottom'
      }`}
    />
  );
};
