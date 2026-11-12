import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { motion } from 'framer-motion';
import { useTranslation } from 'react-i18next';
import { useAuth } from '../../../hooks/Auth/useAuth';
import { fetchPetDetailById } from '../../../services/pet';
import type { PetDetailDto } from '../../../types/PetDto';
import { translatePetRarity, translatePetType } from '../../utils/i18nBridge';
import { PixelArrowIcon, PixelCreatureIcon } from '../pixel-icons/PixelIcons';

const ActivePetWidget: React.FC = () => {
  const { t } = useTranslation(['pets', 'common']);
  const { user } = useAuth();
  const [pet, setPet] = useState<PetDetailDto | null>(null);
  const [loading, setLoading] = useState<boolean>(false);
  const [imgSrc, setImgSrc] = useState<string>('');

  useEffect(() => {
    const loadActivePet = async () => {
      if (user?.petActiveId) {
        setLoading(true);
        try {
          const petData = await fetchPetDetailById(user.petActiveId);
          setPet(petData);
          setImgSrc(
            `https://img.pokemondb.net/sprites/black-white/anim/normal/${petData.name.toLowerCase()}.gif`
          );
        } catch (error) {
          console.error('Failed to load active pet:', error);
        } finally {
          setLoading(false);
        }
      } else {
        setPet(null);
      }
    };

    loadActivePet();
  }, [user?.petActiveId]);

  if (loading) {
    return (
      <div className="ledger-box p-5 min-h-[160px] animate-pulse flex flex-col justify-center items-center">
        <span className="font-pixel text-xs" style={{ color: 'var(--ws-brass)' }}>{t('common:buttons.loading')}</span>
      </div>
    );
  }

  // Case: No active pet chosen
  if (!pet) {
    return (
      <motion.div
        className="ledger-box border-2 border-dashed p-6 flex flex-col items-center justify-center text-center relative overflow-hidden transition-colors"
        initial={{ opacity: 0, y: 10 }}
        animate={{ opacity: 1, y: 0 }}
      >
        <div className="w-16 h-16 mb-3 relative flex items-center justify-center opacity-40 group-hover:opacity-100 transition-opacity">
          <img
            src="https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759222012/egg-logo_pflvdz.png"
            alt={t('common:fallbacks.no_companion')}
            className="w-12 h-12 object-contain pixelated grayscale"
          />
        </div>
        <h3 className="font-pixel text-sm font-bold mb-1" style={{ color: 'var(--ws-brass)' }}>
          {t('pets:active_pet')}
        </h3>
        <p className="font-sans text-xs mb-4 leading-relaxed max-w-xs" style={{ color: 'var(--ws-ink-muted)' }}>
          {t('pets:active_hint')}
        </p>
        <Link to="/pets">
          <button
            type="button"
            className="px-4 py-2 font-pixel text-xs font-bold border-2 cursor-pointer transition-colors"
            style={{
              backgroundColor: 'var(--ws-amber)',
              borderColor: 'var(--ws-border)',
              color: '#14171f',
            }}
          >
            {t('pets:active_pet')}
          </button>
        </Link>
      </motion.div>
    );
  }

  const petLevel = pet.level ?? 1;
  const petExperience = pet.experience ?? 0;
  const xpPercentage = Math.min(100, Math.max(0, petExperience));
  const xpSegments = 10;
  const filledSegments = Math.min(xpSegments, Math.max(0, Math.round((xpPercentage / 100) * xpSegments)));

  return (
    <motion.div
      className="specimen-mount p-4 sm:p-5 pt-6 relative group transition-all"
      initial={{ opacity: 0, y: 12 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.35 }}
    >
      {/* Paper specimen mounting tape strips */}
      <span className="washi-tape -top-2 left-5 -rotate-3" aria-hidden="true" />
      <span className="washi-tape -top-2 right-5 rotate-2" aria-hidden="true" />

      {/* Header section with Pet name, rarity, stamp and link */}
      <div className="flex justify-between items-start mb-3 pb-2.5 journal-divider relative z-10 gap-2">
        <div className="min-w-0">
          <div className="flex items-center gap-1.5">
            <PixelCreatureIcon size={14} className="shrink-0 text-[var(--ws-brass)]" />
            <h2 className="font-pixel text-base sm:text-lg font-bold tracking-wide truncate" style={{ color: 'var(--ws-ink)' }}>
              {pet.name}
            </h2>
          </div>
          <div className="flex flex-wrap items-center gap-2 mt-1">
            <span
              className="font-sans text-xs uppercase tracking-wider px-2 py-0.5 border"
              style={{
                color: 'var(--ws-ink-muted)',
                borderColor: 'var(--ws-border-soft)',
                backgroundColor: 'var(--ws-paper-alt)',
              }}
            >
              {translatePetRarity(pet.rarity)}
            </span>
            <span className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-brass)' }}>
              {translatePetType(pet.type)}
            </span>
          </div>
        </div>
        <div className="flex items-center gap-2 shrink-0">
          <span className="ink-stamp hidden sm:inline-block font-bitmap text-[10px]">
            LV.{petLevel}
          </span>
          <Link to={`/pets/${pet.id}`} className="shrink-0">
            <button
              type="button"
              className="inline-flex items-center gap-1.5 px-2.5 py-1 font-pixel text-xs sm:text-sm font-bold border transition-colors hover:bg-[var(--ws-brass)] hover:text-white"
              style={{
                backgroundColor: 'var(--ws-paper-alt)',
                borderColor: 'var(--ws-border)',
                color: 'var(--ws-ink)',
              }}
            >
              <span>{t('pets:profile_btn')}</span>
              <PixelArrowIcon size={11} />
            </button>
          </Link>
        </div>
      </div>

      {/* Pet Sanctuary Diorama + Stats */}
      <div className="flex flex-col sm:flex-row gap-4 items-center relative z-10">
        {/* Living Sanctuary Diorama Frame (adapts automatically to Daylight / Midnight tokens) */}
        <div
          className="relative w-28 h-24 shrink-0 border-2 flex items-center justify-center overflow-hidden pixel-frame-sunken"
          style={{
            borderColor: 'var(--ws-border)',
            background: 'linear-gradient(180deg, var(--ws-sky-top) 0%, var(--ws-sky-bottom) 100%)',
          }}
        >
          {/* Daylight subtle cloud flecks */}
          <div
            className="dark:hidden absolute top-2 left-3 w-5 h-1.5 opacity-75"
            style={{ backgroundColor: 'rgba(255,255,255,0.75)' }}
          />
          <div
            className="dark:hidden absolute top-4 right-3 w-4 h-1 opacity-60"
            style={{ backgroundColor: 'rgba(255,255,255,0.7)' }}
          />
          {/* Midnight subtle stars */}
          <div className="hidden dark:block absolute top-2 left-3 w-1 h-1 bg-amber-100/80" />
          <div className="hidden dark:block absolute top-4 right-4 w-1 h-1 bg-sky-200/70" />
          <div className="hidden dark:block absolute top-2 right-8 w-0.5 h-0.5 bg-amber-200/80" />

          {/* Rolling ground hills */}
          <div
            className="absolute bottom-2 inset-x-0 h-5"
            style={{ backgroundColor: 'var(--ws-ground-2)' }}
          />
          <div
            className="absolute bottom-0 inset-x-0 h-4 border-t"
            style={{
              backgroundColor: 'var(--ws-ground)',
              borderColor: 'var(--ws-border-soft)',
            }}
          />

          <img
            src={imgSrc}
            alt={pet.name}
            className="w-16 h-16 object-contain pixel-art sprite-bob transform group-hover:scale-110 transition-transform duration-300 drop-shadow-[0_4px_4px_rgba(0,0,0,0.3)]"
            onError={() => {
              // Fallback to static cloud image if anim gif is missing
              if (imgSrc !== pet.imageUrl) {
                setImgSrc(pet.imageUrl);
              }
            }}
          />
        </div>

        {/* Level and Segmented Pixel EXP Gauge */}
        <div className="flex-1 min-w-0 w-full space-y-2.5">
          <div className="flex justify-between items-baseline">
            <span className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('pets:level_short')}
            </span>
            <span className="font-bitmap text-sm font-bold" style={{ color: 'var(--ws-brass)' }}>
              LV.{petLevel}
            </span>
          </div>

          <div className="space-y-1.5">
            <div className="flex justify-between text-xs font-bitmap" style={{ color: 'var(--ws-ink-muted)' }}>
              <span>EXP</span>
              <span>{petExperience} / 100</span>
            </div>
            {/* 10-cell Segmented Pixel EXP Bar */}
            <div
              className="grid grid-cols-10 gap-1 p-1 border"
              style={{
                backgroundColor: 'var(--ws-bg-inset)',
                borderColor: 'var(--ws-border)',
              }}
              aria-label={`EXP ${xpPercentage}%`}
            >
              {Array.from({ length: xpSegments }).map((_, idx) => {
                const filled = idx < filledSegments;
                return (
                  <span
                    key={idx}
                    className="h-2.5 transition-colors duration-200"
                    style={{
                      backgroundColor: filled ? 'var(--ws-amber)' : 'rgba(139, 94, 42, 0.14)',
                      boxShadow: filled ? 'inset 0 1px 0 rgba(255,255,255,0.45)' : 'none',
                    }}
                  />
                );
              })}
            </div>
          </div>

          <p className="font-sans text-xs sm:text-sm italic line-clamp-2 leading-normal" style={{ color: 'var(--ws-ink-muted)' }}>
            {pet.description}
          </p>
        </div>
      </div>
    </motion.div>
  );
};

export default ActivePetWidget;
