import React, { useEffect, useState } from 'react';

interface QuillitPixelSpriteProps {
  size?: number;
  className?: string;
  animate?: boolean;
}

/**
 * Original 16-bit Pixel Art SVG of Quillit (First Bonded Soulkin / Guide).
 * Styled in Endesga-32 parchment-friendly tones with 2-frame idle animation
 * (respecting prefers-reduced-motion per UI_GRIMOIRE_SYSTEM.md §7.3).
 */
export const QuillitPixelSprite: React.FC<QuillitPixelSpriteProps> = ({
  size = 128,
  className = '',
  animate = true,
}) => {
  const [frame, setFrame] = useState<0 | 1>(0);

  useEffect(() => {
    if (!animate) return;
    if (typeof window !== 'undefined' && window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) {
      return;
    }
    const timer = window.setInterval(() => {
      setFrame((prev) => (prev === 0 ? 1 : 0));
    }, 650);
    return () => window.clearInterval(timer);
  }, [animate]);

  const bodyOffsetY = frame === 1 ? 1 : 0;

  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 32 32"
      shapeRendering="crispEdges"
      role="img"
      aria-label="Quillit — First Bonded Soulkin"
      className={className}
    >
      {/* Brass Grimoire Perch / Ink Nib Base */}
      <rect x="8" y="27" width="16" height="2" fill="#733e39" />
      <rect x="10" y="26" width="12" height="1" fill="#b45309" />
      <rect x="12" y="25" width="8" height="1" fill="#feae34" />

      <g transform={`translate(0, ${bodyOffsetY})`}>
        {/* Ear Tufts (Ink Feather Plumes) */}
        <rect x="9" y="5" width="2" height="3" fill="#262b44" />
        <rect x="11" y="6" width="2" height="2" fill="#3a4466" />
        <rect x="21" y="5" width="2" height="3" fill="#262b44" />
        <rect x="19" y="6" width="2" height="2" fill="#3a4466" />

        {/* Quill Feather Accent on Right Ear */}
        <rect x="23" y="3" width="2" height="2" fill="#ead4aa" />
        <rect x="22" y="4" width="2" height="2" fill="#feae34" />

        {/* Head & Body Outer Outline (Hue-shifted dark ink, no pure #000) */}
        <rect x="10" y="7" width="12" height="1" fill="#181425" />
        <rect x="8" y="8" width="16" height="1" fill="#181425" />
        <rect x="7" y="9" width="18" height="12" fill="#262b44" />
        <rect x="8" y="21" width="16" height="3" fill="#262b44" />
        <rect x="10" y="24" width="12" height="1" fill="#181425" />

        {/* Indigo-Ink Mantle & Shaded Back */}
        <rect x="9" y="8" width="14" height="5" fill="#3a4466" />
        <rect x="8" y="13" width="3" height="8" fill="#3a4466" />
        <rect x="21" y="13" width="3" height="8" fill="#3a4466" />

        {/* Wings (Shift slightly on Frame 2) */}
        <rect x={frame === 1 ? 6 : 7} y="14" width="2" height="6" fill="#5a6988" />
        <rect x={frame === 1 ? 24 : 23} y="14" width="2" height="6" fill="#5a6988" />
        <rect x={frame === 1 ? 6 : 7} y="19" width="2" height="2" fill="#feae34" />
        <rect x={frame === 1 ? 24 : 23} y="19" width="2" height="2" fill="#feae34" />

        {/* Warm Vellum Face Disc & Belly */}
        <rect x="10" y="10" width="12" height="6" fill="#ead4aa" />
        <rect x="11" y="16" width="10" height="7" fill="#fbf7ed" />
        <rect x="12" y="17" width="8" height="5" fill="#ead4aa" />
        {/* Belly Feather Chevrons */}
        <rect x="13" y="18" width="2" height="1" fill="#b86f50" />
        <rect x="17" y="18" width="2" height="1" fill="#b86f50" />
        <rect x="15" y="20" width="2" height="1" fill="#b86f50" />

        {/* Eyes (Warm Amber Lantern Glow — Gentle Blink on Frame 2) */}
        {frame === 0 ? (
          <>
            <rect x="11" y="11" width="3" height="3" fill="#181425" />
            <rect x="12" y="11" width="2" height="2" fill="#feae34" />
            <rect x="12" y="11" width="1" height="1" fill="#fbf7ed" />

            <rect x="18" y="11" width="3" height="3" fill="#181425" />
            <rect x="18" y="11" width="2" height="2" fill="#feae34" />
            <rect x="18" y="11" width="1" height="1" fill="#fbf7ed" />
          </>
        ) : (
          <>
            <rect x="11" y="12" width="3" height="1" fill="#181425" />
            <rect x="12" y="13" width="2" height="1" fill="#feae34" />
            <rect x="18" y="12" width="3" height="1" fill="#181425" />
            <rect x="18" y="13" width="2" height="1" fill="#feae34" />
          </>
        )}

        {/* Brass Beak */}
        <rect x="15" y="14" width="2" height="2" fill="#d77643" />
        <rect x="15" y="14" width="1" height="1" fill="#fee761" />

        {/* Little Talons on Perch */}
        <rect x="12" y="24" width="2" height="2" fill="#d77643" />
        <rect x="18" y="24" width="2" height="2" fill="#d77643" />
      </g>
    </svg>
  );
};
