import React, { useState } from 'react';
import { AppendixPageFrame } from '../shared/components/book-shell';
import {
  SoulButton,
  SoulCard,
  SoulProgressBar,
  SoulBadge,
  SoulTabs,
} from '../shared/components/soul-ui';
import {
  PixelArrowIcon,
  PixelBookIcon,
  PixelFlameIcon,
  PixelHeartIcon,
  PixelMoonIcon,
  PixelSparkleIcon,
  PixelStarIcon,
  PixelSunIcon,
  PixelTrophyIcon,
} from '../shared/components/pixel-icons/PixelIcons';
import { useSettings } from '../store/SettingsContext';
import { translateTheme, translateDifficulty } from '../shared/utils/i18nBridge';

type ShowcaseTab = 'tokens' | 'typography' | 'frames' | 'buttons' | 'components';

const SEMANTIC_SWATCHES = [
  { label: 'Desk', token: '--ws-desk' },
  { label: 'Cover', token: '--ws-cover' },
  { label: 'Paper', token: '--ws-paper' },
  { label: 'Paper Alt', token: '--ws-paper-alt' },
  { label: 'Paper Back', token: '--ws-paper-back' },
  { label: 'Inset', token: '--ws-bg-inset' },
  { label: 'Ink', token: '--ws-ink' },
  { label: 'Ink Muted', token: '--ws-ink-muted' },
  { label: 'Border', token: '--ws-border' },
  { label: 'Brass', token: '--ws-brass' },
  { label: 'Amber', token: '--ws-amber' },
  { label: 'Soul', token: '--ws-soul' },
  { label: 'Emerald', token: '--ws-emerald' },
  { label: 'Crimson', token: '--ws-crimson' },
  { label: 'Legendary', token: '--ws-legendary' },
] as const;

