import React, { useEffect, useRef, useState } from 'react';
import { Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { BOOK_CHAPTERS, resolveBookRoute, type BookChapterDef } from './bookChapters';
import DeskCornerBar from './DeskCornerBar';
import { soundEngine } from '../../audio/soundEngine';
import {
  PixelBookClasp,
  PixelCompassIcon,
  PixelCreatureIcon,
  PixelFlameIcon,
  PixelQuillIcon,
  PixelSwordIcon,
  type PixelIconProps,
} from '../pixel-icons/PixelIcons';

const CHAPTER_STYLE: Record<BookChapterDef['id'], { accent: string; Icon: React.FC<PixelIconProps> }> = {
  station: { accent: 'var(--ws-amber)', Icon: PixelFlameIcon },
  journal: { accent: 'var(--ws-soul)', Icon: PixelQuillIcon },
  atlas: { accent: 'var(--ws-emerald)', Icon: PixelCompassIcon },
  vocadex: { accent: 'var(--ws-legendary)', Icon: PixelCreatureIcon },
  arena: { accent: 'var(--ws-crimson)', Icon: PixelSwordIcon },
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
      soundEngine.playSfx('sfx_book_page_flip');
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
    <div className="fixed inset-0 h-[100dvh] w-full desk-bg flex flex-col overflow-hidden select-none overscroll-none">
      {/* Top Desk Corner Utilities (No Web Header) */}
      <DeskCornerBar chapter={activeChapter} isAppendix={resolved.isAppendix} />

      {/* Antique Brass Drafting Ruler dividing desk workspace from grimoire */}
      <div className="desk-ruler w-full my-0.5 shrink-0" aria-hidden="true" />

      {/* Full-Viewport Leather Hardcover Atlas Frame */}
      <main className="flex-1 min-w-0 min-h-0 w-full px-2 sm:px-2.5 md:px-3 pb-0 md:pb-2.5 flex overflow-hidden">
        <div className="relative flex-1 min-w-0 min-h-0 flex items-stretch">
          <div className="book-cover flex-1 min-w-0 min-h-0 p-1.5 sm:p-2 flex items-stretch relative book-stage-3d overflow-hidden">
            {/* Ornate 16-bit Pierced Brass Cover Corner Clasps (Desktop: 30px, Mobile: 18px) */}
            <PixelBookClasp corner="tl" size={30} className="hidden md:block absolute -top-1 -left-1 z-30" />
            <PixelBookClasp corner="tr" size={30} className="hidden md:block absolute -top-1 -right-1 z-30" />
            <PixelBookClasp corner="bl" size={30} className="hidden md:block absolute -bottom-1 -left-1 z-30" />
            <PixelBookClasp corner="br" size={30} className="hidden md:block absolute -bottom-1 -right-1 z-30" />

            <PixelBookClasp corner="tl" size={18} className="md:hidden absolute top-0 left-0 z-30 pointer-events-none" />
            <PixelBookClasp corner="tr" size={18} className="md:hidden absolute top-0 right-0 z-30 pointer-events-none" />
            <PixelBookClasp corner="bl" size={18} className="md:hidden absolute bottom-0 left-0 z-30 pointer-events-none" />
            <PixelBookClasp corner="br" size={18} className="md:hidden absolute bottom-0 right-0 z-30 pointer-events-none" />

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
                  className="hidden md:flex pointer-events-none absolute inset-y-0 left-1/2 -translate-x-1/2 w-6 flex-col items-center justify-between py-10 z-20"
                >
                  <div className="book-spine-seam absolute inset-0" />
                  <div className="book-spine-stitches relative h-full w-[2px]" />

                  {/* 4 Raised Leather Bands Across the Binding */}
                  <div className="spine-raised-band relative z-10" />
                  <div className="spine-raised-band relative z-10" />
                  <div className="spine-raised-band relative z-10" />
                  <div className="spine-raised-band relative z-10" />

                  {/* Hanging Royal Silk Ribbon Bookmark */}
                  <svg
                    width="16"
                    height="160"
                    viewBox="0 0 16 160"
                    shapeRendering="crispEdges"
                    className="absolute -top-1 left-1/2 -translate-x-1/2 drop-shadow-[2px_3px_0_rgba(0,0,0,0.38)] z-25"
                  >
                    {/* Top knot */}
                    <rect x="3" y="0" width="10" height="4" fill="#7f1d1d" />
                    {/* Main ribbon body */}
                    <rect x="2" y="4" width="12" height="136" fill="var(--ws-crimson)" />
                    {/* Left shadow border */}
                    <rect x="2" y="4" width="1" height="136" fill="#7f1d1d" />
                    {/* Golden embroidered thread running down the ribbon */}
                    <rect x="7" y="4" width="2" height="134" fill="#fbbf24" opacity="0.85" />
                    {/* Notched fishtail bottom */}
                    <rect x="2" y="140" width="12" height="6" fill="var(--ws-crimson)" />
                    <rect x="2" y="146" width="5" height="5" fill="var(--ws-crimson)" />
                    <rect x="9" y="146" width="5" height="5" fill="var(--ws-crimson)" />
                    <rect x="2" y="151" width="3" height="4" fill="var(--ws-crimson)" />
                    <rect x="11" y="151" width="3" height="4" fill="var(--ws-crimson)" />
                    <rect x="2" y="155" width="2" height="3" fill="var(--ws-crimson)" />
                    <rect x="12" y="155" width="2" height="3" fill="var(--ws-crimson)" />
                  </svg>
                </div>
              )}

              {/* Non-Blocking Two-Sided 3D Leaf Flip Overlay (Desktop Spread) */}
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

              {/* Non-Blocking Vertical 3D Leaf Flip Overlay (Mobile Pocket Grimoire) */}
              {flipEffect && (
                <div
                  key={`mobile-${flipEffect.key}`}
                  aria-hidden="true"
                  className={`md:hidden mobile-flip-leaf-v ${
                    flipEffect.direction === 'forward' ? 'mobile-flip-up' : 'mobile-flip-down'
                  }`}
                >
                  <div className="flip-face flip-face-front" />
                  <div className="flip-face flip-face-back-v" />
                </div>
              )}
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
              const { accent, Icon } = CHAPTER_STYLE[chap.id];
              return (
                <button
                  key={chap.id}
                  type="button"
                  onClick={() => navigate(chap.path)}
                  aria-current={isActive ? 'page' : undefined}
                  className={`thumb-tab text-left px-2.5 py-2 font-pixel text-xs cursor-pointer flex items-center gap-1.5 ${
                    isActive ? 'active' : ''
                  }`}
                  style={{ '--tab-accent': accent } as React.CSSProperties}
                  title={t(chap.titleKey)}
                >
                  <Icon size={13} style={{ color: isActive ? accent : 'currentColor' }} />
                  <span className="font-bold leading-snug truncate">{t(chap.shortKey)}</span>
                </button>
              );
            })}
          </nav>
        </div>
      </main>

      {/* Mobile Pocket Grimoire Hanging Bottom Bookmark Ribbons (< md) */}
      <nav
        aria-label={t('book.atlas_title')}
        className="md:hidden shrink-0 px-3 pt-0 pb-[max(0.5rem,env(safe-area-inset-bottom))] -mt-[3px] grid grid-cols-5 items-start gap-1 z-40"
      >
        {BOOK_CHAPTERS.map((chap) => {
          const isActive = chap.index === activeChapter.index;
          const { accent, Icon } = CHAPTER_STYLE[chap.id];
          return (
            <button
              key={chap.id}
              type="button"
              onClick={() => navigate(chap.path)}
              aria-current={isActive ? 'page' : undefined}
              title={t(chap.titleKey)}
              className={`mobile-bookmark-ribbon px-1 pt-1.5 pb-2 text-center font-pixel text-[11px] font-bold cursor-pointer flex flex-col items-center justify-center gap-1 ${
                isActive ? 'active' : ''
              }`}
              style={{ '--tab-accent': accent } as React.CSSProperties}
            >
              <Icon size={14} style={{ color: isActive ? accent : 'currentColor' }} />
              <span className="truncate max-w-full leading-none text-[11px]">
                {t(chap.shortKey)}
              </span>
            </button>
          );
        })}
      </nav>
    </div>
  );
};

export default BookShellLayout;
