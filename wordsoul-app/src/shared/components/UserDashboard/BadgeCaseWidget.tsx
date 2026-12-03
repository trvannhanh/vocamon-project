import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { fetchGyms } from '../../../services/gym';
import type { GymLeaderDto } from '../../../types/GymTypes';
import { GymStatus } from '../../../types/GymTypes';
import { PixelArrowIcon, PixelMedalIcon } from '../pixel-icons/PixelIcons';
import { SoulButton } from '../soul-ui/SoulButton';

export default function BadgeCaseWidget() {
  const { t } = useTranslation('dashboard');
  const [gyms, setGyms] = useState<GymLeaderDto[]>([]);
  const [loading, setLoading] = useState(true);
  const navigate = useNavigate();

  useEffect(() => {
    fetchGyms().then(data => {
      setGyms(data);
    }).catch(err => {
      console.error(err);
    }).finally(() => {
      setLoading(false);
    });
  }, []);

  if (loading) return (
    <div className="ledger-box p-4 mt-6 animate-pulse min-h-[140px]" />
  );

  const defeatedCount = gyms.filter(g => g.status === GymStatus.Defeated).length;

  return (
    <div className="specimen-mount p-5 mt-6 relative overflow-hidden">
      <div className="flex justify-between items-center gap-3 mb-4 pb-2.5 journal-divider">
        <div className="min-w-0">
          <h2 className="font-pixel text-base font-bold truncate" style={{ color: 'var(--ws-brass)' }}>
            {t('badge_case.title')}
          </h2>
          <p className="font-sans text-xs mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('badge_case.earned_count', { count: defeatedCount })}
          </p>
        </div>
        <SoulButton
          type="button"
          variant="amber"
          size="sm"
          onClick={() => navigate('/gym')}
          rightIcon={<PixelArrowIcon size={11} />}
        >
          {t('badge_case.cta')}
        </SoulButton>
      </div>

      <div
        className="grid grid-cols-8 gap-y-3 gap-x-1 sm:gap-2 justify-items-center p-3 sm:p-4 pixel-frame-sunken"
      >
        {Array.from({ length: 16 }, (_, i) => i + 1).map(order => {
          const gym = gyms.find(g => g.gymOrder === order);
          const isDefeated = gym?.status === GymStatus.Defeated;
          return (
            <div
              key={order}
              className={`w-8 h-8 flex items-center justify-center transition-all duration-300 ${
                isDefeated ? 'scale-110' : 'grayscale opacity-35'
              }`}
              title={gym?.badgeName || `Gym ${order}`}
            >
              {gym?.badgeImageUrl ? (
                <img src={gym.badgeImageUrl} alt={gym.badgeName} className="w-full h-full object-contain pixel-art" />
              ) : (
                <PixelMedalIcon
                  size={22}
                  style={{ color: isDefeated ? 'var(--ws-amber)' : 'var(--ws-ink-muted)' }}
                />
              )}
            </div>
          );
        })}
      </div>
    </div>
  );
}
