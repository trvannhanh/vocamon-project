import { useState } from 'react';
import { motion } from 'framer-motion';
import { useTranslation } from 'react-i18next';
import { PixelCheckIcon } from '../../shared/components/pixel-icons/PixelIcons';

// IDs must match actual DB entries (1=Bulbasaur, 4=Charmander, 7=Squirtle)
const STARTERS = [
  {
    id: 1,
    name: 'Bulbasaur',
    imageUrl: 'https://img.pokemondb.net/sprites/black-white/anim/normal/bulbasaur.gif',
    typeLabel: 'Grass',
    accentColor: '#047857',
    descVi: 'Điềm tĩnh và bền bỉ, phù hợp với nhịp ôn tập đều đặn.',
    descEn: 'Calm and steady, suited for consistent daily review.',
  },
  {
    id: 4,
    name: 'Charmander',
    imageUrl: 'https://img.pokemondb.net/sprites/black-white/anim/normal/charmander.gif',
    typeLabel: 'Fire',
    accentColor: '#b45309',
    descVi: 'Nhanh nhẹn và giàu năng lượng, thích hợp để giữ chuỗi học hằng ngày.',
    descEn: 'Energetic and focused, ideal for building daily study streaks.',
  },
  {
    id: 7,
    name: 'Squirtle',
    imageUrl: 'https://img.pokemondb.net/sprites/black-white/anim/normal/squirtle.gif',
    typeLabel: 'Water',
    accentColor: '#0e7490',
    descVi: 'Linh hoạt và quan sát kỹ, hỗ trợ tốt khi phân biệt từ dễ nhầm.',
    descEn: 'Observant and adaptable, sharp for spotting confused words.',
  },
];

interface StarterPickerProps {
  onPicked: (petId: number) => void;
}

const StarterPicker: React.FC<StarterPickerProps> = ({ onPicked }) => {
  const { t, i18n } = useTranslation(['common', 'pets']);
  const isEn = i18n.language?.startsWith('en');
  const [pickedId, setPickedId] = useState<number | null>(null);

  const handlePick = (id: number) => {
    if (pickedId) return;
    setPickedId(id);
    setTimeout(() => onPicked(id), 900);
  };

  return (
    <div className="min-h-[100dvh] w-screen desk-bg flex flex-col items-center justify-center px-4 py-8 overflow-y-auto">
      <motion.div
        className="text-center mb-8 max-w-3xl"
        initial={{ opacity: 0, y: -12 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.35 }}
      >
        <p className="font-pixel text-sm font-bold mb-1.5" style={{ color: 'var(--ws-brass)' }}>
          {t('onboarding.speaker')}
        </p>
        <h1 className="font-pixel text-2xl sm:text-4xl font-bold mb-2">
          {t('onboarding.starter_title')}
        </h1>
        <p className="font-sans text-base leading-relaxed" style={{ color: 'var(--ws-ink-muted)' }}>
          {t('onboarding.starter_subtitle')}
        </p>
      </motion.div>

      <div className="grid grid-cols-1 sm:grid-cols-3 gap-5 max-w-6xl w-full">
        {STARTERS.map((starter, i) => {
          const isPicked = pickedId === starter.id;
          const isDimmed = pickedId !== null && !isPicked;

          return (
            <motion.div
              key={starter.id}
              className={`double-ink p-5 flex flex-col justify-between cursor-pointer transition-opacity ${
                isDimmed ? 'opacity-40 cursor-default' : ''
              }`}
              style={{
                borderColor: isPicked ? 'var(--ws-amber)' : 'var(--ws-border)',
              }}
              initial={{ opacity: 0, y: 24 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ delay: i * 0.08, duration: 0.3 }}
              whileHover={!pickedId ? { y: -4 } : {}}
              onClick={() => handlePick(starter.id)}
            >
              <div>
                <div className="flex items-center justify-between mb-3">
                  <span
                    className="font-pixel text-xs font-bold px-2 py-0.5 border text-white"
                    style={{
                      backgroundColor: starter.accentColor,
                      borderColor: 'var(--ws-border)',
                    }}
                  >
                    {t(`pets:type.${starter.typeLabel}` as `pets:type.${'Grass' | 'Fire' | 'Water'}`)}
                  </span>
                  {isPicked && (
                    <span
                      className="inline-flex items-center gap-1 font-pixel text-xs font-bold"
                      style={{ color: 'var(--ws-emerald)' }}
                    >
                      <PixelCheckIcon size={13} />
                      <span className="font-bitmap text-[10px]">OK</span>
                    </span>
                  )}
                </div>

                <div className="dot-bg h-28 flex items-center justify-center mb-4">
                  <img
                    src={starter.imageUrl}
                    alt={starter.name}
                    className="h-20 w-20 object-contain pixel-art sprite-bob"
                  />
                </div>

                <h3 className="font-pixel text-xl font-bold text-center mb-2">{starter.name}</h3>
                <p
                  className="font-sans text-xs text-center leading-relaxed mb-4"
                  style={{ color: 'var(--ws-ink-muted)' }}
                >
                  {isEn ? starter.descEn : starter.descVi}
                </p>
              </div>

              <button
                type="button"
                disabled={pickedId !== null}
                className="pixel-btn-base pixel-btn-amber w-full !text-sm"
              >
                {starter.name}
              </button>
            </motion.div>
          );
        })}
      </div>
    </div>
  );
};

export default StarterPicker;
