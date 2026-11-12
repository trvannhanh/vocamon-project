export type BookChapterTitleKey =
  | 'book.chapters.station.title'
  | 'book.chapters.journal.title'
  | 'book.chapters.atlas.title'
  | 'book.chapters.vocadex.title'
  | 'book.chapters.arena.title';

export type BookChapterShortKey =
  | 'book.chapters.station.short'
  | 'book.chapters.journal.short'
  | 'book.chapters.atlas.short'
  | 'book.chapters.vocadex.short'
  | 'book.chapters.arena.short';

export interface BookChapterDef {
  index: 1 | 2 | 3 | 4 | 5;
  id: 'station' | 'journal' | 'atlas' | 'vocadex' | 'arena';
  path: string;
  titleKey: BookChapterTitleKey;
  shortKey: BookChapterShortKey;
  folioLeft: string;
  folioRight: string;
}

export const BOOK_CHAPTERS: BookChapterDef[] = [
  {
    index: 1,
    id: 'station',
    path: '/home',
    titleKey: 'book.chapters.station.title',
    shortKey: 'book.chapters.station.short',
    folioLeft: '01',
    folioRight: '02',
  },
  {
    index: 2,
    id: 'journal',
    path: '/journal',
    titleKey: 'book.chapters.journal.title',
    shortKey: 'book.chapters.journal.short',
    folioLeft: '03',
    folioRight: '04',
  },
  {
    index: 3,
    id: 'atlas',
    path: '/vocabularySet',
    titleKey: 'book.chapters.atlas.title',
    shortKey: 'book.chapters.atlas.short',
    folioLeft: '05',
    folioRight: '06',
  },
  {
    index: 4,
    id: 'vocadex',
    path: '/pets',
    titleKey: 'book.chapters.vocadex.title',
    shortKey: 'book.chapters.vocadex.short',
    folioLeft: '07',
    folioRight: '08',
  },
  {
    index: 5,
    id: 'arena',
    path: '/gym',
    titleKey: 'book.chapters.arena.title',
    shortKey: 'book.chapters.arena.short',
    folioLeft: '09',
    folioRight: '10',
  },
];

export interface ResolvedBookRoute {
  chapter: BookChapterDef;
  isAppendix: boolean;
  backPath: string;
}

export function resolveBookRoute(pathname: string): ResolvedBookRoute {
  const path = pathname.toLowerCase();

  // Chapter I & appendices
  if (path === '/home') {
    return { chapter: BOOK_CHAPTERS[0], isAppendix: false, backPath: '/home' };
  }
  if (path.startsWith('/profile') || path.startsWith('/design-system')) {
    return { chapter: BOOK_CHAPTERS[0], isAppendix: true, backPath: '/home' };
  }

  // Chapter II & appendices
  if (path === '/journal') {
    return { chapter: BOOK_CHAPTERS[1], isAppendix: false, backPath: '/journal' };
  }
  if (path === '/pronunciation') {
    return { chapter: BOOK_CHAPTERS[1], isAppendix: true, backPath: '/journal' };
  }

  // Chapter III & appendices
  if (path === '/vocabularyset') {
    return { chapter: BOOK_CHAPTERS[2], isAppendix: false, backPath: '/vocabularySet' };
  }
  if (path.startsWith('/vocabularyset/') || path.startsWith('/vocabulary-sets/')) {
    return { chapter: BOOK_CHAPTERS[2], isAppendix: true, backPath: '/vocabularySet' };
  }

  // Chapter IV (both /pets and /pets/:id render inside the Master-Detail Vocadex spread)
  if (path === '/pets' || path.startsWith('/pets/')) {
    return { chapter: BOOK_CHAPTERS[3], isAppendix: false, backPath: '/pets' };
  }

  // Chapter V (/gym, /pvp, /community) & appendices
  if (path === '/gym' || path === '/pvp' || path === '/community') {
    return { chapter: BOOK_CHAPTERS[4], isAppendix: false, backPath: '/gym' };
  }
  if (path.startsWith('/gym/') || path.startsWith('/pvp/')) {
    return { chapter: BOOK_CHAPTERS[4], isAppendix: true, backPath: '/gym' };
  }

  return { chapter: BOOK_CHAPTERS[0], isAppendix: false, backPath: '/home' };
}
