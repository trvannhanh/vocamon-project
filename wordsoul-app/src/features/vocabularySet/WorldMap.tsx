import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import worldmap from '../../assets/worldmap.png';
import { PixelElementIcon } from '../../shared/components/pixel-icons/PixelIcons';
import { getNativeAffinitiesForTheme } from '../../shared/utils/biomeAffinities';
import { translatePetType } from '../../shared/utils/i18nBridge';
import { soundEngine } from '../../shared/audio/soundEngine';

interface Hotspot {
  theme: string;
  label: string;
  top: string;
  left: string;
  color: string;
}

/**
 * Full 19-Biome Open Continent Map (zero fog of war, non-linear exploration from Day 1).
 * Every VocabularySetTheme has a dedicated clickable Biome pin matching CONTENT_BIBLE.md §1.2.
 */
const HOTSPOTS: Hotspot[] = [
  // Basic
  { theme: 'DailyLife',     label: 'Hearthlane',         top: '86%', left: '33%', color: '#b45309' },
  { theme: 'Nature',        label: 'Verdant Hollow',     top: '63%', left: '31%', color: '#047857' },
  { theme: 'Food',          label: 'Spicehearth Market', top: '44%', left: '84%', color: '#c2410c' },
  { theme: 'Weather',       label: 'Cloudspire Ridge',   top: '16%', left: '24%', color: '#0369a1' },
  // Intermediate
  { theme: 'Technology',    label: 'Clockwork Spire',    top: '41%', left: '35%', color: '#475569' },
  { theme: 'Travel',        label: 'Wayfarer Crossings', top: '13%', left: '51%', color: '#0e7490' },
  { theme: 'Health',        label: 'Balmwood Sanctuary', top: '72%', left: '58%', color: '#059669' },
  { theme: 'Sports',        label: 'Vigor Grounds',      top: '54%', left: '50%', color: '#b91c1c' },
  // Advanced / Specialized
  { theme: 'Business',      label: 'Gilded Exchange',    top: '46%', left: '15%', color: '#92400e' },
  { theme: 'Science',       label: 'Aether Observatory', top: '74%', left: '72%', color: '#1d4ed8' },
  { theme: 'Art',           label: 'Pigment Atelier',    top: '27%', left: '39%', color: '#be185d' },
  { theme: 'Communication', label: 'Echo Harbor',        top: '60%', left: '84%', color: '#0284c7' },
  // Abstract
  { theme: 'Mystery',       label: 'Veilmarsh Ruins',    top: '36%', left: '72%', color: '#6d28d9' },
  { theme: 'Dark',          label: 'Duskward Alley',     top: '16%', left: '88%', color: '#4c1d95' },
  { theme: 'Academic',      label: 'High Folio Archive', top: '82%', left: '52%', color: '#3730a3' },
  // Special
  { theme: 'Challenge',     label: 'Crucible Summit',    top: '26%', left: '21%', color: '#b45309' },
  { theme: 'TrapWords',     label: 'Riddlemire',         top: '86%', left: '82%', color: '#7e22ce' },
  { theme: 'System',        label: 'Sovereign Axis',     top: '23%', left: '63%', color: '#a16207' },
  // Artificial / User Custom
  { theme: 'Custom',        label: 'Open Folio',         top: '68%', left: '16%', color: '#8c7258' },
];

interface WorldMapProps {
  activeTheme: string | null;
  onSelect: (theme: string | null) => void;
}

