import { useState } from "react";
import { motion, AnimatePresence } from "framer-motion";
import { useTranslation } from "react-i18next";
import type { PetDto } from "../../../types/PetDto";
import { translatePetRarity, translatePetType } from "../../../shared/utils/i18nBridge";
import { PixelStarIcon } from "../../../shared/components/pixel-icons/PixelIcons";

interface BuffBadgeProps {
  buffPet: PetDto | null;
  buffName?: string;
  buffDescription?: string;
  buffIcon?: string;
  petXpMultiplier?: number;
  petCatchBonus?: number;
  petHintShield?: boolean;
  petHintShieldConsumed?: boolean;
  petReducePenalty?: boolean;
}

const rarityColors: Record<string, { border: string; accent: string }> = {
  Common: { border: "var(--ws-border)", accent: "var(--ws-ink-muted)" },
  Uncommon: { border: "var(--ws-emerald)", accent: "var(--ws-emerald)" },
  Rare: { border: "var(--ws-soul)", accent: "var(--ws-soul)" },
  Epic: { border: "var(--ws-legendary)", accent: "var(--ws-legendary)" },
  Legendary: { border: "var(--ws-brass)", accent: "var(--ws-brass)" },
};

const typeColors: Record<string, { bg: string; text: string }> = {
  Hearth: { bg: "var(--ws-brass)", text: "var(--ws-text-on-brass)" },
  Flora: { bg: "var(--ws-emerald)", text: "var(--ws-text-on-emerald)" },
  Tide: { bg: "var(--ws-soul)", text: "var(--ws-text-on-soul)" },
  Ember: { bg: "var(--ws-crimson)", text: "var(--ws-text-on-crimson)" },
  Gale: { bg: "var(--ws-soul)", text: "var(--ws-text-on-soul)" },
  Aether: { bg: "var(--ws-legendary)", text: "#fdf8ec" },
  Forge: { bg: "var(--ws-border)", text: "#fdf8ec" },
  Pulse: { bg: "var(--ws-crimson)", text: "var(--ws-text-on-crimson)" },
  Umbra: { bg: "var(--ws-legendary)", text: "#fdf8ec" },
  Chrono: { bg: "var(--ws-amber)", text: "var(--ws-amber-ink)" },
};

