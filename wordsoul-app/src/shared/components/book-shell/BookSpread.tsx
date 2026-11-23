import React, { useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { PixelArrowIcon, PixelPageCorner } from '../pixel-icons/PixelIcons';
import { BOOK_CHAPTERS, type BookChapterDef } from './bookChapters';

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
  const touchStartRef = useRef<{ x: number; y: number } | null>(null);

  const prevChapter = BOOK_CHAPTERS.find((c) => c.index === chapter.index - 1);
  const nextChapter = BOOK_CHAPTERS.find((c) => c.index === chapter.index + 1);

  // Touch Swipe Gesture: Swipe horizontally to flip between Folio A and B
  const handleTouchStart = (e: React.TouchEvent) => {
    const touch = e.touches[0];
    touchStartRef.current = { x: touch.clientX, y: touch.clientY };
  };

  const handleTouchEnd = (e: React.TouchEvent) => {
    if (!touchStartRef.current) return;
    const touch = e.changedTouches[0];
    const dx = touch.clientX - touchStartRef.current.x;
    const dy = touch.clientY - touchStartRef.current.y;
    touchStartRef.current = null;

    if (Math.abs(dx) > 42 && Math.abs(dx) > Math.abs(dy) * 1.4) {
      if (dx < 0 && mobilePage === 'left') {
        setMobilePage('right');
      } else if (dx > 0 && mobilePage === 'right') {
        setMobilePage('left');
      }
    }
  };

  return (
    <div
      onTouchStart={handleTouchStart}
      onTouchEnd={handleTouchEnd}
      className="h-full w-full min-h-0 flex flex-col overflow-hidden"
    >
      {/* Mobile Pocket Grimoire Folio Ribbon Selector (< md only) */}
      <div
        className="flex md:hidden items-center justify-between px-2 py-1.5 border-b shrink-0 z-30"
        style={{
          backgroundColor: 'var(--ws-paper-back)',
          borderColor: 'var(--ws-border)',
          boxShadow: '0 2px 4px rgba(0,0,0,0.06)',
        }}
      >
        <div className="flex-1 grid grid-cols-2 gap-1.5">
          <button
            type="button"
            onClick={() => setMobilePage('left')}
            className={`py-1.5 px-2 text-left font-pixel text-xs font-bold border cursor-pointer flex items-center justify-between transition-all ${
              mobilePage === 'left'
                ? 'shadow-[2px_2px_0_0_var(--ws-shadow)] font-bold'
                : 'opacity-70'
            }`}
            style={{
              backgroundColor: mobilePage === 'left' ? 'var(--ws-paper)' : 'transparent',
              borderColor: mobilePage === 'left' ? 'var(--ws-border)' : 'transparent',
              color: mobilePage === 'left' ? 'var(--ws-ink)' : 'var(--ws-ink-muted)',
            }}
          >
            <span className="truncate flex items-center gap-1.5">
              <span
                className="font-bitmap text-[9px] px-1 py-0.2 border shrink-0"
                style={{
                  backgroundColor: mobilePage === 'left' ? 'var(--ws-brass)' : 'transparent',
                  color: mobilePage === 'left' ? '#ffffff' : 'var(--ws-ink-muted)',
                  borderColor: 'var(--ws-border-soft)',
                }}
              >
                A
              </span>
              <span className="truncate">
                {mobileLeftTabLabel ?? (typeof leftTitle === 'string' ? leftTitle : t('book.left_page'))}
              </span>
            </span>
            {mobilePage === 'left' && (
              <span className="w-1.5 h-1.5 shrink-0 ml-1 border border-black/40 bg-[var(--ws-amber)]" />
            )}
          </button>

          <button
            type="button"
            onClick={() => setMobilePage('right')}
            className={`py-1.5 px-2 text-left font-pixel text-xs font-bold border cursor-pointer flex items-center justify-between transition-all ${
              mobilePage === 'right'
                ? 'shadow-[2px_2px_0_0_var(--ws-shadow)] font-bold'
                : 'opacity-70'
            }`}
            style={{
              backgroundColor: mobilePage === 'right' ? 'var(--ws-paper)' : 'transparent',
              borderColor: mobilePage === 'right' ? 'var(--ws-border)' : 'transparent',
              color: mobilePage === 'right' ? 'var(--ws-ink)' : 'var(--ws-ink-muted)',
            }}
          >
            <span className="truncate flex items-center gap-1.5">
              <span
                className="font-bitmap text-[9px] px-1 py-0.2 border shrink-0"
                style={{
                  backgroundColor: mobilePage === 'right' ? 'var(--ws-soul)' : 'transparent',
                  color: mobilePage === 'right' ? '#ffffff' : 'var(--ws-ink-muted)',
                  borderColor: 'var(--ws-border-soft)',
                }}
              >
                B
              </span>
              <span className="truncate">
                {mobileRightTabLabel ?? (typeof rightTitle === 'string' ? rightTitle : t('book.right_page'))}
              </span>
            </span>
            {mobilePage === 'right' && (
              <span className="w-1.5 h-1.5 shrink-0 ml-1 border border-black/40 bg-[var(--ws-soul)]" />
            )}
          </button>
        </div>
      </div>

      {/* Desktop Two-Page Spread / Mobile Single Active Page */}
      <div className="flex-1 min-h-0 grid grid-cols-1 md:grid-cols-2">
        {/* LEFT PAGE */}
        <section
          className={`page-left relative flex-col min-h-0 h-full overflow-hidden ${
            mobilePage === 'left' ? 'flex' : 'hidden md:flex'
          }`}
        >
          <PixelPageCorner corner="tl" size={14} className="absolute top-1.5 left-1.5 z-10 pointer-events-none opacity-70" />
          <PixelPageCorner corner="bl" size={14} className="absolute bottom-1.5 left-1.5 z-10 pointer-events-none opacity-70" />

          {(leftTitle || leftSubtitle || leftHeaderAction) && (
            <header className="shrink-0 px-4 sm:px-6 pt-3.5 pb-2.5 journal-divider flex items-end justify-between gap-2">
              <div className="min-w-0">
                <div
                  className="inline-flex items-center gap-1.5 font-bitmap text-[10px] uppercase tracking-widest mb-1 px-1.5 py-0.5 border"
                  style={{
                    color: 'var(--ws-brass)',
                    borderColor: 'var(--ws-border-soft)',
                    backgroundColor: 'var(--ws-paper-alt)',
                  }}
                >
                  <span>FOLIO {chapter.index} · A</span>
                </div>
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

          <div className="flex-1 min-h-0 overflow-y-auto book-scroll p-4 sm:p-5 pb-10">
            {leftContent}
          </div>

          {/* Mobile Curl Corner: Flip to Folio B */}
          <button
            type="button"
            onClick={() => setMobilePage('right')}
            className="flex md:hidden curl-corner-right absolute bottom-0 right-0 items-start justify-start pl-1.5 pt-1.5 cursor-pointer z-20"
            title={`${t('book.next_page')}: Folio B`}
            aria-label={`${t('book.next_page')}: Folio B`}
          >
            <PixelArrowIcon direction="right" size={12} />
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

        {/* RIGHT PAGE */}
        <section
          className={`page-right relative flex-col min-h-0 h-full overflow-hidden md:border-l-0 ${
            mobilePage === 'right' ? 'flex' : 'hidden md:flex'
          }`}
        >
          <PixelPageCorner corner="tr" size={14} className="absolute top-1.5 right-1.5 z-10 pointer-events-none opacity-70" />
          <PixelPageCorner corner="br" size={14} className="absolute bottom-1.5 right-1.5 z-10 pointer-events-none opacity-70" />

          {(rightTitle || rightSubtitle || rightHeaderAction) && (
            <header className="shrink-0 px-4 sm:px-6 pt-3.5 pb-2.5 journal-divider flex items-end justify-between gap-2">
              <div className="min-w-0">
                <div
                  className="inline-flex items-center gap-1.5 font-bitmap text-[10px] uppercase tracking-widest mb-1 px-1.5 py-0.5 border"
                  style={{
                    color: 'var(--ws-soul)',
                    borderColor: 'var(--ws-border-soft)',
                    backgroundColor: 'var(--ws-paper-alt)',
                  }}
                >
                  <span>FOLIO {chapter.index} · B</span>
                </div>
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

          <div className="flex-1 min-h-0 overflow-y-auto book-scroll p-4 sm:p-5 pb-10">
            {rightContent}
          </div>

          {/* Mobile Curl Corner: Flip back to Folio A */}
          <button
            type="button"
            onClick={() => setMobilePage('left')}
            className="flex md:hidden curl-corner-left absolute bottom-0 left-0 items-start justify-end pr-1.5 pt-1.5 cursor-pointer z-20"
            title={`${t('book.prev_page')}: Folio A`}
            aria-label={`${t('book.prev_page')}: Folio A`}
          >
            <PixelArrowIcon direction="left" size={12} />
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
      </div>
    </div>
  );
};

export default BookSpread;
