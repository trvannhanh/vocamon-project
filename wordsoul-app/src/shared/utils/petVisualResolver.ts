import type { PetImageSlotAssetDto } from '../../types/PetDto';

export type SoulkinVisualSlot = 'base' | 'avatar' | 'idle';

export interface PetVisualSource {
  imageUrl?: string | null;
  avatarUrl?: string | null;
  visualAssets?: Record<string, PetImageSlotAssetDto> | null;
}

export interface ResolvedPetVisual {
  url: string;
  resolvedSlot: SoulkinVisualSlot;
  mode: 'image' | 'spritesheet';
  frameCount: number;
  fps: number;
}

const DEFAULT_FALLBACK_URL = '/assets/pet-default.svg';

/**
 * Resolves the best available visual asset for a Soulkin given a requested slot:
 * - 'avatar' -> visualAssets.Avatar -> avatarUrl -> visualAssets.Base -> imageUrl
 * - 'idle'   -> visualAssets.IdleSprite (sprite sheet or animated GIF/WebP/APNG) -> Base -> imageUrl
 * - 'base'   -> visualAssets.Base -> imageUrl
 */
export function resolvePetVisual(
  source: PetVisualSource,
  preferredSlot: SoulkinVisualSlot = 'base',
): ResolvedPetVisual {
  const assets = source.visualAssets ?? undefined;
  const baseUrl = assets?.Base?.url?.trim() || source.imageUrl?.trim() || DEFAULT_FALLBACK_URL;

  if (preferredSlot === 'avatar') {
    const avatarUrl = assets?.Avatar?.url?.trim() || source.avatarUrl?.trim();
    if (avatarUrl) {
      return {
        url: avatarUrl,
        resolvedSlot: 'avatar',
        mode: 'image',
        frameCount: 1,
        fps: 1,
      };
    }
    return {
      url: baseUrl,
      resolvedSlot: 'base',
      mode: 'image',
      frameCount: 1,
      fps: 1,
    };
  }

  if (preferredSlot === 'idle') {
    const idle = assets?.IdleSprite;
    if (idle?.url?.trim()) {
      const frames =
        idle.frameCount && idle.frameCount > 1
          ? Math.min(32, Math.max(2, Math.floor(idle.frameCount)))
          : 1;
      const fps = idle.fps && idle.fps > 0 ? idle.fps : 3;
      return {
        url: idle.url.trim(),
        resolvedSlot: 'idle',
        mode: frames > 1 ? 'spritesheet' : 'image',
        frameCount: frames,
        fps,
      };
    }
    return {
      url: baseUrl,
      resolvedSlot: 'base',
      mode: 'image',
      frameCount: 1,
      fps: 1,
    };
  }

  return {
    url: baseUrl,
    resolvedSlot: 'base',
    mode: 'image',
    frameCount: 1,
    fps: 1,
  };
}