const DesignSystemShowcase: React.FC = () => {
  const { isDarkMode, toggleTheme } = useSettings();
  const [activeTab, setActiveTab] = useState<ShowcaseTab>('tokens');
  const [expProgress, setExpProgress] = useState(65);
  const [hpProgress, setHpProgress] = useState(80);
  const [manaProgress, setManaProgress] = useState(50);
  const [isBtnLoading, setIsBtnLoading] = useState(false);
  const [demoSubTab, setDemoSubTab] = useState('srs');

  const triggerLoading = () => {
    setIsBtnLoading(true);
    setTimeout(() => setIsBtnLoading(false), 1200);
  };

  return (
    <AppendixPageFrame
      title="WordSoul Design System"
      subtitle="Grimoire Book OS — Daylight Parchment & Midnight Grimoire Tokens, Surfaces, and Soul UI Primitives"
      backPath="/home"
      headerActions={
        <div className="flex flex-wrap items-center gap-2">
          <SoulBadge variant="streak" size="sm">
            DEV ONLY
          </SoulBadge>
          <SoulButton
            type="button"
            variant="ghost"
            size="sm"
            onClick={toggleTheme}
            leftIcon={isDarkMode ? <PixelSunIcon size={14} /> : <PixelMoonIcon size={14} />}
          >
            {isDarkMode ? 'Midnight' : 'Daylight'}
          </SoulButton>
        </div>
      }
    >
      <div className="max-w-5xl mx-auto space-y-6 pb-8">
        <SoulTabs
          activeTab={activeTab}
          onChange={(id) => setActiveTab(id as ShowcaseTab)}
          tabs={[
            { id: 'tokens', label: 'Tokens' },
            { id: 'typography', label: 'Typography' },
            { id: 'frames', label: 'Surfaces' },
            { id: 'buttons', label: 'Buttons' },
            { id: 'components', label: 'Primitives' },
          ]}
        />

        {activeTab === 'tokens' && (
          <SoulCard
            variant="raised"
            title="Semantic Dual-Mode Tokens"
            subtitle="All surfaces and accents adapt automatically between Daylight Parchment (:root) and Midnight Grimoire (.dark)."
          >
            <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-5 gap-3">
              {SEMANTIC_SWATCHES.map((swatch) => (
                <div
                  key={swatch.token}
                  className="border-2 p-2 space-y-2"
                  style={{
                    backgroundColor: 'var(--ws-paper-alt)',
                    borderColor: 'var(--ws-border-soft)',
                  }}
                >
                  <div
                    className="h-12 w-full border-2"
                    style={{
                      backgroundColor: `var(${swatch.token})`,
                      borderColor: 'var(--ws-border)',
                    }}
                  />
                  <div>
                    <div className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-ink)' }}>
                      {swatch.label}
                    </div>
                    <div className="font-mono text-[11px] truncate" style={{ color: 'var(--ws-ink-muted)' }}>
                      {swatch.token}
                    </div>
                  </div>
                </div>
              ))}
            </div>
          </SoulCard>
        )}

        {activeTab === 'typography' && (
          <SoulCard
            variant="raised"
            title="Typography Hierarchy (Vietnamese-Complete)"
            subtitle="Chakra Petch for pixel headings, Noto Sans for body copy, JetBrains Mono for metrics, Silkscreen for short Latin/numeric stamps."
          >
            <div className="space-y-4">
              <div className="ledger-box p-4 space-y-1">
                <span className="font-bitmap text-[10px]" style={{ color: 'var(--ws-brass)' }}>
                  FONT-PIXEL · CHAKRA PETCH
                </span>
                <h1 className="font-pixel text-2xl sm:text-3xl font-bold" style={{ color: 'var(--ws-ink)' }}>
                  Hành trình chinh phục Cổ thư Từ vựng
                </h1>
              </div>

              <div className="ledger-box p-4 space-y-1">
                <span className="font-bitmap text-[10px]" style={{ color: 'var(--ws-soul)' }}>
                  FONT-SANS · NOTO SANS
                </span>
                <p className="font-sans text-sm sm:text-base leading-relaxed" style={{ color: 'var(--ws-ink)' }}>
                  Hệ thống lặp lại ngắt quãng SM-2 ghi nhận độ ổn định từng từ vựng và tự động lên lịch ôn tập tối ưu cho trí nhớ dài hạn.
                </p>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div className="ledger-box p-4 space-y-1">
                  <span className="font-bitmap text-[10px]" style={{ color: 'var(--ws-emerald)' }}>
                    FONT-MONO · JETBRAINS MONO
                  </span>
                  <p className="font-mono text-sm" style={{ color: 'var(--ws-ink)' }}>
                    /ˌser.ənˈdɪp.ɪ.ti/ · 94% · 1.8s
                  </p>
                </div>

                <div className="ledger-box p-4 space-y-1">
                  <span className="font-bitmap text-[10px]" style={{ color: 'var(--ws-legendary)' }}>
                    FONT-BITMAP · SILKSCREEN (LATIN/DIGITS ONLY)
                  </span>
                  <p className="font-bitmap text-sm" style={{ color: 'var(--ws-brass)' }}>
                    FOLIO 1 · A · LV.14 · EXP 65/100
                  </p>
                </div>
              </div>
            </div>
          </SoulCard>
        )}

        {activeTab === 'frames' && (
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            <div className="pixel-frame-raised p-4 space-y-1">
              <div className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-brass)' }}>
                .pixel-frame-raised
              </div>
              <p className="font-sans text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                Primary elevated card surface with adaptive bevels and hard drop shadow.
              </p>
            </div>

            <div className="pixel-frame-flat p-4 space-y-1">
              <div className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-soul)' }}>
                .pixel-frame-flat
              </div>
              <p className="font-sans text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                Compact nested block for chips, badges, and metadata panels.
              </p>
            </div>

            <div className="pixel-frame-sunken p-4 space-y-1">
              <div className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-ink)' }}>
                .pixel-frame-sunken
              </div>
              <p className="font-sans text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                Recessed well for text inputs, dioramas, and gauge tracks.
              </p>
            </div>

            <div className="specimen-mount p-4 pt-6 relative space-y-1">
              <span className="washi-tape -top-2 left-4 -rotate-2" aria-hidden="true" />
              <div className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-emerald)' }}>
                .specimen-mount + .washi-tape
              </div>
              <p className="font-sans text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                Field-journal pinned specimen card for creatures and vocabulary decks.
              </p>
            </div>
          </div>
        )}

        {activeTab === 'buttons' && (
          <SoulCard
            variant="raised"
            title="Tactile Pixel Buttons"
            subtitle="All interactive controls preserve sharp 16-bit geometry and 44px mobile touch targets."
          >
            <div className="space-y-4">
              <div className="flex flex-wrap items-center gap-3">
                <SoulButton variant="amber" leftIcon={<PixelFlameIcon size={15} />}>
                  Primary CTA (Amber)
                </SoulButton>
                <SoulButton variant="soul" leftIcon={<PixelBookIcon size={15} />}>
                  Navigation (Soul)
                </SoulButton>
                <SoulButton variant="ghost" rightIcon={<PixelArrowIcon size={12} />}>
                  Secondary (Ghost)
                </SoulButton>
                <SoulButton variant="danger">Danger Action</SoulButton>
              </div>

              <div className="flex flex-wrap items-center gap-3 pt-2 border-t" style={{ borderColor: 'var(--ws-border-soft)' }}>
                <SoulButton variant="amber" size="sm">Small</SoulButton>
                <SoulButton variant="amber" size="md">Medium</SoulButton>
                <SoulButton variant="amber" size="lg">Large</SoulButton>
                <SoulButton variant="soul" isLoading={isBtnLoading} onClick={triggerLoading}>
                  Test Loading State
                </SoulButton>
                <SoulButton variant="amber" disabled>
                  Disabled
                </SoulButton>
              </div>
            </div>
          </SoulCard>
        )}

        {activeTab === 'components' && (
          <div className="space-y-4">
            <SoulCard
              variant="raised"
              notched
              title="Badges & i18n Domain Bridges"
              subtitle="Consistent status indicators and localized theme/difficulty labels."
            >
              <div className="flex flex-wrap items-center gap-2">
                <SoulBadge variant="streak" icon={<PixelFlameIcon size={11} />}>
                  14 DAYS
                </SoulBadge>
                <SoulBadge variant="soul" icon={<PixelSparkleIcon size={11} />}>
                  {translateTheme('Nature')}
                </SoulBadge>
                <SoulBadge variant="medium" icon={<PixelStarIcon size={11} />}>
                  {translateDifficulty('Intermediate')}
                </SoulBadge>
                <SoulBadge variant="success">MASTERED</SoulBadge>
                <SoulBadge variant="struggle">OVERDUE</SoulBadge>
                <SoulBadge variant="legendary" icon={<PixelTrophyIcon size={11} />}>
                  LEGENDARY
                </SoulBadge>
              </div>
            </SoulCard>

            <SoulCard
              variant="raised"
              title="Segmented Vial Gauges"
              subtitle="Interactive HP, EXP, and Mana progress indicators."
            >
              <div className="space-y-4">
                <div className="space-y-1.5">
                  <div className="flex justify-between text-xs font-pixel font-bold">
                    <span className="flex items-center gap-1.5" style={{ color: 'var(--ws-crimson)' }}>
                      <PixelHeartIcon size={12} /> HP
                    </span>
                    <button
                      type="button"
                      className="desk-tool px-2 py-0.5 text-[11px]"
                      onClick={() => setHpProgress((v) => (v >= 100 ? 20 : v + 20))}
                    >
                      +20%
                    </button>
                  </div>
                  <SoulProgressBar value={hpProgress} max={100} type="hp" />
                </div>

                <div className="space-y-1.5">
                  <div className="flex justify-between text-xs font-pixel font-bold">
                    <span style={{ color: 'var(--ws-brass)' }}>EXP</span>
                    <button
                      type="button"
                      className="desk-tool px-2 py-0.5 text-[11px]"
                      onClick={() => setExpProgress((v) => (v >= 100 ? 15 : v + 15))}
                    >
                      +15%
                    </button>
                  </div>
                  <SoulProgressBar value={expProgress} max={100} type="exp" />
                </div>

                <div className="space-y-1.5">
                  <div className="flex justify-between text-xs font-pixel font-bold">
                    <span style={{ color: 'var(--ws-soul)' }}>MANA</span>
                    <button
                      type="button"
                      className="desk-tool px-2 py-0.5 text-[11px]"
                      onClick={() => setManaProgress((v) => (v >= 100 ? 25 : v + 25))}
                    >
                      +25%
                    </button>
                  </div>
                  <SoulProgressBar value={manaProgress} max={100} type="mana" />
                </div>
              </div>
            </SoulCard>

            <SoulCard variant="flat" title="SoulTabs Preview">
              <SoulTabs
                activeTab={demoSubTab}
                onChange={setDemoSubTab}
                tabs={[
                  { id: 'srs', label: 'SRS Log', badge: 12 },
                  { id: 'quests', label: 'Daily Quests', badge: 3 },
                  { id: 'badges', label: 'Medals' },
                ]}
              />
            </SoulCard>
          </div>
        )}
      </div>
    </AppendixPageFrame>
  );
};

export default DesignSystemShowcase;
