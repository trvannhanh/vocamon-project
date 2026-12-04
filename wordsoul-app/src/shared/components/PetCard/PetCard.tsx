import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import type { PetDto } from '../../../types/PetDto';
import { translatePetRarity } from '../../utils/i18nBridge';
import { PixelLockIcon, PixelStarIcon } from '../pixel-icons/PixelIcons';
import SoulkinVisual from '../SoulkinVisual';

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
      className="w-full text-left p-2.5 border-2 transition-transform cursor-pointer flex flex-col gap-2 relative hover:-translate-y-0.5"
      style={{
        backgroundColor: isSelected ? 'var(--ws-paper)' : 'var(--ws-paper-alt)',
        borderColor: isSelected ? 'var(--ws-amber)' : 'var(--ws-border-color)',
        boxShadow: isSelected
          ? '0 0 0 2px var(--ws-amber), 3px 3px 0 0 var(--ws-shadow)'
          : '2px 2px 0 0 var(--ws-shadow)',
      }}
    >
      {/* Active Reticle Corner Pins */}
      {isSelected && (
        <>
          <span aria-hidden="true" className="absolute -top-1 -left-1 w-2.5 h-2.5 border-t-2 border-l-2 border-[var(--ws-brass)]" />
          <span aria-hidden="true" className="absolute -top-1 -right-1 w-2.5 h-2.5 border-t-2 border-r-2 border-[var(--ws-brass)]" />
          <span aria-hidden="true" className="absolute -bottom-1 -left-1 w-2.5 h-2.5 border-b-2 border-l-2 border-[var(--ws-brass)]" />
          <span aria-hidden="true" className="absolute -bottom-1 -right-1 w-2.5 h-2.5 border-b-2 border-r-2 border-[var(--ws-brass)]" />
        </>
      )}

      {/* Specimen Index */}
      <div className="flex items-center justify-between gap-1 text-xs">
        <span className="font-mono text-xs font-bold tabular-nums" style={{ color: 'var(--ws-ink-muted)' }}>
          NO.{String(pet.order).padStart(3, '0')}
        </span>
        {pet.isOwned ? (
          <span
            className="inline-flex items-center gap-1 font-sans text-[11px] px-1.5 py-0.5 border truncate max-w-[100px]"
            style={{
              backgroundColor: 'var(--ws-paper)',
              borderColor: 'var(--ws-border-soft)',
              color: 'var(--ws-brass)',
            }}
          >
            <PixelStarIcon size={9} />
            <span className="truncate">{translatePetRarity(pet.rarity)}</span>
          </span>
        ) : (
          <span className="inline-flex items-center gap-1 font-mono text-[11px]" style={{ color: 'var(--ws-ink-muted)' }}>
            <PixelLockIcon size={10} />
            <span>{t('not_encountered')}</span>
          </span>
        )}
      </div>

      {/* Habitat Specimen Frame */}
      <div
        className="w-full h-24 border-2 flex items-center justify-center overflow-hidden relative pixel-frame-sunken"
        style={{
          borderColor: 'var(--ws-border-color)',
          background: pet.isOwned
            ? 'linear-gradient(180deg, var(--ws-sky-top) 0%, var(--ws-sky-bottom) 100%)'
            : 'var(--ws-bg-inset)',
        }}
      >
        {pet.isOwned && (
          <>
            <div
              className="absolute bottom-2 inset-x-0 h-4"
              style={{ backgroundColor: 'var(--ws-ground-2)' }}
            />
            <div
              className="absolute bottom-0 inset-x-0 h-3 border-t"
              style={{
                backgroundColor: 'var(--ws-ground)',
                borderColor: 'var(--ws-border-soft)',
              }}
            />
          </>
        )}
        <SoulkinVisual
          pet={pet}
          slot={pet.isOwned ? 'avatar' : 'base'}
          alt={pet.isOwned ? pet.name : t('unknown_creature_alt')}
          className={`relative z-10 w-16 h-16 transition-transform duration-200 ${
            pet.isOwned ? 'hover:scale-110' : 'grayscale brightness-50 opacity-50'
          }`}
        />
      </div>

      {/* Name */}
      <div className="min-w-0 pt-0.5 border-t border-dotted border-[var(--ws-border-soft)]">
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
