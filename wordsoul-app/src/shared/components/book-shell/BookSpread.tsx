import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { ChevronLeft, ChevronRight } from 'lucide-react';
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
          className="flex-1 py-1.5 px-2 font-pixel text-xs font-bold border transition-colors cursor-pointer"
          style={{
            backgroundColor: mobilePage === 'left' ? 'var(--ws-paper)' : 'transparent',
            borderColor: mobilePage === 'left' ? 'var(--ws-border)' : 'transparent',
            color: mobilePage === 'left' ? 'var(--ws-ink)' : 'var(--ws-ink-muted)',
          }}
        >
          {mobileLeftTabLabel ?? (typeof leftTitle === 'string' ? leftTitle : `tr. ${chapter.folioLeft}`)}
        </button>
        <button
          type="button"
          onClick={() => setMobilePage('right')}
          className="flex-1 py-1.5 px-2 font-pixel text-xs font-bold border transition-colors cursor-pointer"
          style={{
            backgroundColor: mobilePage === 'right' ? 'var(--ws-paper)' : 'transparent',
            borderColor: mobilePage === 'right' ? 'var(--ws-border)' : 'transparent',
            color: mobilePage === 'right' ? 'var(--ws-ink)' : 'var(--ws-ink-muted)',
          }}
        >
          {mobileRightTabLabel ?? (typeof rightTitle === 'string' ? rightTitle : `tr. ${chapter.folioRight}`)}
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
          {(leftTitle || leftSubtitle || leftHeaderAction) && (
            <header
              className="shrink-0 px-4 sm:px-5 pt-3.5 pb-2.5 border-b flex items-center justify-between gap-2"
              style={{ borderColor: 'var(--ws-border-soft)' }}
            >
              <div className="min-w-0">
                {leftTitle && (
                  <h2 className="font-pixel text-base sm:text-lg font-bold truncate leading-tight">
                    {leftTitle}
                  </h2>
                )}
                {leftSubtitle && (
                  <p className="text-xs truncate mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                    {leftSubtitle}
                  </p>
                )}
              </div>
              {leftHeaderAction && <div className="shrink-0">{leftHeaderAction}</div>}
            </header>
          )}

          <div className="flex-1 min-h-0 overflow-y-auto book-scroll p-4 sm:p-5">
            {leftContent}
          </div>

          <footer
            className="shrink-0 px-4 py-1.5 border-t flex items-center justify-between text-[11px] font-mono relative"
            style={{
              borderColor: 'var(--ws-border-soft)',
              color: 'var(--ws-ink-muted)',
            }}
          >
            <div className="w-10">
              {prevChapter && (
                <button
                  type="button"
                  onClick={() => navigate(prevChapter.path)}
                  className="hidden md:flex curl-corner-left absolute bottom-0 left-0 items-end justify-start p-1 cursor-pointer"
                  title={`${t('book.prev_page')}: ${t(prevChapter.titleKey)}`}
                  aria-label={t('book.prev_page')}
                >
                  <ChevronLeft className="w-3.5 h-3.5" style={{ color: 'var(--ws-ink)' }} />
                </button>
              )}
            </div>
            <span>
              {t(chapter.shortKey)} · tr. {chapter.folioLeft}
            </span>
            <span className="w-10" />
          </footer>
        </section>

        {/* RIGHT PAGE */}
        <section
          className={`page-right relative flex-col min-h-0 h-full overflow-hidden md:border-l-0 ${
            mobilePage === 'right' ? 'flex' : 'hidden md:flex'
          }`}
        >
          {(rightTitle || rightSubtitle || rightHeaderAction) && (
            <header
              className="shrink-0 px-4 sm:px-5 pt-3.5 pb-2.5 border-b flex items-center justify-between gap-2"
              style={{ borderColor: 'var(--ws-border-soft)' }}
            >
              <div className="min-w-0">
                {rightTitle && (
                  <h2 className="font-pixel text-base sm:text-lg font-bold truncate leading-tight">
                    {rightTitle}
                  </h2>
                )}
                {rightSubtitle && (
                  <p className="text-xs truncate mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                    {rightSubtitle}
                  </p>
                )}
              </div>
              {rightHeaderAction && <div className="shrink-0">{rightHeaderAction}</div>}
            </header>
          )}

          <div className="flex-1 min-h-0 overflow-y-auto book-scroll p-4 sm:p-5">
            {rightContent}
          </div>

          <footer
            className="shrink-0 px-4 py-1.5 border-t flex items-center justify-between text-[11px] font-mono relative"
            style={{
              borderColor: 'var(--ws-border-soft)',
              color: 'var(--ws-ink-muted)',
            }}
          >
            <span className="w-10" />
            <span>
              {t(chapter.titleKey)} · tr. {chapter.folioRight}
            </span>
            <div className="w-10 flex justify-end">
              {nextChapter && (
                <button
                  type="button"
                  onClick={() => navigate(nextChapter.path)}
                  className="hidden md:flex curl-corner-right absolute bottom-0 right-0 items-end justify-end p-1 cursor-pointer"
                  title={`${t('book.next_page')}: ${t(nextChapter.titleKey)}`}
                  aria-label={t('book.next_page')}
                >
                  <ChevronRight className="w-3.5 h-3.5" style={{ color: 'var(--ws-ink)' }} />
                </button>
              )}
            </div>
          </footer>
        </section>
      </div>
    </div>
  );
};

export default BookSpread;
