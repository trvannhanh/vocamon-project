import { useState } from 'react';
import { motion } from 'framer-motion';
import { useTranslation } from 'react-i18next';
import { PixelCheckIcon, PixelElementIcon, PixelWaxSealIcon } from '../../shared/components/pixel-icons/PixelIcons';
import { QuillitPixelSprite } from './QuillitPixelSprite';
import { translatePetRarity, translatePetType } from '../../shared/utils/i18nBridge';
import { soundEngine } from '../../shared/audio/soundEngine';

interface FirstPactSealProps {
  onSealed: () => void;
}

/**
 * Replaces the legacy 1-of-3 StarterPicker.
 * Seals the opening pact with Quillit — the learner's first bonded Soulkin & guide.
 */
const FirstPactSeal: React.FC<FirstPactSealProps> = ({ onSealed }) => {
  const { t, i18n } = useTranslation(['common', 'pets']);
  const isEn = i18n.language?.startsWith('en');
  const [sealed, setSealed] = useState(false);

  const handleSeal = () => {
    if (sealed) return;
    setSealed(true);
    soundEngine.playSfx('sfx_pact_success');
    setTimeout(() => onSealed(), 450);
  };

  return (
    <div className="h-[100dvh] w-screen desk-bg flex flex-col items-center justify-center p-4 sm:p-8 overflow-y-auto">
      <div className="w-full max-w-2xl">
        {/* Header */}
        <div className="text-center mb-6">
          <span
            className="inline-block px-3 py-0.5 text-xs font-pixel font-bold border mb-2"
            style={{
              backgroundColor: 'var(--ws-paper)',
              borderColor: 'var(--ws-border)',
              color: 'var(--ws-brass)',
            }}
          >
            {t('common:onboarding.pact_eyebrow')}
          </span>
          <h2 className="font-pixel text-2xl sm:text-3xl font-bold mb-1">
            {t('common:onboarding.starter_title')}
          </h2>
          <p className="font-sans text-sm sm:text-base" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('common:onboarding.starter_subtitle')}
          </p>
        </div>

        {/* Quillit Pact Card */}
        <motion.div
          initial={{ opacity: 0, y: 12 }}
          animate={{ opacity: 1, y: 0 }}
          className="double-ink p-6 sm:p-8 flex flex-col sm:flex-row items-center gap-6"
          style={{
            borderColor: sealed ? 'var(--ws-amber)' : 'var(--ws-border)',
            boxShadow: sealed ? '0 0 0 3px var(--ws-amber)' : undefined,
          }}
        >
          <div
            className="w-36 h-36 sm:w-40 sm:h-40 shrink-0 flex items-center justify-center border-2"
            style={{
              backgroundColor: 'var(--ws-paper-alt)',
              borderColor: 'var(--ws-border-soft)',
            }}
          >
            <QuillitPixelSprite size={128} />
          </div>

          <div className="flex-1 text-center sm:text-left">
            <div className="flex items-center justify-center sm:justify-start gap-2 flex-wrap mb-2">
              <h3 className="font-pixel text-2xl font-bold">Quillit</h3>
              <span
                className="inline-flex items-center gap-1 px-2 py-0.5 text-xs font-pixel font-bold border"
                style={{
                  backgroundColor: 'var(--ws-paper-alt)',
                  borderColor: 'var(--ws-brass)',
                  color: 'var(--ws-brass)',
                }}
              >
                <PixelElementIcon type="Hearth" size={14} />
                {translatePetType('Hearth')}
              </span>
              <span
                className="px-2 py-0.5 text-xs font-pixel font-bold border"
                style={{
                  backgroundColor: 'var(--ws-paper-alt)',
                  borderColor: 'var(--ws-emerald)',
                  color: 'var(--ws-emerald)',
                }}
              >
                {translatePetRarity('Uncommon')}
              </span>
            </div>

            <p className="font-sans text-sm sm:text-base leading-relaxed mb-4" style={{ color: 'var(--ws-ink)' }}>
              {isEn
                ? "A small ink-feathered owl tucked inside the Grimoire's first folio, waking whenever its keeper truly learns a new word."
                : 'Chú cú mực nhỏ ẩn mình trên trang đầu cuốn Grimoire, thức giấc mỗi khi chủ nhân nghiêm túc ghi nhớ một từ mới.'}
            </p>

            <div
              className="px-3 py-2 border text-xs font-sans mb-5"
              style={{
                backgroundColor: 'var(--ws-paper-back)',
                borderColor: 'var(--ws-border-soft)',
                color: 'var(--ws-ink-muted)',
              }}
            >
              {isEn
                ? 'Kindred Warmth · +6% Study XP & accompanies you across every open Biome on the continent.'
                : 'Kindred Warmth · +6% XP mỗi phiên học & đồng hành cùng bạn trên mọi vùng đất mở của lục địa.'}
            </div>

            <button
              type="button"
              onClick={handleSeal}
              disabled={sealed}
              className="w-full sm:w-auto inline-flex items-center justify-center gap-2 px-6 py-2.5 font-pixel text-sm font-bold border-2 cursor-pointer transition-transform active:translate-y-0.5 disabled:opacity-80"
              style={{
                backgroundColor: sealed ? 'var(--ws-emerald)' : 'var(--ws-amber)',
                borderColor: 'var(--ws-border)',
                color: sealed ? '#fbf7ed' : 'var(--ws-amber-ink)',
              }}
            >
              {sealed ? <PixelCheckIcon size={16} /> : <PixelWaxSealIcon size={16} />}
              <span>
                {sealed
                  ? t('common:onboarding.pact_sealed_btn')
                  : t('common:onboarding.pact_seal_btn')}
              </span>
            </button>
          </div>
        </motion.div>
      </div>
    </div>
  );
};

export default FirstPactSeal;
