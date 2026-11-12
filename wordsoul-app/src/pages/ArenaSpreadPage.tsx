import React, { useEffect, useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { PixelSwordIcon, PixelTrophyIcon } from '../shared/components/pixel-icons/PixelIcons';
import { BOOK_CHAPTERS, BookSpread } from '../shared/components/book-shell';
import GymMap from '../features/gymLeader/GymMap';
import PvpLobby from '../features/battle/PvpLobby';
import Community from '../features/community/Community';

export interface ArenaSpreadPageProps {
  initialRightPane?: 'pvp' | 'community';
}

const ArenaSpreadPage: React.FC<ArenaSpreadPageProps> = ({ initialRightPane }) => {
  const { t } = useTranslation('common');
  const location = useLocation();
  const navigate = useNavigate();

  const resolvePaneFromPath = (): 'pvp' | 'community' => {
    if (initialRightPane) return initialRightPane;
    return location.pathname.toLowerCase().startsWith('/community') ? 'community' : 'pvp';
  };

  const [rightPane, setRightPane] = useState<'pvp' | 'community'>(resolvePaneFromPath);

  useEffect(() => {
    if (location.pathname.toLowerCase().startsWith('/community')) {
      setRightPane('community');
    } else if (location.pathname.toLowerCase().startsWith('/pvp')) {
      setRightPane('pvp');
    }
  }, [location.pathname]);

  const switchRightPane = (pane: 'pvp' | 'community') => {
    setRightPane(pane);
    if (pane === 'community' && location.pathname.toLowerCase() !== '/community') {
      navigate('/community');
    } else if (pane === 'pvp' && location.pathname.toLowerCase() === '/community') {
      navigate('/pvp');
    }
  };

  return (
    <BookSpread
      chapter={BOOK_CHAPTERS[4]}
      leftTitle={t('book.arena_spread.left_title')}
      leftSubtitle={t('book.arena_spread.left_subtitle')}
      rightTitle={rightPane === 'pvp' ? t('book.arena_spread.pvp_title') : t('book.arena_spread.community_title')}
      rightSubtitle={
        rightPane === 'pvp'
          ? t('book.arena_spread.pvp_subtitle')
          : t('book.arena_spread.community_subtitle')
      }
      mobileLeftTabLabel={t('book.arena_spread.mobile_left')}
      mobileRightTabLabel={rightPane === 'pvp' ? t('book.arena_spread.pvp_title') : t('book.arena_spread.community_tab')}
      rightHeaderAction={
        <div
          className="inline-flex border p-0.5 gap-0.5"
          style={{
            backgroundColor: 'var(--ws-paper-back)',
            borderColor: 'var(--ws-border)',
          }}
        >
          <button
            type="button"
            onClick={() => switchRightPane('pvp')}
            className="inline-flex items-center gap-1.5 px-3 py-1 font-pixel text-xs sm:text-sm cursor-pointer transition-colors"
            style={
              rightPane === 'pvp'
                ? { backgroundColor: 'var(--ws-amber)', color: '#14171f', fontWeight: 700 }
                : { backgroundColor: 'transparent', color: 'var(--ws-ink-muted)' }
            }
          >
            <PixelSwordIcon size={13} />
            <span>{t('book.arena_spread.pvp_title')}</span>
          </button>
          <button
            type="button"
            onClick={() => switchRightPane('community')}
            className="inline-flex items-center gap-1.5 px-3 py-1 font-pixel text-xs sm:text-sm cursor-pointer transition-colors"
            style={
              rightPane === 'community'
                ? { backgroundColor: 'var(--ws-amber)', color: '#14171f', fontWeight: 700 }
                : { backgroundColor: 'transparent', color: 'var(--ws-ink-muted)' }
            }
          >
            <PixelTrophyIcon size={13} />
            <span>{t('book.arena_spread.community_tab')}</span>
          </button>
        </div>
      }
      leftContent={<GymMap />}
      rightContent={rightPane === 'pvp' ? <PvpLobby /> : <Community embedded />}
    />
  );
};

export default ArenaSpreadPage;
