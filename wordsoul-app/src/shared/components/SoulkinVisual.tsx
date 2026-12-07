import React from 'react';
import {
  resolvePetVisual,
  type PetVisualSource,
  type SoulkinVisualSlot,
} from '../utils/petVisualResolver';

export interface SoulkinVisualProps {
  pet: PetVisualSource;
  alt: string;
  slot?: SoulkinVisualSlot;
  className?: string;
  style?: React.CSSProperties;
}

const SPRITE_KEYFRAMES = `
@keyframes ws-soulkin-sprite-strip {
  from { background-position-x: 0%; }
  to { background-position-x: 100%; }
}
@media (prefers-reduced-motion: reduce) {
  .ws-soulkin-sprite-animated {
    animation: none !important;
  }
}
`;

export const SoulkinVisual: React.FC<SoulkinVisualProps> = ({
  pet,
  alt,
  slot = 'base',
  className = '',
  style,
}) => {
  const resolved = resolvePetVisual(pet, slot);

  if (resolved.mode === 'spritesheet') {
    const durationSec = resolved.frameCount / resolved.fps;
    return (
      <>
        <style>{SPRITE_KEYFRAMES}</style>
        <div
          role="img"
          aria-label={alt}
          className={`ws-soulkin-sprite-animated pixel-art ${className}`}
          style={{
            backgroundImage: `url("${resolved.url}")`,
            backgroundRepeat: 'no-repeat',
            backgroundSize: `${resolved.frameCount * 100}% 100%`,
            backgroundPositionY: '50%',
            imageRendering: 'pixelated',
            animation: `ws-soulkin-sprite-strip ${durationSec.toFixed(2)}s steps(${resolved.frameCount}, jump-none) infinite`,
            ...style,
          }}
        />
      </>
    );
  }

  return (
    <img
      src={resolved.url}
      alt={alt}
      className={`object-contain pixel-art ${className}`}
      style={{ imageRendering: 'pixelated', ...style }}
    />
  );
};

export default SoulkinVisual;
