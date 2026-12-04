import React from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { PixelArrowIcon, PixelPageCorner } from '../pixel-icons/PixelIcons';
import { BOOK_CHAPTERS, type BookChapterDef } from './bookChapters';
import { MobileForeEdgeHorizontal, MobileHorizontalSpine } from './MobilePocketEdges';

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
  /** Optional vertical height balance between top (Page 1) and bottom (Page 2) halves on mobile (< md). */
  mobileSplit?: 'equal' | 'top-compact' | 'bottom-compact';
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
  mobileSplit = 'equal',
}) => {
  const { t } = useTranslation('common');
  const navigate = useNavigate();

  const prevChapter = BOOK_CHAPTERS.find((c) => c.index === chapter.index - 1);
  const nextChapter = BOOK_CHAPTERS.find((c) => c.index === chapter.index + 1);

  const topFlexClass =
    mobileSplit === 'top-compact'
      ? 'flex-[0.45] md:flex-1'
      : mobileSplit === 'bottom-compact'
        ? 'flex-[0.55] md:flex-1'
        : 'flex-1';

  const bottomFlexClass =
    mobileSplit === 'top-compact'
      ? 'flex-[0.55] md:flex-1'
      : mobileSplit === 'bottom-compact'
        ? 'flex-[0.45] md:flex-1'
        : 'flex-1';

  return (
    <div className="h-full w-full min-w-0 min-h-0 flex flex-col overflow-hidden">
      {/* Desktop Horizontal 2-Page Spread / Mobile Vertical 2-Page Spread divided by Horizontal Spine */}
      <div className="flex-1 min-w-0 min-h-0 flex flex-col md:grid md:grid-cols-2 relative book-stage-3d overflow-hidden">
        <MobileForeEdgeHorizontal position="top" />

        {/* TOP PAGE (Mobile) / LEFT PAGE (Desktop) */}
        <section
          className={`page-left relative flex flex-col ${topFlexClass} min-w-0 min-h-0 overflow-hidden`}
        >
          <PixelPageCorner corner="tl" size={14} className="absolute top-1.5 left-1.5 z-10 pointer-events-none opacity-70" />
          <PixelPageCorner corner="tr" size={14} className="md:hidden absolute top-1.5 right-1.5 z-10 pointer-events-none opacity-70" />
          <PixelPageCorner corner="bl" size={14} className="hidden md:block absolute bottom-1.5 left-1.5 z-10 pointer-events-none opacity-70" />

          {(leftTitle || leftSubtitle || leftHeaderAction) && (
            <header className="shrink-0 px-3 md:px-6 py-1.5 md:pt-3.5 md:pb-2.5 journal-divider flex items-center md:items-end justify-between gap-2 min-w-0">
              <div className="min-w-0 flex-1">
                {leftTitle && (
                  <h2 className="font-pixel text-sm sm:text-base md:text-xl font-bold truncate leading-tight">
                    {leftTitle}
                  </h2>
                )}
                {leftSubtitle && (
                  <p className="hidden md:block text-xs sm:text-sm truncate mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                    {leftSubtitle}
                  </p>
                )}
              </div>
              {leftHeaderAction && <div className="shrink-0">{leftHeaderAction}</div>}
            </header>
          )}

          <div className="flex-1 min-w-0 min-h-0 overflow-x-hidden overflow-y-auto book-scroll p-2.5 sm:p-3.5 md:p-5 md:pb-10">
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

        {/* Physical Stitched Horizontal Book Spine dividing Top & Bottom screens on Mobile */}
        <MobileHorizontalSpine />

        {/* BOTTOM PAGE (Mobile) / RIGHT PAGE (Desktop) */}
        <section
          className={`page-right relative flex flex-col ${bottomFlexClass} min-w-0 min-h-0 overflow-hidden md:border-l-0`}
        >
          <PixelPageCorner corner="tr" size={14} className="hidden md:block absolute top-1.5 right-1.5 z-10 pointer-events-none opacity-70" />
          <PixelPageCorner corner="bl" size={14} className="md:hidden absolute bottom-1.5 left-1.5 z-10 pointer-events-none opacity-70" />
          <PixelPageCorner corner="br" size={14} className="absolute bottom-1.5 right-1.5 z-10 pointer-events-none opacity-70" />

          {(rightTitle || rightSubtitle || rightHeaderAction) && (
            <header className="shrink-0 px-3 md:px-6 py-1.5 md:pt-3.5 md:pb-2.5 journal-divider flex items-center md:items-end justify-between gap-2 min-w-0">
              <div className="min-w-0 flex-1">
                {rightTitle && (
                  <h2 className="font-pixel text-sm sm:text-base md:text-xl font-bold truncate leading-tight">
                    {rightTitle}
                  </h2>
                )}
                {rightSubtitle && (
                  <p className="hidden md:block text-xs sm:text-sm truncate mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                    {rightSubtitle}
                  </p>
                )}
              </div>
              {rightHeaderAction && <div className="shrink-0">{rightHeaderAction}</div>}
            </header>
          )}

          <div className="flex-1 min-w-0 min-h-0 overflow-x-hidden overflow-y-auto book-scroll p-2.5 sm:p-3.5 md:p-5 md:pb-10">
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

        <MobileForeEdgeHorizontal position="bottom" />
      </div>
    </div>
  );
};

export default BookSpread;
