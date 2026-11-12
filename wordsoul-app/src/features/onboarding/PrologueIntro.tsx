import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import {
  PixelArrowIcon,
  PixelBookIcon,
  PixelWaxSealIcon,
} from '../../shared/components/pixel-icons/PixelIcons';

interface PrologueIntroProps {
  dialog: string[];
  speakerName?: string;
  onStart: () => void;
  onStartLabel?: string;
  onExit?: () => void;
  showAtlasToken?: boolean;
  pickedPetId?: number | null;
}

const STARTER_SPRITES: Record<number, { name: string; img: string }> = {
  1: {
    name: 'Bulbasaur',
    img: 'https://img.pokemondb.net/sprites/black-white/anim/normal/bulbasaur.gif',
  },
  4: {
    name: 'Charmander',
    img: 'https://img.pokemondb.net/sprites/black-white/anim/normal/charmander.gif',
  },
  7: {
    name: 'Squirtle',
    img: 'https://img.pokemondb.net/sprites/black-white/anim/normal/squirtle.gif',
  },
};

const PrologueIntro: React.FC<PrologueIntroProps> = ({
  dialog,
  speakerName = 'Prof. Lexi',
  onStart,
  onStartLabel,
  onExit,
  showAtlasToken = false,
  pickedPetId = null,
}) => {
  const { t } = useTranslation('common');
  const [lineIndex, setLineIndex] = useState(0);
  const [displayedText, setDisplayedText] = useState('');
  const [charIndex, setCharIndex] = useState(0);
  const [done, setDone] = useState(false);

  useEffect(() => {
    setLineIndex(0);
    setDisplayedText('');
    setCharIndex(0);
    setDone(false);
  }, [dialog]);

  useEffect(() => {
    if (lineIndex >= dialog.length) {
      setDone(true);
      return;
    }
    const line = dialog[lineIndex];
    if (charIndex < line.length) {
      const timer = setTimeout(() => {
        setDisplayedText((prev) => prev + line[charIndex]);
        setCharIndex((c) => c + 1);
      }, 24);
      return () => clearTimeout(timer);
    }
  }, [charIndex, lineIndex, dialog]);

  const advance = () => {
    const currentLine = dialog[lineIndex];
    if (currentLine && charIndex < currentLine.length) {
      setDisplayedText(currentLine);
      setCharIndex(currentLine.length);
      return;
    }
    if (lineIndex < dialog.length - 1) {
      setLineIndex((l) => l + 1);
      setDisplayedText('');
      setCharIndex(0);
    } else {
      setDone(true);
    }
  };

  const skipToEnd = () => {
    const lastLine = dialog[dialog.length - 1] ?? '';
    setDisplayedText(lastLine);
    setLineIndex(Math.max(0, dialog.length - 1));
    setCharIndex(lastLine.length);
    setDone(true);
  };

  const starter = pickedPetId ? STARTER_SPRITES[pickedPetId] : null;

  return (
    <div
      className="h-[100dvh] w-screen desk-bg flex flex-col items-center justify-between p-4 sm:p-8 relative overflow-hidden"
      onClick={!done ? advance : undefined}
    >
      {/* Top Bar */}
      <div className="w-full max-w-4xl flex items-center justify-between z-20">
        <span
          className="px-2.5 py-1 text-xs font-pixel font-bold border"
          style={{
            backgroundColor: 'var(--ws-paper)',
            borderColor: 'var(--ws-border)',
            color: 'var(--ws-brass)',
          }}
        >
          WordSoul · Field Prologue
        </span>
        <button
          type="button"
          onClick={(e) => {
            e.stopPropagation();
            (onExit ?? skipToEnd)();
          }}
          className="desk-tool px-3 py-1 text-xs font-pixel cursor-pointer"
        >
          {onExit ? t('onboarding.exit') : t('onboarding.skip')}
        </button>
      </div>

      {/* Central Scene: Field Guide Prof. Lexi + Optional Field Atlas Token */}
      <div className="flex-1 flex flex-col items-center justify-center gap-6 z-10 w-full max-w-5xl">
        <div className="flex items-end justify-center gap-6 sm:gap-10 flex-wrap">
          <div className="double-ink p-3 sm:p-4 flex flex-col items-center">
            <img
              className="w-36 h-44 sm:w-44 sm:h-52 object-contain pixel-art"
              src="https://res.cloudinary.com/dqpkxxzaf/image/upload/v1773293216/OakPro_vmy64u.png"
              alt={speakerName}
            />
          </div>

          {showAtlasToken && (
            <div className="book-cover p-4 w-56 sm:w-64 flex flex-col items-center text-center gap-3">
              <div className="w-full border border-[#d97706]/50 p-3 flex flex-col items-center gap-2">
                <div className="flex items-center gap-2">
                  <PixelWaxSealIcon size={24} />
                  <PixelBookIcon size={26} className="text-amber-400" />
                </div>
                <span className="font-pixel text-sm font-bold text-[#fbf7ed]">
                  {t('book.atlas_title')}
                </span>
                {starter && (
                  <div className="flex items-center gap-2 px-2.5 py-1 bg-[#fbf7ed] text-[#1e232c] border border-[#2c231b]">
                    <img
                      src={starter.img}
                      alt={starter.name}
                      className="w-7 h-7 object-contain pixel-art"
                    />
                    <span className="font-pixel text-sm font-bold">{starter.name}</span>
                  </div>
                )}
              </div>
            </div>
          )}
        </div>
      </div>

      {/* Double-Ink Dialogue Plate */}
      <div
        className="relative z-10 w-full max-w-5xl double-ink p-5 sm:p-7 cursor-pointer select-none"
        onClick={(e) => {
          e.stopPropagation();
          advance();
        }}
      >
        <div
          className="inline-block px-3 py-0.5 mb-2 font-pixel text-sm font-bold border"
          style={{
            backgroundColor: 'var(--ws-amber)',
            borderColor: 'var(--ws-border)',
            color: 'var(--ws-amber-ink)',
          }}
        >
          {speakerName}
        </div>

        <p className="font-sans text-base sm:text-lg leading-relaxed min-h-[3.5rem]">
          {displayedText}
          <span className="inline-block w-2 ml-0.5 animate-pulse">|</span>
        </p>

        <div className="mt-4 flex justify-between items-center gap-3">
          <div className="flex gap-1.5">
            {dialog.map((_, i) => (
              <span
                key={i}
                className="block w-2.5 h-2.5 border"
                style={{
                  borderColor: 'var(--ws-border)',
                  backgroundColor: i <= lineIndex ? 'var(--ws-amber)' : 'var(--ws-paper-back)',
                }}
              />
            ))}
          </div>

          {!done ? (
            <span className="font-pixel text-sm animate-pulse" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('onboarding.tap_continue')}
            </span>
          ) : (
            <button
              type="button"
              onClick={(e) => {
                e.stopPropagation();
                onStart();
              }}
              className="pixel-btn-base pixel-btn-amber !min-h-[42px] !py-2 !px-5 text-base"
            >
              <span>{onStartLabel ?? t('onboarding.start_encounter')}</span>
              <PixelArrowIcon direction="right" size={14} />
            </button>
          )}
        </div>
      </div>
    </div>
  );
};

export default PrologueIntro;
