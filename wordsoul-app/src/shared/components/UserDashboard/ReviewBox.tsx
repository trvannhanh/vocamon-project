import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useAuth } from '../../../hooks/Auth/useAuth';
import { fetchPetDetailById } from '../../../services/pet';
import type { PetDetailDto } from '../../../types/PetDto';
import type { UserProgressDto } from '../../../types/UserDto';
import { SoulButton } from '../soul-ui/SoulButton';
import { SoulCard } from '../soul-ui/SoulCard';
import { SoulBadge } from '../soul-ui/SoulBadge';
import { PixelArrowIcon, PixelBookIcon, PixelFlameIcon } from '../pixel-icons/PixelIcons';

interface ReviewBoxProps {
  progress: UserProgressDto | null;
  loading: boolean;
  onCreateReviewSession: () => void;
}

const ReviewBox: React.FC<ReviewBoxProps> = ({ progress, loading, onCreateReviewSession }) => {
  const { t } = useTranslation(['dashboard', 'common']);
  const { user } = useAuth();
  const [pet, setPet] = useState<PetDetailDto | null>(null);
  const [petLoading, setPetLoading] = useState<boolean>(false);
  const [imgSrc, setImgSrc] = useState<string>('');

  useEffect(() => {
    const loadActivePet = async () => {
      if (user?.petActiveId) {
        setPetLoading(true);
        try {
          const petData = await fetchPetDetailById(user.petActiveId);
          setPet(petData);
          setImgSrc(
            `https://img.pokemondb.net/sprites/black-white/anim/normal/${petData.name.toLowerCase()}.gif`
          );
        } catch (error) {
          console.error('Failed to load active pet for ReviewBox:', error);
        } finally {
          setPetLoading(false);
        }
      } else {
        setPet(null);
      }
    };
    loadActivePet();
  }, [user?.petActiveId]);

  const hasReviewWords = progress && progress.reviewWordCount > 0;

  return (
    <SoulCard
      variant="raised"
      notched
      padding="md"
      className="relative overflow-hidden"
    >
      {/* Header status bar */}
      <div className="flex items-center justify-between gap-3 mb-4 pb-2.5 journal-divider">
        <div className="flex items-center gap-2">
          <span className="w-2.5 h-2.5 bg-[var(--ws-emerald)] animate-pulse" />
          <span className="font-pixel text-xs font-bold text-[var(--ws-brass)] uppercase tracking-wider">
            {t('dashboard:title')}
          </span>
        </div>
        {user?.streakDays && user.streakDays > 0 ? (
          <SoulBadge variant="streak" size="sm">
            {t('dashboard:hero.streak_days', { count: user.streakDays })}
          </SoulBadge>
        ) : (
          <SoulBadge variant="soul" size="sm">
            {t('dashboard:hero.status_ready')}
          </SoulBadge>
        )}
      </div>

      {/* Compact Companion Field Dispatch */}
      {petLoading ? (
        <div className="flex justify-center items-center h-16 mb-4 animate-pulse">
          <span className="font-pixel text-xs text-amber-600 dark:text-amber-300">
            {t('dashboard:hero.pet_loading')}
          </span>
        </div>
      ) : pet ? (
        <div className="flex items-center gap-3 mb-4">
          <div className="w-12 h-12 shrink-0 border-2 border-[var(--ws-border-color)] bg-[var(--ws-bg-inset)] pixel-frame-sunken flex items-center justify-center">
            <img
              src={imgSrc}
              alt={pet.name}
              className="w-10 h-10 object-contain pixel-art sprite-bob"
              style={{ imageRendering: 'pixelated' }}
              onError={() => {
                if (imgSrc !== pet.imageUrl) setImgSrc(pet.imageUrl);
              }}
            />
          </div>

          <div className="flex-1 min-w-0 relative px-3 py-2 border-2 border-[var(--ws-border-color)] bg-[var(--ws-paper-alt)]">
            <div className="flex flex-wrap items-center justify-between gap-1.5">
              <span className="font-pixel text-xs sm:text-sm font-bold text-[var(--ws-brass)] truncate">
                {pet.name.toUpperCase()}
              </span>
              <span className="font-bitmap text-[10px] text-[var(--ws-ink-muted)]">
                LV.{pet.level ?? 1} · {pet.experience ?? 0}/100 EXP
              </span>
            </div>
            <p className="text-xs font-sans text-[var(--ws-text-secondary)] mt-0.5 truncate">
              {t('dashboard:hero.pet_exp')} · {pet.experience ?? 0}%
            </p>
          </div>
        </div>
      ) : (
        <div className="flex flex-col items-center p-3 bg-[var(--ws-bg-elevated)] border border-dashed border-[var(--ws-border-color)] mb-4 text-center">
          <img
            src="https://res.cloudinary.com/dqpkxxzaf/image/upload/v1756453095/boy_c1k3lt.gif"
            alt={t('common:fallbacks.trainer')}
            className="w-12 h-12 object-cover pixel-art mb-1.5"
          />
          <p className="font-sans text-sm text-[var(--ws-text-secondary)] mb-2.5">
            {t('dashboard:hero.pet_empty')}
          </p>
          <Link to="/pets">
            <SoulButton size="sm" variant="soul" rightIcon={<PixelArrowIcon size={12} />}>
              {t('dashboard:hero.pet_select')}
            </SoulButton>
          </Link>
        </div>
      )}

      {/* Review Call To Action */}
      <div className="text-center">
        {hasReviewWords ? (
          <div className="space-y-3">
            <div className="p-2.5 bg-amber-500/10 border border-amber-500/30 text-amber-800 dark:text-amber-200">
              <p className="font-sans text-xs sm:text-sm leading-relaxed">
                <span>
                  {t('dashboard:hero.review_words_count', { count: progress?.reviewWordCount })}
                </span>
                {progress?.nextReviewTime && (
                  <span className="block text-xs text-[var(--ws-text-secondary)] font-mono mt-0.5">
                    ({t('dashboard:hero.review_next_time', { time: new Date(progress.nextReviewTime).toLocaleTimeString() })})
                  </span>
                )}
              </p>
            </div>

            <div className="flex justify-center">
              <SoulButton
                variant="amber"
                size="lg"
                isLoading={loading}
                onClick={onCreateReviewSession}
                leftIcon={<PixelFlameIcon size={16} />}
              >
                {pet ? t('dashboard:hero.review_feed_btn') : t('dashboard:hero.review_btn')}
              </SoulButton>
            </div>
          </div>
        ) : (
          <div className="space-y-3">
            <div className="p-2.5 bg-[var(--ws-bg-inset)] border border-[var(--ws-border-color)] text-[var(--ws-text-primary)]">
              <p className="font-sans text-xs sm:text-sm leading-relaxed">
                {pet ? (
                  <span>
                    {t('dashboard:hero.completed_pet_desc', { name: pet.name })}
                  </span>
                ) : (
                  <span>{t('dashboard:hero.completed_no_pet_desc')}</span>
                )}
              </p>
            </div>

            <div className="flex justify-center">
              <Link to="/vocabularySet">
                <SoulButton
                  variant="soul"
                  size="md"
                  leftIcon={<PixelBookIcon size={15} />}
                >
                  {t('dashboard:hero.learn_new_btn')}
                </SoulButton>
              </Link>
            </div>
          </div>
        )}
      </div>
    </SoulCard>
  );
};

export default ReviewBox;
