import React, { useState } from 'react';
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

  const prevChapter = BOOK_CHAPTERS.find((c) => c.index === chapter.index - 1);
  const nextChapter = BOOK_CHAPTERS.find((c) => c.index === chapter.index + 1);

  return (
    <div className="h-full w-full min-h-0 flex flex-col">
      {/* Mobile Left/Right Page Toggle (< md only) */}
      <div
        className="flex md:hidden items-center gap-1.5 p-1.5 border-b shrink-0"
        style={{
          backgroundColor: 'var(--ws-paper-back)',
          borderColor: 'var(--ws-border)',
        }}
      >
        <button
          type="button"
          onClick={() => setMobilePage('left')}
          className="flex-1 py-2 px-2 font-pixel text-sm font-bold border transition-colors cursor-pointer"
          style={{
            backgroundColor: mobilePage === 'left' ? 'var(--ws-paper)' : 'transparent',
            borderColor: mobilePage === 'left' ? 'var(--ws-border)' : 'transparent',
            color: mobilePage === 'left' ? 'var(--ws-ink)' : 'var(--ws-ink-muted)',
          }}
        >
          {mobileLeftTabLabel ?? (typeof leftTitle === 'string' ? leftTitle : t('book.left_page'))}
        </button>
        <button
          type="button"
          onClick={() => setMobilePage('right')}
          className="flex-1 py-2 px-2 font-pixel text-sm font-bold border transition-colors cursor-pointer"
          style={{
            backgroundColor: mobilePage === 'right' ? 'var(--ws-paper)' : 'transparent',
            borderColor: mobilePage === 'right' ? 'var(--ws-border)' : 'transparent',
            color: mobilePage === 'right' ? 'var(--ws-ink)' : 'var(--ws-ink-muted)',
          }}
        >
          {mobileRightTabLabel ?? (typeof rightTitle === 'string' ? rightTitle : t('book.right_page'))}
        </button>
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