const BuffBadge: React.FC<BuffBadgeProps> = ({
  buffPet,
  buffName,
  buffDescription,
  buffIcon,
  petXpMultiplier,
  petCatchBonus,
  petHintShield,
  petHintShieldConsumed = false,
  petReducePenalty,
}) => {
  const { t } = useTranslation("learning");
  const [expanded, setExpanded] = useState(false);

  // Don't render if no buff data at all
  if (!buffName && !buffPet) return null;

  const rarity = buffPet?.rarity ?? "Common";
  const type = buffPet?.type ?? "";
  const colors = rarityColors[rarity] ?? rarityColors["Common"];
  const typeColor = typeColors[type] ?? typeColors["Hearth"];

  const xpBonus = petXpMultiplier && petXpMultiplier > 1
    ? `+${Math.round((petXpMultiplier - 1) * 100)}% XP`
    : null;
  const catchBonus = petCatchBonus && petCatchBonus > 0
    ? t("buff.catch_bonus", { percent: Math.round(petCatchBonus * 100) })
    : null;

  return (
    <div className="absolute top-14 right-3 z-40 font-pixel select-none">
      {/* Collapsed pill — always visible */}
      <motion.button
        onClick={() => setExpanded((v) => !v)}
        className="desk-tool flex items-center gap-2 px-3 py-1 text-xs cursor-pointer"
        whileHover={{ scale: 1.03 }}
        whileTap={{ scale: 0.97 }}
        style={{ imageRendering: "pixelated", borderColor: colors.border }}
      >
        {buffPet?.imageUrl && (
          <img
            src={buffPet.imageUrl}
            alt={buffPet.name}
            className="w-6 h-6 object-contain"
            style={{ imageRendering: "pixelated" }}
          />
        )}
        {buffIcon && <span className="text-sm">{buffIcon}</span>}
        <span className="text-xs uppercase tracking-wider font-bold" style={{ color: colors.accent }}>
          {buffName ?? t("buff.default_name")}
        </span>
        <span className="text-xs" style={{ color: "var(--ws-ink-muted)" }}>
          {expanded ? "▲" : "▼"}
        </span>
      </motion.button>

      {/* Expanded panel */}
      <AnimatePresence>
        {expanded && (
          <motion.div
            className="mt-1.5 w-64 double-ink overflow-hidden"
            initial={{ opacity: 0, y: -8, scaleY: 0.9 }}
            animate={{ opacity: 1, y: 0, scaleY: 1 }}
            exit={{ opacity: 0, y: -8, scaleY: 0.9 }}
            transition={{ duration: 0.15 }}
            style={{ transformOrigin: "top right", borderColor: colors.border }}
          >
            {/* Creature info header */}
            <div
              className="flex items-center gap-3 p-3 border-b-2"
              style={{ borderColor: "var(--ws-border-soft)", backgroundColor: "var(--ws-paper-alt)" }}
            >
              {buffPet?.imageUrl ? (
                <img
                  src={buffPet.imageUrl}
                  alt={buffPet.name}
                  className="w-12 h-12 object-contain border bg-[var(--ws-paper)]"
                  style={{ imageRendering: "pixelated", borderColor: "var(--ws-border-soft)" }}
                />
              ) : (
                <div
                  className="w-12 h-12 border flex items-center justify-center text-xl bg-[var(--ws-paper)]"
                  style={{ borderColor: "var(--ws-border-soft)", color: colors.accent }}
                >
                  {buffIcon ?? <PixelStarIcon size={18} />}
                </div>
              )}

              <div className="flex-1 min-w-0">
                <p className="text-sm font-bold truncate" style={{ color: "var(--ws-ink)" }}>
                  {buffPet?.name ?? t("buff.default_pet_name")}
                </p>

                {/* Type & Rarity badges */}
                <div className="flex gap-1.5 mt-1 flex-wrap">
                  {type && (
                    <span
                      className="text-xs px-2 py-0.5 font-pixel font-bold"
                      style={{ backgroundColor: typeColor.bg, color: typeColor.text }}
                    >
                      {translatePetType(type)}
                    </span>
                  )}
                  <span
                    className="text-xs px-2 py-0.5 font-pixel border"
                    style={{
                      borderColor: colors.border,
                      color: colors.accent,
                      backgroundColor: "var(--ws-paper)",
                    }}
                  >
                    {translatePetRarity(rarity)}
                  </span>
                </div>
              </div>
            </div>

            {/* Buff info body */}
            <div className="p-3 space-y-2">
              <div className="flex items-center gap-2">
                {buffIcon && <span className="text-base">{buffIcon}</span>}
                <span className="text-xs font-pixel uppercase tracking-wider font-bold" style={{ color: colors.accent }}>
                  {buffName}
                </span>
              </div>

              {buffDescription && (
                <p
                  className="text-xs font-noto leading-relaxed border-l-2 pl-2"
                  style={{ borderColor: "var(--ws-border-soft)", color: "var(--ws-ink-muted)" }}
                >
                  {buffDescription}
                </p>
              )}

              {/* Stat pills */}
              <div className="flex flex-wrap gap-1 pt-1">
                {xpBonus && (
                  <span
                    className="text-xs border px-2 py-0.5"
                    style={{
                      borderColor: "var(--ws-brass)",
                      color: "var(--ws-brass)",
                      backgroundColor: "var(--ws-paper-alt)",
                    }}
                  >
                    {xpBonus}
                  </span>
                )}
                {catchBonus && (
                  <span
                    className="text-xs border px-2 py-0.5"
                    style={{
                      borderColor: "var(--ws-soul)",
                      color: "var(--ws-soul)",
                      backgroundColor: "var(--ws-soul-soft)",
                    }}
                  >
                    {catchBonus}
                  </span>
                )}
                {petHintShield && (
                  <span
                    className="text-xs border px-2 py-0.5"
                    style={{
                      borderColor: petHintShieldConsumed ? "var(--ws-border-soft)" : "var(--ws-legendary)",
                      color: petHintShieldConsumed ? "var(--ws-ink-muted)" : "var(--ws-legendary)",
                      backgroundColor: "var(--ws-paper-alt)",
                      opacity: petHintShieldConsumed ? 0.7 : 1,
                    }}
                  >
                    {petHintShieldConsumed ? t("buff.free_hint_used") : t("buff.free_hint")}
                  </span>
                )}
                {petReducePenalty && (
                  <span
                    className="text-xs border px-2 py-0.5"
                    style={{
                      borderColor: "var(--ws-border-soft)",
                      color: "var(--ws-ink-muted)",
                      backgroundColor: "var(--ws-paper-alt)",
                    }}
                  >
                    {t("buff.reduce_penalty")}
                  </span>
                )}
              </div>
            </div>
          </motion.div>
        )}
      </AnimatePresence>
    </div>
  );
};

export default BuffBadge;