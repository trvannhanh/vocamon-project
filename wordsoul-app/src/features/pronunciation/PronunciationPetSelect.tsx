import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { fetchPets } from '../../services/pet';
import { AppendixPageFrame } from '../../shared/components/book-shell';
import { PixelCreatureIcon, PixelMicIcon } from '../../shared/components/pixel-icons/PixelIcons';

interface OwnedPet {
  id: number;
  petId: number;
  petName: string;
  petImageUrl?: string;
  level: number;
  xpMultiplier?: number;
}

export default function PronunciationPetSelect() {
  const { t } = useTranslation('learning');
  const navigate = useNavigate();
  const [pets, setPets] = useState<OwnedPet[]>([]);
  const [selected, setSelected] = useState<number | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    fetchPets({ isOwned: true })
      .then((data) => {
        const mapped: OwnedPet[] = data.map((p) => ({
          id: p.id,
          petId: p.id,
          petName: p.name,
          petImageUrl: p.imageUrl,
          level: 1,
        }));
        setPets(mapped);
      })
      .catch(console.error)
      .finally(() => setLoading(false));
  }, []);

  const handleStart = () => {
    // Pass petId qua state — không cần thay đổi URL phức tạp
    navigate('/pronunciation/session', { state: { petId: selected } });
  };

  const handleSkip = () => {
    navigate('/pronunciation/session', { state: { petId: null } });
  };

  if (loading) {
    return (
      <AppendixPageFrame title={t('pronunciation.title')} backPath="/journal">
        <div className="ledger-box p-8 text-center font-pixel text-xs animate-pulse" style={{ background: 'var(--ws-paper-alt)', color: 'var(--ws-ink-muted)' }}>
          {t('pronunciation.loading_pets')}
        </div>
      </AppendixPageFrame>
    );
  }

  return (
    <AppendixPageFrame
      title={t('pronunciation.title')}
      subtitle={t('pronunciation.select_subtitle')}
      backPath="/journal"
    >
      <div className="max-w-lg mx-auto flex flex-col items-center gap-5 font-noto">
        {/* Intro card */}
        <div className="double-ink p-4 text-center w-full" style={{ background: 'var(--ws-paper-alt)' }}>
          <div className="flex justify-center mb-1.5">
            <PixelMicIcon size={32} style={{ color: 'var(--ws-soul)' }} />
          </div>
          <h2 className="font-display-serif text-lg font-bold" style={{ color: 'var(--ws-ink)' }}>
            {t('pronunciation.room_title')}
          </h2>
          <p className="text-xs mt-1" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('pronunciation.room_desc')}
          </p>
        </div>

        {/* Pet grid */}
        {pets.length === 0 ? (
          <div className="ledger-box w-full p-5 text-center" style={{ background: 'var(--ws-paper-alt)' }}>
            <p className="text-sm font-semibold" style={{ color: 'var(--ws-ink)' }}>{t('pronunciation.no_pets')}</p>
            <p className="font-pixel text-xs mt-1" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('pronunciation.can_practice_without_pet')}
            </p>
          </div>
        ) : (
          <div className="grid grid-cols-2 sm:grid-cols-3 gap-3 w-full">
            {pets.map((pet) => {
              const isSelected = selected === pet.id;
              return (
                <button
                  key={pet.id}
                  type="button"
                  onClick={() => setSelected(isSelected ? null : pet.id)}
                  className="relative ledger-box p-3.5 transition-all border-2 flex flex-col items-center gap-2"
                  style={{
                    background: isSelected ? 'var(--ws-paper)' : 'var(--ws-paper-alt)',
                    borderColor: isSelected ? 'var(--ws-soul)' : 'var(--ws-border-soft)',
                  }}
                >
                  {isSelected && (
                    <div
                      className="absolute top-2 right-2 w-5 h-5 text-white text-xs font-pixel flex items-center justify-center"
                      style={{ background: 'var(--ws-soul)' }}
                    >
                      ✓
                    </div>
                  )}
                  {pet.petImageUrl ? (
                    <img src={pet.petImageUrl} alt={pet.petName} className="w-14 h-14 object-contain pixel-art" />
                  ) : (
                    <div className="w-14 h-14 border flex items-center justify-center" style={{ borderColor: 'var(--ws-border-soft)', background: 'var(--ws-paper)' }}>
                      <PixelCreatureIcon size={22} style={{ color: 'var(--ws-ink-muted)' }} />
                    </div>
                  )}
                  <span className="font-display-serif text-sm font-bold text-center leading-tight" style={{ color: 'var(--ws-ink)' }}>
                    {pet.petName}
                  </span>
                  <span className="text-xs" style={{ color: 'var(--ws-ink-muted)' }}>{t('pronunciation.pet_level', { level: pet.level })}</span>
                </button>
              );
            })}
          </div>
        )}

        {/* XP bonus preview */}
        {selected !== null && (
          <div
            className="w-full px-4 py-2.5 border text-center"
            style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-soul)' }}
          >
            <p className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-soul)' }}>
              {t('pronunciation.bonus_preview')}
            </p>
          </div>
        )}

        {/* Action buttons */}
        <div className="flex flex-col gap-2.5 w-full max-w-xs">
          <button
            type="button"
            onClick={handleStart}
            className="w-full py-3 border font-pixel text-xs font-bold text-white"
            style={{ background: 'var(--ws-soul)', borderColor: 'var(--ws-border)' }}
          >
            {t('pronunciation.start_practice')}
          </button>
          <button
            type="button"
            onClick={handleSkip}
            className="w-full py-2.5 border font-pixel text-xs transition-colors"
            style={{
              background: 'var(--ws-paper-alt)',
              borderColor: 'var(--ws-border-soft)',
              color: 'var(--ws-ink-muted)',
            }}
          >
            {t('pronunciation.skip_practice')}
          </button>
        </div>
      </div>
    </AppendixPageFrame>
  );
}
