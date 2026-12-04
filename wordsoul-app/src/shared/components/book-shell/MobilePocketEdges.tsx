import React from 'react';

interface MobileEdgeProps {
  side: 'left' | 'right';
}

/**
 * Physical bound stitched spine gutter for mobile single-page ("Pocket Grimoire") view.
 * Mirrors to the right edge when reading Page 1 (Left Folio) and to the left edge
 * when reading Page 2 (Right Folio) or Appendix sheets.
 */
export const MobileSpineGutter: React.FC<MobileEdgeProps> = ({ side }) => {
  return (
    <div
      aria-hidden="true"
      className={`flex md:hidden mobile-spine-gutter shrink-0 flex-col items-center justify-between py-8 select-none pointer-events-none ${
        side === 'right' ? 'mobile-spine-gutter-right' : 'mobile-spine-gutter-left'
      }`}
    >
      {/* Vertical sewn binding thread */}
      <div className="book-spine-stitches absolute inset-y-2 left-1/2 -translate-x-1/2 w-[2px]" />

      {/* Compact raised leather bands along the binding spine */}
      <div className="mobile-spine-band relative z-10" />
      <div className="mobile-spine-band relative z-10" />
      <div className="mobile-spine-band relative z-10" />

      {/* Compact hanging crimson silk ribbon bookmark tucked into top of spine */}
      <svg
        width="10"
        height="46"
        viewBox="0 0 10 46"
        shapeRendering="crispEdges"
        className="absolute -top-0.5 left-1/2 -translate-x-1/2 drop-shadow-[1px_2px_0_rgba(0,0,0,0.4)] z-20"
      >
        <rect x="2" y="0" width="6" height="3" fill="#7f1d1d" />
        <rect x="1" y="3" width="8" height="34" fill="var(--ws-crimson)" />
        <rect x="1" y="3" width="1" height="34" fill="#7f1d1d" />
        <rect x="4" y="3" width="2" height="33" fill="#fbbf24" opacity="0.85" />
        <rect x="1" y="37" width="8" height="3" fill="var(--ws-crimson)" />
        <rect x="1" y="40" width="3" height="3" fill="var(--ws-crimson)" />
        <rect x="6" y="40" width="3" height="3" fill="var(--ws-crimson)" />
        <rect x="1" y="43" width="2" height="2" fill="var(--ws-crimson)" />
        <rect x="7" y="43" width="2" height="2" fill="var(--ws-crimson)" />
      </svg>
    </div>
  );
};

/**
 * Compact stepped parchment fore-edge stack on the unbound outer side of the folded notebook.
 */
export const MobileForeEdge: React.FC<MobileEdgeProps> = ({ side }) => {
  return (
    <div
      aria-hidden="true"
      className={`block md:hidden shrink-0 pointer-events-none ${
        side === 'left' ? 'mobile-fore-edge-left' : 'mobile-fore-edge-right'
      }`}
    />
  );
};
