import { useEffect, useState, useRef } from 'react';
import { useParams } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { activePet, fetchPetDetailById, upgradePet } from '../../services/pet';
import { motion, AnimatePresence } from 'framer-motion';
import { type PetDetailDto, type UpgradePetResponseDto } from '../../types/PetDto';
import type { UserDto } from '../../types/UserDto';
import { extractApiError } from '../../shared/errors';
import { toast } from '../../shared/toast';
import { useAuth } from '../../hooks/Auth/useAuth';
import { translatePetRarity, translatePetType } from '../../shared/utils/i18nBridge';
import SoulkinVisual from '../../shared/components/SoulkinVisual';

export interface PetDetailPanelProps {
  petId?: number;
  embedded?: boolean;
}

type BerryType = "oran" | "sitrus" | "pecha";

const BERRY_SRCS: Record<BerryType, string> = {
  oran: "https://res.cloudinary.com/dqpkxxzaf/image/upload/v1773418354/Grid_Oran_Berry_sfv4dd.png",
  sitrus: "https://res.cloudinary.com/dqpkxxzaf/image/upload/v1773418324/Grid_Sitrus_Berry_hu699y.png",
  pecha: "https://res.cloudinary.com/dqpkxxzaf/image/upload/v1773418354/Grid_Occa_Berry_drgsnw.png",
};

interface BerryParticle {
  id: number;
  x: number;       // % from left in drop-zone
  type: BerryType;
}

const BERRY_TYPES: BerryType[] = ["oran", "sitrus", "pecha"];
const EVOLUTION_SPARKLES = Array.from({ length: 36 }, (_, index) => ({
  id: index,
  x: 8 + ((index * 29) % 84),
  y: 10 + ((index * 43) % 78),
  size: 2 + (index % 4),
  delay: (index % 9) * 0.06,
}));
function randomBerry(): BerryType {
  return BERRY_TYPES[Math.floor(Math.random() * BERRY_TYPES.length)];
}

const FallingBerry: React.FC<{
  particle: BerryParticle;
  onDone: (id: number) => void;
}> = ({ particle, onDone }) => {
  return (
    <motion.div
      className="absolute top-0 pointer-events-none z-20"
      style={{ left: `${particle.x}%` }}
      initial={{ y: -36, opacity: 1, rotate: -20, scale: 1.15 }}
      animate={{
        y: ["0%", "70%", "85%", "100%"],
        opacity: [1, 1, 0.7, 0],
        rotate: [-20, 8, -6, 4],
        scale: [1.15, 1, 0.8, 0.45],
      }}
      transition={{ duration: 1.05, ease: "easeIn", times: [0, 0.5, 0.78, 1] }}
      onAnimationComplete={() => onDone(particle.id)}
    >
      <img
        src={BERRY_SRCS[particle.type]}
        alt={particle.type}
        className="w-12 h-12 object-contain"
        style={{ imageRendering: "pixelated" }}
      />
    </motion.div>
  );
};

const EatBurst: React.FC<{ active: boolean }> = ({ active }) => (
  <AnimatePresence>
    {active &&
      [...Array(8)].map((_, i) => {
        const rad = ((i / 8) * 360 * Math.PI) / 180;
        return (
          <motion.div
            key={i}
            className="absolute w-2 h-2 rounded-full bg-pink-400 pointer-events-none z-30"
            style={{ top: "50%", left: "50%", marginTop: -4, marginLeft: -4 }}
            initial={{ x: 0, y: 0, opacity: 1, scale: 1 }}
            animate={{ x: Math.cos(rad) * 36, y: Math.sin(rad) * 36, opacity: 0, scale: 0.15 }}
            exit={{ opacity: 0 }}
            transition={{ duration: 0.5, delay: i * 0.025, ease: "easeOut" }}
          />
        );
      })}
  </AnimatePresence>
);

