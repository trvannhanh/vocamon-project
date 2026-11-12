import React, { useEffect, useRef, useState } from 'react';
import { Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { BOOK_CHAPTERS, resolveBookRoute, type BookChapterDef } from './bookChapters';
import DeskCornerBar from './DeskCornerBar';
import {
  PixelCompassIcon,
  PixelCreatureIcon,
  PixelFlameIcon,
  PixelQuillIcon,
  PixelSwordIcon,
  type PixelIconProps,
} from '../pixel-icons/PixelIcons';

const CHAPTER_STYLE: Record<BookChapterDef['id'], { roman: string; accent: string; Icon: React.FC<PixelIconProps> }> = {
  station: { roman: 'I', accent: 'var(--ws-amber)', Icon: PixelFlameIcon },
  journal: { roman: 'II', accent: 'var(--ws-soul)', Icon: PixelQuillIcon },
  atlas: { roman: 'III', accent: 'var(--ws-emerald)', Icon: PixelCompassIcon },
  vocadex: { roman: 'IV', accent: 'var(--ws-legendary)', Icon: PixelCreatureIcon },
  arena: { roman: 'V', accent: 'var(--ws-crimson)', Icon: PixelSwordIcon },
};

interface FlipEffect {
  key: number;
  direction: 'forward' | 'backward';
  leafCount: number;
}

export const BookShellLayout: React.FC = () => {
  const { t } = useTranslation('common');
  const location = useLocation();
  const navigate = useNavigate();

  const resolved = resolveBookRoute(location.pathname);
  const activeChapter = resolved.chapter;
  const prevChapterRef = useRef<number>(activeChapter.index);
  const [flipEffect, setFlipEffect] = useState<FlipEffect | null>(null);

  // Trigger non-blocking 3D leaf flip when switching between chapters
  useEffect(() => {
    const prev = prevChapterRef.current;
    const next = activeChapter.index;
    if (prev !== next) {
      const direction: 'forward' | 'backward' = next > prev ? 'forward' : 'backward';
      const delta = Math.abs(next - prev);
      const key = Date.now();
      setFlipEffect({
        key,
        direction,
        leafCount: delta > 1 ? 2 : 1,
      });
      prevChapterRef.current = next;

      const timer = setTimeout(() => {
        setFlipEffect((cur) => (cur?.key === key ? null : cur));
      }, 480);
      return () => clearTimeout(timer);
    }
  }, [activeChapter.index]);

  // Keyboard ArrowLeft / ArrowRight navigation between main chapter spreads
  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (resolved.isAppendix) return;
      const target = e.target as HTMLElement | null;
      const tag = target?.tagName;
      if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || target?.isContentEditable) {
        return;
      }
      if (e.key === 'ArrowRight' && activeChapter.index < 5) {
        const nextChap = BOOK_CHAPTERS.find((c) => c.index === activeChapter.index + 1);
        if (nextChap) navigate(nextChap.path);
      } else if (e.key === 'ArrowLeft' && activeChapter.index > 1) {
        const prevChap = BOOK_CHAPTERS.find((c) => c.index === activeChapter.index - 1);
        if (prevChap) navigate(prevChap.path);
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [activeChapter.index, navigate, resolved.isAppendix]);

  // Dynamic paper fore-edge stack thicknesses based on active chapter (1..5)
  const leftStackWidth = 2 + (activeChapter.index - 1) * 4;
  const rightStackWidth = 2 + (5 - activeChapter.index) * 4;

  return (
    <div className="h-[100dvh] w-screen desk-bg flex flex-col overflow-hidden select-none">
      {/* Top Desk Corner Utilities (No Web Header) */}
      <DeskCornerBar chapter={activeChapter} isAppendix={resolved.isAppendix} />

      {/* Full-Viewport Leather Hardcover Atlas Frame */}
      <main className="flex-1 min-h-0 w-full px-1.5 sm:px-3 pb-1.5 md:pb-2.5 flex">
        <div className="relative flex-1 min-h-0 flex items-stretch">
          <div className="book-cover flex-1 min-h-0 p-1 sm:p-1.5 md:p-2 flex items-stretch relative book-stage-3d">
            {/* Pixel Brass Cover Corner Clasps */}
            <span aria-hidden="true" className="book-corner-clasp absolute top-1 left-1 border-t-2 border-l-2 z-30" />
            <span aria-hidden="true" className="book-corner-clasp absolute top-1 right-1 border-t-2 border-r-2 z-30" />
            <span aria-hidden="true" className="book-corner-clasp absolute bottom-1 left-1 border-b-2 border-l-2 z-30" />
            <span aria-hidden="true" className="book-corner-clasp absolute bottom-1 right-1 border-b-2 border-r-2 z-30" />

            {/* Dynamic Left Fore-Edge Paper Stack */}
            <div
              aria-hidden="true"
              className="hidden md:block paper-stack-left shrink-0 my-0.5"
              style={{ width: `${leftStackWidth}px` }}
            />

            {/* Open Pages Stage */}
            <div className="flex-1 min-w-0 min-h-0 relative flex">
              <div
                key={`spread-${activeChapter.id}-${resolved.isAppendix ? location.pathname : 'main'}`}
                className="flex-1 min-w-0 min-h-0 flex flex-col spread-settle"
              >
                <Outlet />
              </div>

              {/* Sewn Center Spine Crease & Hanging Pixel Silk Ribbon (2-page desktop spread) */}
              {!resolved.isAppendix && (
                <div
                  aria-hidden="true"
                  className="hidden md:flex pointer-events-none absolute inset-y-0 left-1/2 -translate-x-1/2 w-5 flex-col items-center z-20"
                >
                  <div className="book-spine-seam absolute inset-0" />
                  <div className="book-spine-stitches relative h-full w-[2px]" />
                  <svg
                    width="14"
                    height="24"
                    viewBox="0 0 14 24"
                    shapeRendering="crispEdges"
                    className="absolute -top-1 left-1/2 -translate-x-1/2 drop-shadow-[1px_2px_0_rgba(0,0,0,0.35)]"
                  >
                    <rect x="2" y="0" width="10" height="18" fill="var(--ws-crimson)" />
                    <rect x="4" y="0" width="2" height="16" fill="var(--ws-amber)" opacity="0.55" />
                    <rect x="2" y="18" width="4" height="3" fill="var(--ws-crimson)" />
                    <rect x="8" y="18" width="4" height="3" fill="var(--ws-crimson)" />
                    <rect x="2" y="21" width="2" height="2" fill="var(--ws-crimson)" />
                    <rect x="10" y="21" width="2" height="2" fill="var(--ws-crimson)" />
                  </svg>
                </div>
              )}

              {/* Non-Blocking Two-Sided 3D Leaf Flip Overlay */}
              {flipEffect &&
                Array.from({ length: flipEffect.leafCount }).map((_, idx) => (
                  <div
                    key={`${flipEffect.key}-${idx}`}
                    aria-hidden="true"
                    className={`hidden md:block flip-leaf-3d absolute inset-y-0 right-0 w-1/2 z-40 ${
                      flipEffect.direction === 'forward' ? 'anim-turn-forward' : 'anim-turn-backward'
                    }`}
                    style={{ animationDelay: `${idx * 75}ms` }}
                  >
                    <div className="flip-face flip-face-front" />
                    <div className="flip-face flip-face-back" />
                  </div>
                ))}
            </div>

            {/* Dynamic Right Fore-Edge Paper Stack */}
            <div
              aria-hidden="true"
              className="hidden md:block paper-stack-right shrink-0 my-0.5"
              style={{ width: `${rightStackWidth}px` }}
            />
          </div>

          {/* Fixed Right-Edge 5-Bookmark Index Rail (Desktop) */}
          <nav
            aria-label={t('book.atlas_title')}
            className="hidden md:flex flex-col justify-start gap-2 pt-3 -ml-[2px] w-[104px] lg:w-[122px] shrink-0 z-30"
          >
            {BOOK_CHAPTERS.map((chap) => {
              const isActive = chap.index === activeChapter.index;
              const { roman, accent, Icon } = CHAPTER_STYLE[chap.id];
              return (
                <button
                  key={chap.id}
                  type="button"
                  onClick={() => navigate(chap.path)}
                  className={`thumb-tab text-left px-2.5 py-2 font-pixel text-xs cursor-pointer flex items-center gap-1.5 ${
                    isActive ? 'active' : ''
                  }`}
                  style={{ '--tab-accent': accent } as React.CSSProperties}
                  title={t(chap.titleKey)}
                >
                  <span
                    className="font-bitmap text-[9px] w-4 shrink-0 text-center"
                    style={{ color: isActive ? accent : 'var(--ws-ink-muted)' }}
                  >
                    {roman}
                  </span>
                  <Icon size={13} style={{ color: isActive ? accent : 'currentColor' }} />
                  <span className="font-bold leading-snug truncate">{t(chap.shortKey)}</span>
                </button>
              );
            })}
          </nav>
        </div>
      </main>

      {/* Mobile Compact Chapter Bar (< md) */}
      <nav
        aria-label={t('book.atlas_title')}
        className="md:hidden shrink-0 px-2 pb-2 pt-1 border-t grid grid-cols-5 gap-1"
        style={{
          backgroundColor: 'var(--ws-paper-back)',
          borderColor: 'var(--ws-border)',
        }}
      >
        {BOOK_CHAPTERS.map((chap) => {
          const isActive = chap.index === activeChapter.index;
          const { accent, Icon } = CHAPTER_STYLE[chap.id];
          return (
            <button
              key={chap.id}
              type="button"
              onClick={() => navigate(chap.path)}
              className="py-1.5 px-1 text-center font-pixel text-xs font-bold border cursor-pointer flex items-center justify-center gap-1 truncate"
              style={{
                backgroundColor: isActive ? 'var(--ws-paper)' : 'transparent',
                borderColor: isActive ? 'var(--ws-border)' : 'transparent',
                borderBottom: isActive ? `3px solid ${accent}` : '1px solid transparent',
                color: isActive ? 'var(--ws-ink)' : 'var(--ws-ink-muted)',
              }}
            >
              <Icon size={12} style={{ color: isActive ? accent : 'currentColor' }} />
              <span className="truncate">{t(chap.shortKey)}</span>
            </button>
          );
        })}
      </nav>
    </div>
  );
};

export default BookShellLayout;
