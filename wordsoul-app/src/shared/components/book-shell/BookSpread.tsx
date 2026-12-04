import React, { useCallback, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { PixelArrowIcon, PixelPageCorner } from '../pixel-icons/PixelIcons';
import { BOOK_CHAPTERS, type BookChapterDef } from './bookChapters';
import { MobileForeEdgeHorizontal, MobileHorizontalSpine } from './MobilePocketEdges';
import { soundEngine } from '../../audio/soundEngine';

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
  dir: 'down' | 'up';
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
  const flipTimerRef = useRef<number | null>(null);

  const prevChapter = BOOK_CHAPTERS.find((c) => c.index === chapter.index - 1);
  const nextChapter = BOOK_CHAPTERS.find((c) => c.index === chapter.index + 1);

  const resolvedLeftLabel =
    mobileLeftTabLabel ?? (typeof leftTitle === 'string' ? leftTitle : t('book.left_page'));
  const resolvedRightLabel =
    mobileRightTabLabel ?? (typeof rightTitle === 'string' ? rightTitle : t('book.right_page'));

  // Always start on Top Page (01) when switching chapters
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
      // Moving Top (01) -> Bottom (02) flips the top leaf down across the horizontal spine;
      // Moving Bottom (02) -> Top (01) flips the bottom leaf up across the horizontal spine.
      const dir: 'down' | 'up' = targetPage === 'right' ? 'down' : 'up';
      const key = Date.now();
      setMobilePage(targetPage);
      setMobileFlip({ key, dir });
      soundEngine.playSfx('sfx_book_page_flip');

      if (flipTimerRef.current !== null) {
        window.clearTimeout(flipTimerRef.current);
      }
      flipTimerRef.current = window.setTimeout(() => {
        setMobileFlip((cur) => (cur?.key === key ? null : cur));
      }, 310);
    },
    [mobilePage],
  );

  return (
    <div className="h-full w-full min-h-0 flex flex-col overflow-hidden">
      {/* Desktop Two-Page Spread / Mobile Vertical Folded Pocket Grimoire (Top 01 ⇄ Horizontal Spine ⇄ Bottom 02) */}
      <div className="flex-1 min-h-0 flex flex-col md:grid md:grid-cols-2 relative book-stage-3d overflow-hidden">
        {/* Mobile Top Edge: Stacked Paper Fore-Edge when viewing Page 01, or Folded Page 01 Lip when viewing Page 02 */}
        {mobilePage === 'left' ? (
          <MobileForeEdgeHorizontal position="top" />
        ) : (
          <>
            <button
              type="button"
              onClick={() => flipMobilePage('left')}
              className="flex md:hidden mobile-folded-lip mobile-folded-lip-top shrink-0 items-center justify-between gap-2 pl-3 pr-9 py-2 text-left cursor-pointer"
              style={{ '--lip-accent': 'var(--ws-brass)' } as React.CSSProperties}
              aria-label={`${t('book.prev_page')}: ${resolvedLeftLabel}`}
              title={`${t('book.prev_page')}: ${resolvedLeftLabel}`}
            >
              <span className="flex items-center gap-2 min-w-0">
                <span
                  className="font-pixel text-xs font-bold px-1.5 py-0.5 border shrink-0 tabular-nums"
                  style={{
                    backgroundColor: 'var(--ws-brass)',
                    color: 'var(--ws-text-on-brass)',
                    borderColor: 'var(--ws-border)',
                  }}
                >
                  1/2
                </span>
                <span className="font-pixel text-xs font-bold truncate">{resolvedLeftLabel}</span>
              </span>

              <span
                className="inline-flex items-center gap-1 text-[11px] font-pixel font-semibold shrink-0"
                style={{ color: 'var(--ws-ink-muted)' }}
              >
                <PixelArrowIcon direction="down" size={12} style={{ color: 'var(--ws-brass)' }} />
              </span>

              <span
                aria-hidden="true"
                className="mobile-lip-dogear-up absolute top-0 right-0 pointer-events-none"
              />
            </button>
            <MobileHorizontalSpine />
          </>
        )}

        {/* LEFT / TOP PAGE (Page 01) */}
        <section
          className={`page-left relative flex-col flex-1 min-w-0 min-h-0 overflow-hidden ${
            mobilePage === 'left' ? 'flex' : 'hidden md:flex'
          }`}
        >
          <PixelPageCorner corner="tl" size={14} className="absolute top-1.5 left-1.5 z-10 pointer-events-none opacity-70" />
          <PixelPageCorner corner="tr" size={14} className="md:hidden absolute top-1.5 right-1.5 z-10 pointer-events-none opacity-70" />
          <PixelPageCorner corner="bl" size={14} className="hidden md:block absolute bottom-1.5 left-1.5 z-10 pointer-events-none opacity-70" />

          {(leftTitle || leftSubtitle || leftHeaderAction) && (
            <header className="shrink-0 px-4 sm:px-6 pt-3 pb-2.5 journal-divider flex items-end justify-between gap-2">
              <div className="min-w-0">
                <div className="flex items-center gap-1.5">
                  <span
                    className="md:hidden font-pixel text-[11px] font-bold px-1.5 py-0.5 border shrink-0 tabular-nums"
                    style={{
                      backgroundColor: 'var(--ws-brass)',
                      color: 'var(--ws-text-on-brass)',
                      borderColor: 'var(--ws-border)',
                    }}
                  >
                    1/2
                  </span>
                  {leftTitle && (
                    <h2 className="font-pixel text-lg sm:text-xl font-bold truncate leading-tight">
                      {leftTitle}
                    </h2>
                  )}
                </div>
                {leftSubtitle && (
                  <p className="text-xs sm:text-sm truncate mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                    {leftSubtitle}
                  </p>
                )}
              </div>
              {leftHeaderAction && <div className="shrink-0">{leftHeaderAction}</div>}
            </header>
          )}

          <div className="flex-1 min-h-0 overflow-y-auto book-scroll p-3.5 sm:p-5 pb-6 md:pb-10">
            {leftContent}
          </div>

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

        {/* RIGHT / BOTTOM PAGE (Page 02) */}
        <section
          className={`page-right relative flex-col flex-1 min-w-0 min-h-0 overflow-hidden md:border-l-0 ${
            mobilePage === 'right' ? 'flex' : 'hidden md:flex'
          }`}
        >
          <PixelPageCorner corner="tr" size={14} className="hidden md:block absolute top-1.5 right-1.5 z-10 pointer-events-none opacity-70" />
          <PixelPageCorner corner="bl" size={14} className="md:hidden absolute bottom-1.5 left-1.5 z-10 pointer-events-none opacity-70" />
          <PixelPageCorner corner="br" size={14} className="absolute bottom-1.5 right-1.5 z-10 pointer-events-none opacity-70" />

          {(rightTitle || rightSubtitle || rightHeaderAction) && (
            <header className="shrink-0 px-4 sm:px-6 pt-3 pb-2.5 journal-divider flex items-end justify-between gap-2">
              <div className="min-w-0">
                <div className="flex items-center gap-1.5">
                  <span
                    className="md:hidden font-pixel text-[11px] font-bold px-1.5 py-0.5 border shrink-0 tabular-nums"
                    style={{
                      backgroundColor: 'var(--ws-soul)',
                      color: 'var(--ws-text-on-soul)',
                      borderColor: 'var(--ws-border)',
                    }}
                  >
                    2/2
                  </span>
                  {rightTitle && (
                    <h2 className="font-pixel text-lg sm:text-xl font-bold truncate leading-tight">
                      {rightTitle}
                    </h2>
                  )}
                </div>
                {rightSubtitle && (
                  <p className="text-xs sm:text-sm truncate mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                    {rightSubtitle}
                  </p>
                )}
              </div>
              {rightHeaderAction && <div className="shrink-0">{rightHeaderAction}</div>}
            </header>
          )}

          <div className="flex-1 min-h-0 overflow-y-auto book-scroll p-3.5 sm:p-5 pb-6 md:pb-10">
            {rightContent}
          </div>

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

        {/* Mobile Bottom Edge: Horizontal Spine + Folded Page 02 Lip when viewing Page 01, or Stacked Paper Fore-Edge when viewing Page 02 */}
        {mobilePage === 'left' ? (
          <>
            <MobileHorizontalSpine />
            <button
              type="button"
              onClick={() => flipMobilePage('right')}
              className="flex md:hidden mobile-folded-lip mobile-folded-lip-bottom shrink-0 items-center justify-between gap-2 pl-3 pr-9 py-2 text-left cursor-pointer"
              style={{ '--lip-accent': 'var(--ws-soul)' } as React.CSSProperties}
              aria-label={`${t('book.next_page')}: ${resolvedRightLabel}`}
              title={`${t('book.next_page')}: ${resolvedRightLabel}`}
            >
              <span className="flex items-center gap-2 min-w-0">
                <span
                  className="font-pixel text-xs font-bold px-1.5 py-0.5 border shrink-0 tabular-nums"
                  style={{
                    backgroundColor: 'var(--ws-soul)',
                    color: 'var(--ws-text-on-soul)',
                    borderColor: 'var(--ws-border)',
                  }}
                >
                  2/2
                </span>
                <span className="font-pixel text-xs font-bold truncate">{resolvedRightLabel}</span>
              </span>

              <span
                className="inline-flex items-center gap-1 text-[11px] font-pixel font-semibold shrink-0"
                style={{ color: 'var(--ws-ink-muted)' }}
              >
                <PixelArrowIcon direction="up" size={12} style={{ color: 'var(--ws-soul)' }} />
              </span>

              <span
                aria-hidden="true"
                className="mobile-lip-dogear-down absolute bottom-0 right-0 pointer-events-none"
              />
            </button>
          </>
        ) : (
          <MobileForeEdgeHorizontal position="bottom" />
        )}

        {/* Mobile Non-Blocking 3D Vertical Leaf Flip Overlay (rotateX around Horizontal Spine) */}
        {mobileFlip && (
          <div
            key={mobileFlip.key}
            aria-hidden="true"
            className={`md:hidden mobile-flip-leaf-v ${
              mobileFlip.dir === 'down' ? 'mobile-flip-down' : 'mobile-flip-up'
            }`}
          >
            <div className="flip-face flip-face-front" />
            <div className="flip-face flip-face-back-v" />
          </div>
        )}
      </div>
    </div>
  );
};

export default BookSpread;
