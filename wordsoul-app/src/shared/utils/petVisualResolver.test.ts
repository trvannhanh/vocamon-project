import { describe, expect, it } from 'vitest';
import { resolvePetVisual } from './petVisualResolver';

describe('resolvePetVisual', () => {
  it('resolves Avatar slot when present and falls back to Base when absent', () => {
    const withAvatar = resolvePetVisual(
      {
        imageUrl: 'https://cdn.example/mote-base.png',
        visualAssets: {
          Base: { slot: 'Base', url: 'https://cdn.example/mote-base.png', version: 1 },
          Avatar: { slot: 'Avatar', url: 'https://cdn.example/mote-avatar.png', version: 1 },
        },
      },
      'avatar',
    );
    expect(withAvatar).toEqual({
      url: 'https://cdn.example/mote-avatar.png',
      resolvedSlot: 'avatar',
      mode: 'image',
      frameCount: 1,
      fps: 1,
    });

    const withoutAvatar = resolvePetVisual({ imageUrl: 'https://cdn.example/mote-base.png' }, 'avatar');
    expect(withoutAvatar.url).toBe('https://cdn.example/mote-base.png');
    expect(withoutAvatar.resolvedSlot).toBe('base');
  });

  it('resolves IdleSprite as spritesheet when frameCount > 1 and as image when GIF/WebP (frameCount <= 1)', () => {
    const sheet = resolvePetVisual(
      {
        imageUrl: 'https://cdn.example/mote-base.png',
        visualAssets: {
          IdleSprite: {
            slot: 'IdleSprite',
            url: 'https://cdn.example/mote-idle-sheet.png',
            version: 1,
            frameCount: 4,
            fps: 4,
          },
        },
      },
      'idle',
    );
    expect(sheet.mode).toBe('spritesheet');
    expect(sheet.frameCount).toBe(4);
    expect(sheet.fps).toBe(4);
    expect(sheet.resolvedSlot).toBe('idle');

    const animatedWebp = resolvePetVisual(
      {
        imageUrl: 'https://cdn.example/mote-base.png',
        visualAssets: {
          IdleSprite: {
            slot: 'IdleSprite',
            url: 'https://cdn.example/mote-idle.webp',
            version: 1,
            frameCount: 1,
          },
        },
      },
      'idle',
    );
    expect(animatedWebp.mode).toBe('image');
    expect(animatedWebp.url).toBe('https://cdn.example/mote-idle.webp');
    expect(animatedWebp.resolvedSlot).toBe('idle');
  });

  it('falls back to default placeholder when imageUrl is missing', () => {
    const resolved = resolvePetVisual({}, 'base');
    expect(resolved.url).toBe('/assets/pet-default.svg');
    expect(resolved.resolvedSlot).toBe('base');
  });
});
