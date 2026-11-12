import React, { useEffect, useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { Swords, Trophy } from 'lucide-react';
import { BOOK_CHAPTERS, BookSpread } from '../shared/components/book-shell';
import GymMap from '../features/gymLeader/GymMap';
import PvpLobby from '../features/battle/PvpLobby';
import Community from '../features/community/Community';

export interface ArenaSpreadPageProps {
  initialRightPane?: 'pvp' | 'community';
}

const ArenaSpreadPage: React.FC<ArenaSpreadPageProps> = ({ initialRightPane }) => {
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
      leftTitle="Đấu trường Gym & Huy hiệu"
      leftSubtitle="16 Gym Leader và điều kiện mở khóa"
      rightTitle={rightPane === 'pvp' ? 'Sảnh PvP' : 'Bảng xếp hạng'}
      rightSubtitle={
        rightPane === 'pvp'
          ? 'Ghép trận trực tuyến, phòng đấu và lịch sử'
          : 'Thứ hạng kinh nghiệm XP và điểm đấu trường AP'
      }
      mobileLeftTabLabel="Gym Map"
      mobileRightTabLabel={rightPane === 'pvp' ? 'Sảnh PvP' : 'Xếp hạng'}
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
            <Swords className="w-3.5 h-3.5" />
            <span>Sảnh PvP</span>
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
            <Trophy className="w-3.5 h-3.5" />
            <span>Xếp hạng</span>
          </button>
        </div>
      }
      leftContent={<GymMap />}
      rightContent={rightPane === 'pvp' ? <PvpLobby /> : <Community embedded />}
    />
  );
};

export default ArenaSpreadPage;
