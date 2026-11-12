import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import type { PetDto } from '../../../types/PetDto';
import { translatePetRarity } from '../../utils/i18nBridge';

interface PetCardProps {
  pet: PetDto;
  onSelect?: (pet: PetDto) => void;
  isSelected?: boolean;
}

const PetCard: React.FC<PetCardProps> = ({ pet, onSelect, isSelected = false }) => {
  const { t } = useTranslation('pets');
  const navigate = useNavigate();

  const handleClick = () => {
    if (onSelect) {
      onSelect(pet);
    } else {
      navigate(`/pets/${pet.id}`);
    }
  };

  return (
    <button
      type="button"
      onClick={handleClick}
      className="w-full text-left p-2.5 border-2 transition-all cursor-pointer flex flex-col gap-2 relative"
      style={{
        backgroundColor: isSelected ? 'var(--ws-paper)' : 'var(--ws-paper-alt)',
        borderColor: isSelected ? 'var(--ws-amber)' : 'var(--ws-border-soft)',
        boxShadow: isSelected ? '0 0 0 1px var(--ws-amber)' : undefined,
      }}
    >
      {/* Specimen Index */}
      <div className="flex items-center justify-between gap-1 text-xs">
        <span className="font-mono font-bold" style={{ color: 'var(--ws-ink-muted)' }}>
          #{String(pet.order).padStart(3, '0')}
        </span>
        {pet.isOwned ? (
          <span
            className="font-sans text-xs px-1.5 py-0.5 border truncate max-w-[96px]"
            style={{
              backgroundColor: 'var(--ws-paper)',
              borderColor: 'var(--ws-border-soft)',
              color: 'var(--ws-brass)',
            }}
          >
            {translatePetRarity(pet.rarity)}
          </span>
        ) : (
          <span className="font-mono text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('not_encountered')}
          </span>
        )}
      </div>

      {/* Specimen Frame */}
      <div
        className="w-full h-24 border flex items-center justify-center overflow-hidden relative"
        style={{
          borderColor: 'var(--ws-border-soft)',
          background: pet.isOwned
            ? 'linear-gradient(180deg, var(--ws-sky-top) 0%, var(--ws-sky-bottom) 70%, var(--ws-ground) 70%)'
            : 'var(--ws-bg-inset)',
        }}
      >
        <img
          src={pet.imageUrl}
          alt={pet.isOwned ? pet.name : t('unknown_creature_alt')}
          className={`w-16 h-16 object-contain pixel-art transition-transform duration-200 ${
            pet.isOwned ? 'hover:scale-105' : 'grayscale brightness-50 opacity-50'
          }`}
        />
      </div>

      {/* Name */}
      <div className="min-w-0">
        <h3
          className="font-pixel text-sm font-bold truncate text-center"
          style={{ color: pet.isOwned ? 'var(--ws-ink)' : 'var(--ws-ink-muted)' }}
        >
          {pet.isOwned ? pet.name.trim() : '???'}
        </h3>
      </div>
    </button>
  );
};

export default PetCard;