export const PetDetailPanel: React.FC<PetDetailPanelProps> = ({ petId, embedded = false }) => {
  const { t, i18n } = useTranslation('pets');
  const { id } = useParams<{ id: string }>();
  const resolvedPetId = petId ?? (id ? Number(id) : NaN);
  const [pet, setPet] = useState<PetDetailDto | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);
  const [isUpgrading, setIsUpgrading] = useState<boolean>(false);
  const [isActive, setIsActive] = useState<boolean>(false);
  const [levelUpAnimation, setLevelUpAnimation] = useState<boolean>(false);
  const [evolveAnimation, setEvolveAnimation] = useState<boolean>(false);
  const [currentImage, setCurrentImage] = useState<string | undefined>(undefined);
  const { user, setUser } = useAuth();

  const [berries, setBerries] = useState<BerryParticle[]>([]);
  const [eatBurst, setEatBurst] = useState<boolean>(false);
  const [isEating, setIsEating] = useState<boolean>(false);
  const berryIdRef = useRef<number>(0);
  const activeSelectionOperationRef = useRef<{ ownershipId: number; operationId: string } | null>(null);

  const dropBerries = (count: number) => {
    const fresh: BerryParticle[] = Array.from({ length: count }, () => ({
      id: ++berryIdRef.current,
      x: 15 + Math.random() * 70,
      type: randomBerry(),
    }));
    setBerries((p) => [...p, ...fresh]);
  };

  const removeBerry = (id: number) => {
    setBerries((p) => p.filter((b) => b.id !== id));
  };

  useEffect(() => {
    const loadPet = async () => {
      setIsLoading(true);
      setError(null);
      try {
        const data = await fetchPetDetailById(resolvedPetId);
        setPet(data);
        setCurrentImage(data.imageUrl);
      } catch (err: unknown) {
        setError(extractApiError(err).message);
      } finally {
        setIsLoading(false);
      }
    };
    if (resolvedPetId && !Number.isNaN(resolvedPetId)) {
      activeSelectionOperationRef.current = null;
      void loadPet();
    } else {
      setIsLoading(false);
    }
  }, [resolvedPetId]);

  const handleUpgrade = async () => {
    if (!pet || isUpgrading) return;
    setIsUpgrading(true);

    // 1. Kích hoạt hiệu ứng quả rơi
    dropBerries(2 + Math.floor(Math.random() * 2));

    try {
      const response: UpgradePetResponseDto = await upgradePet(pet.id);

      // 2. Chờ quả rơi chạm pet (920ms) mới cập nhật UI và chạy hiệu ứng tiếp theo
      setTimeout(async () => {
        setIsEating(true);
        setEatBurst(true);

        setTimeout(() => setEatBurst(false), 560);
        setTimeout(() => setIsEating(false), 1200);

        if (response.isEvolved) {
          const updatedPet = await fetchPetDetailById(response.petId);
          setPet(updatedPet);
          setCurrentImage(updatedPet.imageUrl);
          setEvolveAnimation(true);
          const evolveSound = new Audio('https://res.cloudinary.com/dqpkxxzaf/video/upload/v1757584431/pokemon-evolve_vzpzqg.mp3');
          evolveSound.play().catch(() => console.warn('Autoplay âm thanh bị chặn'));
      setTimeout(() => {
            setEvolveAnimation(false);
          }, 3000);
        } else {
          setPet((prevPet) => {
            if (!prevPet) return null;
            return {
              ...prevPet,
              level: response.level,
              experience: response.experience,
            };
          });
        }

        if (response.isLevelUp) {
          setLevelUpAnimation(true);
          const levelUpSound = new Audio('https://res.cloudinary.com/dqpkxxzaf/video/upload/v1757584438/12_3_gdjgqm.mp3');
          levelUpSound.play().catch(() => console.warn('Autoplay âm thanh bị chặn'));
          setTimeout(() => setLevelUpAnimation(false), 1000);
        }

        setUser({ ...user, totalAP: response.ap } as UserDto);
        setIsUpgrading(false);
        toast.success(t('detail.upgrade_success'));
      }, 920);

    } catch (err: unknown) {
      setError(extractApiError(err).message);
      setIsUpgrading(false);
    }
  };

  const handleActive = async () => {
    if (!pet?.userOwnedPetId) return;
    setIsActive(true);
    try {
      const pending = activeSelectionOperationRef.current?.ownershipId === pet.userOwnedPetId
        ? activeSelectionOperationRef.current
        : {
            ownershipId: pet.userOwnedPetId,
            operationId: crypto.randomUUID(),
          };
      activeSelectionOperationRef.current = pending;
      await activePet(pending.ownershipId, pending.operationId);
      activeSelectionOperationRef.current = null;
      setPet((current) => current ? { ...current, isActive: true } : current);
      setUser({ ...user, petActiveId: pet.id } as UserDto);
      toast.success(t('detail.active_success'));
    } catch (err: unknown) {
      setError(extractApiError(err).message);
    } finally {
      setIsActive(false);
    }
  };

  const isOwned = pet && pet.acquiredAt !== null;

  if (isLoading) {
    return (
      <div className="ledger-box p-6 text-center text-xs font-sans" style={{ color: 'var(--ws-ink-muted)' }}>
        {t('detail.loading')}
      </div>
    );
  }

  if (error || !pet) {
    return (
      <div
        className="ledger-box p-6 text-center text-xs font-sans"
        style={{ color: error ? 'var(--ws-crimson)' : 'var(--ws-ink-muted)' }}
      >
        {error || t('detail.select_prompt')}
      </div>
    );
  }

  const isCurrentActive = user?.petActiveId === pet.id;

  return (
    <div className={embedded ? 'space-y-4' : 'space-y-4 max-w-2xl mx-auto p-4'}>
      {/* Specimen Stage with Day/Night Sky-Ground + Berry & Evolution Animations */}
      <div
        className="relative h-56 sm:h-64 border-2 double-ink overflow-hidden flex items-center justify-center p-4"
        style={{
          borderColor: 'var(--ws-border)',
          background: isOwned
            ? 'linear-gradient(180deg, var(--ws-sky-top) 0%, var(--ws-sky-bottom) 68%, var(--ws-ground-2) 68%, var(--ws-ground) 76%)'
            : 'var(--ws-bg-inset)',
        }}
      >
        {isOwned ? (
          <>
            <div className="absolute inset-0 overflow-hidden pointer-events-none z-10">
              <AnimatePresence>
                {berries.map((b) => (
                  <FallingBerry key={b.id} particle={b} onDone={removeBerry} />
                ))}
              </AnimatePresence>
            </div>

            <EatBurst active={eatBurst} />

            {evolveAnimation && (
              <motion.div
                className="absolute top-0 left-0 right-0 bg-black/85 text-white text-center py-2 z-30 font-pixel text-xs tracking-wider"
                initial={{ y: -40, opacity: 0 }}
                animate={{ y: 0, opacity: 1 }}
                exit={{ y: -40, opacity: 0 }}
                transition={{ duration: 0.45 }}
              >
                {t('detail.evolving_banner', { name: pet.name })}
              </motion.div>
            )}

            <motion.div
              className="w-36 h-36 sm:w-40 sm:h-40 flex items-center justify-center relative z-10"
              animate={
                levelUpAnimation
                  ? { scale: [1, 1.15, 1], rotate: [0, -5, 5, 0] }
                  : evolveAnimation
                    ? {
                        opacity: [1, 0.3, 0.3, 1],
                        scale: [1, 1.25, 1.25, 1],
                        rotate: [0, 180, 360, 0],
                      }
                    : isEating
                      ? { scaleX: [1, 1.13, 0.91, 1.05, 1], scaleY: [1, 0.87, 1.11, 0.96, 1], y: [0, -10, 8, -2, 0] }
                      : { y: [0, -5, 0] }
              }
              transition={
                evolveAnimation
                  ? { duration: 3, times: [0, 0.4, 0.8, 1], ease: 'easeInOut' }
                  : isEating
                    ? { duration: 0.42 }
                    : { duration: 2.4, repeat: Infinity, ease: 'easeInOut' }
              }
            >
              <SoulkinVisual
                pet={{
                  imageUrl: currentImage ?? pet.imageUrl,
                  avatarUrl: pet.avatarUrl,
                  visualAssets: pet.visualAssets,
                }}
                slot="idle"
                alt={pet.name}
                className="w-full h-full drop-shadow-[0_6px_6px_rgba(0,0,0,0.3)]"
              />
            </motion.div>

            {evolveAnimation && (
              <>
                <motion.div
                  className="absolute inset-0 bg-white"
                  initial={{ opacity: 0 }}
                  animate={{ opacity: [0, 0.8, 0] }}
                  transition={{ duration: 3, times: [0, 0.4, 1], ease: 'easeInOut' }}
                />
                <div className="pointer-events-none absolute inset-0 overflow-hidden">
                  {EVOLUTION_SPARKLES.map((sparkle) => (
                    <motion.span
                      key={sparkle.id}
                      className="absolute rounded-full bg-yellow-200 shadow-[0_0_12px_rgba(253,224,71,0.9)]"
                      style={{
                        left: `${sparkle.x}%`,
                        top: `${sparkle.y}%`,
                        width: sparkle.size,
                        height: sparkle.size,
                      }}
                      animate={{ opacity: [0, 0.9, 0], scale: [0.4, 1.8, 0.4], y: [-8, 8] }}
                      transition={{ duration: 1.2, delay: sparkle.delay, repeat: Infinity, ease: 'easeInOut' }}
                    />
                  ))}
                </div>
              </>
            )}
          </>
        ) : (
          <img
            src={pet.imageUrl}
            alt={t('detail.locked_alt')}
            className="w-32 h-32 object-contain pixel-art opacity-40"
            style={{ filter: 'brightness(0)' }}
          />
        )}
      </div>

      {/* Level & EXP Bar */}
      {isOwned && (
        <div className="ledger-box p-3.5 space-y-1.5">
          <div className="flex justify-between items-center text-sm">
            <span className="font-pixel font-bold" style={{ color: 'var(--ws-ink-muted)' }}>{t('detail.level_label')}</span>
            <span className="font-mono text-base font-bold" style={{ color: 'var(--ws-brass)' }}>
              {pet.level != null ? t('detail.level_value', { level: pet.level }) : 'N/A'}
            </span>
          </div>
          <div
            className="w-full h-3 border overflow-hidden p-[1px]"
            style={{ backgroundColor: 'var(--ws-bg-inset)', borderColor: 'var(--ws-border-soft)' }}
          >
            <motion.div
              className="h-full"
              style={{ backgroundColor: 'var(--ws-amber)' }}
              initial={{ width: 0 }}
              animate={{ width: pet.experience != null ? `${Math.min(100, pet.experience)}%` : '0%' }}
              transition={{ duration: 0.45 }}
            />
          </div>
          <div className="flex justify-between text-xs font-mono" style={{ color: 'var(--ws-ink-muted)' }}>
            <span>{t('detail.exp_label')}</span>
            <span>{pet.experience ?? 0} / 100</span>
          </div>
        </div>
      )}

      {/* Specimen Ledger Info */}
      <div className="ledger-box p-4 space-y-3">
        <div className="flex justify-between items-start gap-2 flex-wrap">
          <h2 className="font-pixel text-xl font-bold" style={{ color: 'var(--ws-ink)' }}>
            {pet.name}
          </h2>
          <div className="flex gap-1.5 flex-wrap">
            <span
              className="px-2.5 py-0.5 text-xs font-pixel border"
              style={{
                backgroundColor: 'var(--ws-paper-alt)',
                borderColor: 'var(--ws-border-soft)',
                color: 'var(--ws-brass)',
              }}
            >
              {translatePetRarity(pet.rarity)}
            </span>
            <span
              className="px-2.5 py-0.5 text-xs font-pixel border"
              style={{
                backgroundColor: 'var(--ws-paper-alt)',
                borderColor: 'var(--ws-border-soft)',
                color: 'var(--ws-soul)',
              }}
            >
              {translatePetType(pet.type)}
            </span>
          </div>
        </div>

        <p
          className="font-sans text-sm leading-relaxed border-b pb-3"
          style={{ color: 'var(--ws-ink-muted)', borderColor: 'var(--ws-border-soft)' }}
        >
          {pet.description}
        </p>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-2 text-sm">
          {isOwned && (
            <>
              <div
                className="flex items-center justify-between p-2 border"
                style={{ backgroundColor: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)' }}
              >
                <span style={{ color: 'var(--ws-ink-muted)' }}>{t('detail.favorite_label')}</span>
                <span className="font-pixel font-bold" style={{ color: 'var(--ws-brass)' }}>
                  {pet.isFavorite ? t('detail.yes') : t('detail.no')}
                </span>
              </div>
              <div
                className="flex items-center justify-between p-2 border"
                style={{ backgroundColor: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)' }}
              >
                <span style={{ color: 'var(--ws-ink-muted)' }}>{t('detail.acquired_label')}</span>
                <span className="font-mono" style={{ color: 'var(--ws-emerald)' }}>
                  {pet.acquiredAt ? new Date(pet.acquiredAt).toLocaleDateString(i18n.language?.startsWith('en') ? 'en-US' : 'vi-VN') : 'N/A'}
                </span>
              </div>
            </>
          )}
          {pet.requiredLevel && (
            <div
              className="flex items-center justify-between p-2 border"
              style={{ backgroundColor: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)' }}
            >
              <span style={{ color: 'var(--ws-ink-muted)' }}>{t('detail.required_level_label')}</span>
              <span className="font-mono font-bold" style={{ color: 'var(--ws-brass)' }}>
                {t('detail.required_level_value', { level: pet.requiredLevel })}
              </span>
            </div>
          )}
          {pet.nextEvolutionId && (
            <div
              className="flex items-center justify-between p-2 border"
              style={{ backgroundColor: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)' }}
            >
              <span style={{ color: 'var(--ws-ink-muted)' }}>{t('detail.evolution_label')}</span>
              <span className="font-pixel" style={{ color: 'var(--ws-soul)' }}>{t('detail.has_next_form')}</span>
            </div>
          )}
        </div>
      </div>

      {/* Action Buttons */}
      <div className="flex flex-col sm:flex-row gap-2.5">
        {isOwned ? (
          <>
            <button
              type="button"
              onClick={handleUpgrade}
              disabled={isUpgrading}
              className="flex-1 flex items-center justify-center gap-2 px-4 py-2.5 font-pixel font-bold text-xs border-2 cursor-pointer disabled:opacity-50 transition-colors"
              style={{
                backgroundColor: 'var(--ws-amber)',
                borderColor: 'var(--ws-border)',
                color: '#14171f',
              }}
            >
              {isUpgrading ? t('detail.feeding') : t('detail.feed_berry')}
            </button>

            <button
              type="button"
              onClick={handleActive}
              disabled={isActive || isCurrentActive}
              className="flex-1 flex items-center justify-center gap-2 px-4 py-2.5 font-pixel font-bold text-xs border-2 transition-colors"
              style={
                isCurrentActive
                  ? {
                      backgroundColor: 'var(--ws-paper-alt)',
                      borderColor: 'var(--ws-emerald)',
                      color: 'var(--ws-emerald)',
                      cursor: 'default',
                    }
                  : {
                      backgroundColor: 'var(--ws-paper)',
                      borderColor: 'var(--ws-border)',
                      color: 'var(--ws-ink)',
                      cursor: 'var(--ws-cursor-pointer)',
                    }
              }
            >
              {isActive ? t('detail.activating') : isCurrentActive ? t('detail.currently_active') : t('detail.set_active')}
            </button>
          </>
        ) : (
          <div
            className="w-full text-center font-sans text-xs py-3 border"
            style={{
              backgroundColor: 'var(--ws-paper-alt)',
              borderColor: 'var(--ws-border-soft)',
              color: 'var(--ws-ink-muted)',
            }}
          >
            {t('detail.not_owned')}
          </div>
        )}
      </div>
    </div>
  );
};

const PetDetailPage: React.FC = () => <PetDetailPanel />;

export default PetDetailPage;
