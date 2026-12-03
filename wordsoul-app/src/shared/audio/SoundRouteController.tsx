import { useEffect } from 'react';
import { useLocation } from 'react-router-dom';
import { soundEngine } from './soundEngine';

/**
 * Global router listener that keeps BGM & auto-ducking rules synchronized with the active route
 * and unlocks Web Audio safely on the first user gesture.
 */
export function SoundRouteController() {
  const { pathname } = useLocation();

  useEffect(() => {
    soundEngine.syncRoute(pathname);
  }, [pathname]);

  useEffect(() => {
    const unlock = () => {
      soundEngine.unlockFromGesture();
      window.removeEventListener('pointerdown', unlock);
      window.removeEventListener('keydown', unlock);
    };
    window.addEventListener('pointerdown', unlock, { passive: true });
    window.addEventListener('keydown', unlock, { passive: true });
    return () => {
      window.removeEventListener('pointerdown', unlock);
      window.removeEventListener('keydown', unlock);
    };
  }, []);

  return null;
}
