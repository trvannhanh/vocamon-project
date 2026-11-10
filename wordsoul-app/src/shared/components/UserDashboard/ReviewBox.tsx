import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Flame, BookOpen, Utensils, ArrowRight } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useAuth } from '../../../hooks/Auth/useAuth';
import { fetchPetDetailById } from '../../../services/pet';
import { typeBackgrounds, type PetDetailDto } from '../../../types/PetDto';
import type { UserProgressDto } from '../../../types/UserDto';
import { SoulButton } from '../soul-ui/SoulButton';
import { SoulCard } from '../soul-ui/SoulCard';
import { SoulBadge } from '../soul-ui/SoulBadge';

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
      {/* Ambient background glow */}
      <div className="absolute -top-12 -right-12 w-48 h-48 rounded-full bg-cyan-500/10 blur-3xl pointer-events-none" />

      {/* Header status bar */}
      <div className="flex items-center justify-between gap-3 mb-4 pb-3 border-b border-[var(--ws-border-color)]">
        <div className="flex items-center gap-2">
          <span className="w-2.5 h-2.5 bg-emerald-400 animate-pulse" />
          <span className="font-pixel text-xs text-amber-500 dark:text-amber-300 uppercase tracking-wider">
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

      {/* Pet Companion Section */}
      {petLoading ? (
        <div className="flex justify-center items-center h-24 mb-4 animate-pulse">
          <span className="font-pixel text-xs text-amber-500 dark:text-amber-300">
            {t('dashboard:hero.pet_loading')}
          </span>
        </div>
      ) : pet ? (
        <div className="flex flex-col sm:flex-row items-center gap-4 p-3.5 bg-[var(--ws-bg-elevated)] border border-[var(--ws-border-color)] mb-4 pixel-notched">
          {/* Pet Sprite Box */}
          <div
            className={`w-16 h-16 shrink-0 border-2 border-[var(--ws-border-color)] flex items-center justify-center overflow-hidden bg-cover bg-center ${
              typeBackgrounds[pet.type] || 'bg-[var(--ws-bg-inset)]'
            }`}
          >
            <img
              src={imgSrc}
              alt={pet.name}
              className="w-14 h-14 object-contain pixel-art transform hover:scale-115 transition-transform"
              style={{ imageRendering: 'pixelated' }}
              onError={() => {
                if (imgSrc !== pet.imageUrl) setImgSrc(pet.imageUrl);
              }}
            />
          </div>

          {/* Pet Info */}
          <div className="flex-1 min-w-0 text-center sm:text-left w-full">
            <div className="flex flex-wrap items-baseline justify-between gap-2">
              <h4 className="font-pixel text-sm sm:text-base text-amber-500 dark:text-amber-300 truncate">
                {pet.name.toUpperCase()}
              </h4>
              <SoulBadge variant="b1" size="sm">
                LV. {pet.level ?? 1}
              </SoulBadge>
            </div>

            {/* EXP Bar */}
            <div className="mt-2">
              <div className="flex justify-between text-[11px] font-mono text-[var(--ws-text-secondary)] mb-1">
                <span>{t('dashboard:hero.pet_exp')}</span>
                <span className="text-amber-500 dark:text-amber-400 font-bold">{pet.experience ?? 0} / 100</span>
              </div>
              <div className="pixel-bar-track h-3">
                <div
                  className="pixel-bar-fill-exp"
                  style={{ width: `${Math.min(100, Math.max(0, pet.experience ?? 0))}%` }}
                />
              </div>
            </div>
          </div>
        </div>
      ) : (
        <div className="flex flex-col items-center p-3 bg-[var(--ws-bg-elevated)] border border-[var(--ws-border-color)] mb-4 text-center">
          <img
            src="https://res.cloudinary.com/dqpkxxzaf/image/upload/v1756453095/boy_c1k3lt.gif"
            alt="Trainer"
            className="w-12 h-12 object-cover pixel-art mb-1.5"
          />
          <p className="font-sans text-xs text-[var(--ws-text-secondary)] mb-2.5">
            {t('dashboard:hero.pet_empty')}
          </p>
          <Link to="/pets">
            <SoulButton size="sm" variant="soul" rightIcon={<ArrowRight className="w-3.5 h-3.5" />}>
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
                leftIcon={pet ? <Utensils className="w-5 h-5 fill-amber-950 text-amber-950" strokeWidth={2.5} /> : <Flame className="w-5 h-5 fill-amber-950 text-amber-950" strokeWidth={2.5} />}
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
                  leftIcon={<BookOpen className="w-4 h-4 text-black" strokeWidth={2.5} />}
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