const WorldMap: React.FC<WorldMapProps> = ({ activeTheme, onSelect }) => {
  const { t } = useTranslation('vocabulary');
  const [hoveredTheme, setHoveredTheme] = useState<string | null>(null);

  const handleClick = (theme: string) => {
    soundEngine.playSfx('sfx_ui_tap');
    onSelect(activeTheme === theme ? null : theme);
  };

  const getRegionName = (theme: string, fallback: string) =>
    t(`world_map.regions.${theme}`, { defaultValue: fallback });

  const activeSpot = activeTheme ? HOTSPOTS.find((h) => h.theme === activeTheme) : null;
  const activeAffinities = activeTheme ? getNativeAffinitiesForTheme(activeTheme) : [];

  return (
    <div className="w-full min-w-0 overflow-hidden mb-1 md:mb-6">
      {/* Map label & Selected Biome Soulkin Affinities */}
      <div
        className={`${
          activeTheme ? 'flex' : 'hidden md:flex'
        } flex-wrap items-center justify-between gap-1.5 md:gap-2 mb-1.5 md:mb-3`}
      >
        <div className="flex items-center flex-wrap gap-1.5 md:gap-2">
          <span className="hidden md:inline font-pixel text-sm font-bold" style={{ color: 'var(--ws-ink)' }}>
            {t('world_map.title')}
          </span>
          {activeTheme && activeSpot && (
            <>
              <span
                className="text-xs px-2 py-0.5 font-semibold border"
                style={{
                  backgroundColor: `${activeSpot.color}22`,
                  color: 'var(--ws-ink)',
                  borderColor: activeSpot.color,
                }}
              >
                {getRegionName(activeTheme, activeSpot.label)}
              </span>
              <span className="inline-flex items-center gap-1">
                {activeAffinities.map((aff) => (
                  <span
                    key={aff}
                    className="inline-flex items-center gap-1 px-1.5 py-0.5 text-[11px] font-pixel border"
                    style={{
                      backgroundColor: 'var(--ws-paper-alt)',
                      borderColor: 'var(--ws-border-soft)',
                      color: 'var(--ws-ink-muted)',
                    }}
                  >
                    <PixelElementIcon type={aff} size={11} />
                    {translatePetType(aff)}
                  </span>
                ))}
              </span>
            </>
          )}
        </div>
        {activeTheme && (
          <button
            type="button"
            onClick={() => onSelect(null)}
            className="text-xs font-pixel px-2 py-0.5 border cursor-pointer"
            style={{
              borderColor: 'var(--ws-border-soft)',
              color: 'var(--ws-ink-muted)',
              backgroundColor: 'var(--ws-paper-alt)',
            }}
          >
            {t('world_map.clear')}
          </button>
        )}
      </div>

      {/* Open Continent Map container (zero fog of war; aspect-ratio locked so hotspots align accurately) */}
      <div
        className="relative w-full max-w-[300px] sm:max-w-[360px] md:max-w-none mx-auto overflow-hidden border-2 double-ink"
        style={{ aspectRatio: '1050 / 640', borderColor: 'var(--ws-border)' }}
      >
        <img
          src={worldmap}
          alt="WordSoul Parallel Realm Continent Map"
          className="w-full h-full object-cover select-none"
          draggable={false}
        />

        {/* All 19 Open Biome Hotspots */}
        {HOTSPOTS.map((spot) => {
          const isActive = activeTheme === spot.theme;
          const isHovered = hoveredTheme === spot.theme;
          const nativeAffinities = getNativeAffinitiesForTheme(spot.theme);

          return (
            <button
              key={spot.theme}
              type="button"
              onClick={() => handleClick(spot.theme)}
              onMouseEnter={() => setHoveredTheme(spot.theme)}
              onMouseLeave={() => setHoveredTheme(null)}
              className="absolute transform -translate-x-1/2 -translate-y-1/2 transition-all duration-200 group cursor-pointer"
              style={{ top: spot.top, left: spot.left }}
              title={getRegionName(spot.theme, spot.label)}
            >
              {isActive && (
                <span
                  className="absolute inset-0 rotate-45 border-2 animate-pulse"
                  style={{ borderColor: spot.color, transform: 'scale(1.5) rotate(45deg)' }}
                />
              )}

              <span
                className="relative flex items-center justify-center rotate-45 transition-all duration-200 border-2"
                style={{
                  width: isActive || isHovered ? '16px' : '11px',
                  height: isActive || isHovered ? '16px' : '11px',
                  backgroundColor: spot.color,
                  borderColor: '#ffffff',
                  boxShadow: isActive
                    ? '2px 2px 0 0 rgba(0,0,0,0.4)'
                    : '1px 1px 0 0 rgba(0,0,0,0.3)',
                }}
              />

              {isHovered && (
                <span
                  className="absolute z-20 bottom-full mb-2 left-1/2 -translate-x-1/2 whitespace-nowrap text-white text-xs font-bold px-2.5 py-1 border border-white/40 shadow-lg pointer-events-none"
                  style={{ backgroundColor: `${spot.color}f0` }}
                >
                  <span className="block">{getRegionName(spot.theme, spot.label)}</span>
                  <span className="block text-[10px] text-white/85 font-normal">
                    {nativeAffinities.map((aff) => translatePetType(aff)).join(' · ')}
                  </span>
                </span>
              )}
            </button>
          );
        })}
      </div>

      {/* Mobile: scrollable open Biome chips */}
      <div className="flex gap-1.5 mt-2 w-full max-w-full overflow-x-auto pb-1 md:hidden">
        {HOTSPOTS.map((spot) => {
          const isSelected = activeTheme === spot.theme;
          return (
            <button
              key={spot.theme}
              type="button"
              onClick={() => handleClick(spot.theme)}
              className="flex-shrink-0 inline-flex items-center gap-1.5 text-xs px-2.5 py-1.5 min-h-[34px] font-pixel font-semibold border cursor-pointer transition-colors"
              style={{
                backgroundColor: isSelected ? 'var(--ws-paper)' : 'var(--ws-paper-alt)',
                color: 'var(--ws-ink)',
                borderColor: isSelected ? 'var(--ws-border)' : 'var(--ws-border-soft)',
                boxShadow: isSelected ? `inset 0 -3px 0 0 ${spot.color}` : 'none',
              }}
            >
              <span
                aria-hidden="true"
                className="w-2 h-2 shrink-0 border border-black/30"
                style={{ backgroundColor: spot.color }}
              />
              <span>{getRegionName(spot.theme, spot.label)}</span>
            </button>
          );
        })}
      </div>
    </div>
  );
};

export default WorldMap;
export { HOTSPOTS };
