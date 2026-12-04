import React, { useCallback, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { PixelArrowIcon, PixelPageCorner } from '../pixel-icons/PixelIcons';
import { BOOK_CHAPTERS, type BookChapterDef } from './bookChapters';
import { MobileForeEdge, MobileSpineGutter } from './MobilePocketEdges';
import { soundEngine } from '../../audio/soundEngine';

const SAFE_EDGE_PX = 30;

export interface BookSpreadProps {
  chapter: BookChapterDef;
  leftTitle?: React.ReactNode;
  rightTitle?: React.ReactNode;
  leftSubtitle?: React.ReactNode;
  rightSubtitle?: React.ReactNode;
  leftHeaderAction?: React.ReactNode;
  rightHeaderAction?: React.ReactNode;
  leftContent: React.ReactNode;
  rightContent: React.ReactNode;
  mobileLeftTabLabel?: string;
  mobileRightTabLabel?: string;
}

interface MobileFlipState {
  key: number;
  dir: 'next' | 'prev';
}

export const BookSpread: React.FC<BookSpreadProps> = ({
  chapter,
  leftTitle,
  rightTitle,
  leftSubtitle,
  rightSubtitle,
  leftHeaderAction,
  rightHeaderAction,
  leftContent,
  rightContent,
  mobileLeftTabLabel,
  mobileRightTabLabel,
}) => {
  const { t } = useTranslation('common');
  const navigate = useNavigate();
  const [mobilePage, setMobilePage] = useState<'left' | 'right'>('left');
  const [mobileFlip, setMobileFlip] = useState<MobileFlipState | null>(null);
  const touchStartRef = useRef<{ x: number; y: number } | null>(null);
  const flipTimerRef = useRef<number | null>(null);

  const prevChapter = BOOK_CHAPTERS.find((c) => c.index === chapter.index - 1);
  const nextChapter = BOOK_CHAPTERS.find((c) => c.index === chapter.index + 1);

  const resolvedLeftLabel =
    mobileLeftTabLabel ?? (typeof leftTitle === 'string' ? leftTitle : t('book.left_page'));
  const resolvedRightLabel =
    mobileRightTabLabel ?? (typeof rightTitle === 'string' ? rightTitle : t('book.right_page'));

  // Always start on Page 1 when switching chapters
  useEffect(() => {
    setMobilePage('left');
    setMobileFlip(null);
  }, [chapter.id]);

  useEffect(() => {
    return () => {
      if (flipTimerRef.current !== null) {
        window.clearTimeout(flipTimerRef.current);
      }
    };
  }, []);

  const flipMobilePage = useCallback(
    (targetPage: 'left' | 'right') => {
      if (targetPage === mobilePage) return;
      const dir: 'next' | 'prev' = targetPage === 'right' ? 'next' : 'prev';
      const key = Date.now();
      setMobilePage(targetPage);
      setMobileFlip({ key, dir });
      soundEngine.playSfx('sfx_book_page_flip');

      if (flipTimerRef.current !== null) {
        window.clearTimeout(flipTimerRef.current);
      }
      flipTimerRef.current = window.setTimeout(() => {
        setMobileFlip((cur) => (cur?.key === key ? null : cur));
      }, 290);
    },
    [mobilePage],
  );

  // Safe-Zone Touch Swipe: ignore 0..30px left/right edges so iOS/Android back-swipe never conflicts
  const handleTouchStart = (e: React.TouchEvent) => {
    const touch = e.touches[0];
    if (!touch) return;

    const vw = window.innerWidth;
    if (touch.clientX < SAFE_EDGE_PX || touch.clientX > vw - SAFE_EDGE_PX) {
      touchStartRef.current = null;
      return;
    }

    const target = e.target as HTMLElement | null;
    if (target?.closest('input, textarea, select, [data-no-swipe="true"]')) {
      touchStartRef.current = null;
      return;
    }

    touchStartRef.current = { x: touch.clientX, y: touch.clientY };
  };

  const handleTouchEnd = (e: React.TouchEvent) => {
    if (!touchStartRef.current) return;
    const touch = e.changedTouches[0];
    if (!touch) {
      touchStartRef.current = null;
      return;
    }

    const dx = touch.clientX - touchStartRef.current.x;
    const dy = touch.clientY - touchStartRef.current.y;
    touchStartRef.current = null;

    if (Math.abs(dx) > 44 && Math.abs(dx) > Math.abs(dy) * 1.4) {
      if (dx < 0 && mobilePage === 'left') {
        flipMobilePage('right');
      } else if (dx > 0 && mobilePage === 'right') {
        flipMobilePage('left');
      }
    }
  };

  return (
    <div
      onTouchStart={handleTouchStart}
      onTouchEnd={handleTouchEnd}
      className="h-full w-full min-h-0 flex flex-col overflow-hidden"
    >
      {/* Mobile Pocket Grimoire Physical Paper Page-Divider Tabs (< md only) */}
      <div
        role="tablist"
        aria-label={t(chapter.titleKey)}
        className={`flex md:hidden mobile-folio-strip items-end gap-1 shrink-0 z-30 ${
          mobilePage === 'left' ? 'pl-[6px] pr-[12px]' : 'pl-[12px] pr-[6px]'
        }`}
      >
        <button
          type="button"
          role="tab"
          aria-selected={mobilePage === 'left'}
          onClick={() => flipMobilePage('left')}
          className={`mobile-folio-tab flex-1 min-w-0 px-2.5 py-1.5 text-left font-pixel text-xs font-bold cursor-pointer flex items-center justify-between gap-1.5 ${
            mobilePage === 'left' ? 'mobile-folio-tab-active' : ''
          }`}
          style={{ '--folio-accent': 'var(--ws-brass)' } as React.CSSProperties}
        >
          <span className="truncate flex items-center gap-1.5 min-w-0">
            <span
              className="font-mono text-[11px] font-bold px-1.5 py-0.5 border shrink-0 tabular-nums"
              style={{
                backgroundColor: mobilePage === 'left' ? 'var(--ws-brass)' : 'var(--ws-paper-alt)',
                color: mobilePage === 'left' ? 'var(--ws-text-on-brass)' : 'var(--ws-ink-muted)',
                borderColor: mobilePage === 'left' ? 'var(--ws-border)' : 'var(--ws-border-soft)',
              }}
            >
              01
            </span>
            <span className="truncate">{resolvedLeftLabel}</span>
          </span>
        </button>

        <button
          type="button"
          role="tab"
          aria-selected={mobilePage === 'right'}
          onClick={() => flipMobilePage('right')}
          className={`mobile-folio-tab flex-1 min-w-0 px-2.5 py-1.5 text-left font-pixel text-xs font-bold cursor-pointer flex items-center justify-between gap-1.5 ${
            mobilePage === 'right' ? 'mobile-folio-tab-active' : ''
          }`}
          style={{ '--folio-accent': 'var(--ws-soul)' } as React.CSSProperties}
        >
          <span className="truncate flex items-center gap-1.5 min-w-0">
            <span
              className="font-mono text-[11px] font-bold px-1.5 py-0.5 border shrink-0 tabular-nums"
              style={{
                backgroundColor: mobilePage === 'right' ? 'var(--ws-soul)' : 'var(--ws-paper-alt)',
                color: mobilePage === 'right' ? 'var(--ws-text-on-soul)' : 'var(--ws-ink-muted)',
                borderColor: mobilePage === 'right' ? 'var(--ws-border)' : 'var(--ws-border-soft)',
              }}
            >
              02
            </span>
            <span className="truncate">{resolvedRightLabel}</span>
          </span>
        </button>
      </div>

      {/* Desktop Two-Page Spread / Mobile Folded Single Page with Stitched Spine + Fore-Edge */}
      <div className="flex-1 min-h-0 flex md:grid md:grid-cols-2 relative book-stage-3d overflow-hidden">
        {/* Mobile Left Outer Edge: Fore-Edge Stack on Page 1, Bound Spine on Page 2 */}
        {mobilePage === 'left' ? <MobileForeEdge side="left" /> : <MobileSpineGutter side="left" />}

        {/* LEFT PAGE (Page 1) */}
        <section
          className={`page-left relative flex-col flex-1 min-w-0 min-h-0 h-full overflow-hidden ${
            mobilePage === 'left' ? 'flex' : 'hidden md:flex'
          }`}
        >
          <PixelPageCorner corner="tl" size={14} className="absolute top-1.5 left-1.5 z-10 pointer-events-none opacity-70" />
          <PixelPageCorner corner="bl" size={14} className="absolute bottom-1.5 left-1.5 z-10 pointer-events-none opacity-70" />

          {(leftTitle || leftSubtitle || leftHeaderAction) && (
            <header className="shrink-0 px-4 sm:px-6 pt-3.5 pb-2.5 journal-divider flex items-end justify-between gap-2">
              <div className="min-w-0">
                {leftTitle && (
                  <h2 className="font-pixel text-lg sm:text-xl font-bold truncate leading-tight">
                    {leftTitle}
                  </h2>
                )}
                {leftSubtitle && (
                  <p className="text-xs sm:text-sm truncate mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                    {leftSubtitle}
                  </p>
                )}
              </div>
              {leftHeaderAction && <div className="shrink-0">{leftHeaderAction}</div>}
            </header>
          )}

          <div className="flex-1 min-h-0 overflow-y-auto book-scroll p-3.5 sm:p-5 pb-12">
            {leftContent}
          </div>

          {/* Mobile Dog-Ear Curl Corner: Flip forward to Page 2 */}
          <button
            type="button"
            onClick={() => flipMobilePage('right')}
            className="flex md:hidden curl-corner-right absolute bottom-0 right-0 items-start justify-start pl-2 pt-2 cursor-pointer z-20"
            title={`${t('book.next_page')}: ${resolvedRightLabel}`}
            aria-label={`${t('book.next_page')}: ${resolvedRightLabel}`}
          >
            <PixelArrowIcon direction="right" size={13} />
          </button>

          {prevChapter && (
            <button
              type="button"
              onClick={() => navigate(prevChapter.path)}
              className="hidden md:flex curl-corner-left absolute bottom-0 left-0 items-start justify-end pr-1.5 pt-1.5 cursor-pointer z-20"
              title={`${t('book.prev_page')}: ${t(prevChapter.titleKey)}`}
              aria-label={t('book.prev_page')}
            >
              <PixelArrowIcon direction="left" size={12} />
            </button>
          )}
        </section>

        {/* RIGHT PAGE (Page 2) */}
        <section
          className={`page-right relative flex-col flex-1 min-w-0 min-h-0 h-full overflow-hidden md:border-l-0 ${
            mobilePage === 'right' ? 'flex' : 'hidden md:flex'
          }`}
        >
          <PixelPageCorner corner="tr" size={14} className="absolute top-1.5 right-1.5 z-10 pointer-events-none opacity-70" />
          <PixelPageCorner corner="br" size={14} className="absolute bottom-1.5 right-1.5 z-10 pointer-events-none opacity-70" />

          {(rightTitle || rightSubtitle || rightHeaderAction) && (
            <header className="shrink-0 px-4 sm:px-6 pt-3.5 pb-2.5 journal-divider flex items-end justify-between gap-2">
              <div className="min-w-0">
                {rightTitle && (
                  <h2 className="font-pixel text-lg sm:text-xl font-bold truncate leading-tight">
                    {rightTitle}
                  </h2>
                )}
                {rightSubtitle && (
                  <p className="text-xs sm:text-sm truncate mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                    {rightSubtitle}
                  </p>
                )}
              </div>
              {rightHeaderAction && <div className="shrink-0">{rightHeaderAction}</div>}
            </header>
          )}

          <div className="flex-1 min-h-0 overflow-y-auto book-scroll p-3.5 sm:p-5 pb-12">
            {rightContent}
          </div>

          {/* Mobile Dog-Ear Curl Corner: Flip back to Page 1 */}
          <button
            type="button"
            onClick={() => flipMobilePage('left')}
            className="flex md:hidden curl-corner-left absolute bottom-0 left-0 items-start justify-end pr-2 pt-2 cursor-pointer z-20"
            title={`${t('book.prev_page')}: ${resolvedLeftLabel}`}
            aria-label={`${t('book.prev_page')}: ${resolvedLeftLabel}`}
          >
            <PixelArrowIcon direction="left" size={13} />
          </button>

          {nextChapter && (
            <button
              type="button"
              onClick={() => navigate(nextChapter.path)}
              className="hidden md:flex curl-corner-right absolute bottom-0 right-0 items-start justify-start pl-1.5 pt-1.5 cursor-pointer z-20"
              title={`${t('book.next_page')}: ${t(nextChapter.titleKey)}`}
              aria-label={t('book.next_page')}
            >
              <PixelArrowIcon direction="right" size={12} />
            </button>
          )}
        </section>

        {/* Mobile Right Outer Edge: Bound Spine on Page 1, Fore-Edge Stack on Page 2 */}
        {mobilePage === 'left' ? <MobileSpineGutter side="right" /> : <MobileForeEdge side="right" />}

        {/* Mobile Non-Blocking 3D Page-Flip Leaf Overlay */}
        {mobileFlip && (
          <div
            key={mobileFlip.key}
            aria-hidden="true"
            className={`md:hidden mobile-flip-leaf ${
              mobileFlip.dir === 'next' ? 'mobile-flip-next' : 'mobile-flip-prev'
            }`}
          >
            <div className="flip-face flip-face-front" />
            <div className="flip-face flip-face-back" />
          </div>
        )}
      </div>
    </div>
  );
};

export default BookSpread;
