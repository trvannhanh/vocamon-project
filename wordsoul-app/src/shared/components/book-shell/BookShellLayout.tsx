import React, { useEffect, useRef, useState } from 'react';
import { Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { BOOK_CHAPTERS, resolveBookRoute } from './bookChapters';
import DeskCornerBar from './DeskCornerBar';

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

      {/* Centered Leather Hardcover Atlas Frame */}
      <main className="flex-1 min-h-0 w-full max-w-[1260px] mx-auto px-2 sm:px-5 pb-2.5 md:pb-4 flex">
        <div className="relative flex-1 min-h-0 flex items-stretch">
          <div className="book-cover flex-1 min-h-0 p-1.5 sm:p-2.5 md:p-3 flex items-stretch relative book-stage-3d">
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
            className="hidden md:flex flex-col justify-start gap-2.5 pt-6 -ml-[2px] w-[108px] lg:w-[122px] shrink-0 z-30"
          >
            {BOOK_CHAPTERS.map((chap) => {
              const isActive = chap.index === activeChapter.index;
              return (
                <button
                  key={chap.id}
                  type="button"
                  onClick={() => navigate(chap.path)}
                  className={`thumb-tab text-left px-2.5 py-2.5 font-pixel text-xs cursor-pointer ${
                    isActive ? 'active' : ''
                  }`}
                  title={t(chap.titleKey)}
                >
                  <div className="font-bold leading-tight truncate">{t(chap.shortKey)}</div>
                  <div
                    className="text-[10px] font-sans truncate mt-0.5"
                    style={{ color: isActive ? 'var(--ws-brass)' : 'var(--ws-ink-muted)' }}
                  >
                    tr. {chap.folioLeft}–{chap.folioRight}
                  </div>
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
          return (
            <button
              key={chap.id}
              type="button"
              onClick={() => navigate(chap.path)}
              className="py-1.5 px-1 text-center font-pixel text-[11px] font-bold border cursor-pointer truncate"
              style={{
                backgroundColor: isActive ? 'var(--ws-paper)' : 'transparent',
                borderColor: isActive ? 'var(--ws-border)' : 'transparent',
                borderBottom: isActive ? '3px solid var(--ws-amber)' : '1px solid transparent',
                color: isActive ? 'var(--ws-ink)' : 'var(--ws-ink-muted)',
              }}
            >
              {t(chap.shortKey)}
            </button>
          );
        })}
      </nav>
    </div>
  );
};

export default BookShellLayout;
