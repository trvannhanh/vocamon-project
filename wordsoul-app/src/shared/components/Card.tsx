import { useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { PixelBookIcon, PixelCloseIcon } from "./pixel-icons/PixelIcons";

interface CardProps {
  title: string;
  description: string;
  theme: string;
  difficultyLevel: string;
  image: string;
  vocabularySetid: number;
  isPublic: boolean;
  isOwned: boolean;
  createdByUsername: string;
  onDelete?: () => void;
}

const Card: React.FC<CardProps> = ({
  title,
  description,
  theme,
  difficultyLevel,
  image,
  vocabularySetid,
  createdByUsername,
  isOwned,
  onDelete,
}) => {
  const { t } = useTranslation(["vocabulary", "common"]);
  const [isPeeling, setIsPeeling] = useState(false);

  const handleDeleteClick = (e: React.MouseEvent) => {
    e.preventDefault();
    e.stopPropagation();
    if (isPeeling) return;
    setIsPeeling(true);
    setTimeout(() => onDelete?.(), 360);
  };

  const themeLabel = t(`vocabulary:themes.${theme}`, { defaultValue: theme });
  const diffLabel = t(`vocabulary:difficulties.${difficultyLevel}`, { defaultValue: difficultyLevel });

  return (
    <div
      className="specimen-mount relative h-full flex flex-col transition-transform duration-150 hover:-translate-y-0.5"
      style={{
        animation: isPeeling ? "peelOut 0.36s ease-in forwards" : undefined,
      }}
    >
      {isOwned && onDelete && (
        <button
          type="button"
          onClick={handleDeleteClick}
          title={t("common:buttons.delete")}
          className="absolute top-2 right-2 z-10 w-7 h-7 flex items-center justify-center border-2 cursor-pointer transition-colors"
          style={{
            backgroundColor: "var(--ws-paper)",
            borderColor: "var(--ws-crimson)",
            color: "var(--ws-crimson)",
          }}
        >
          <PixelCloseIcon size={12} />
        </button>
      )}

      <Link
        to={`/vocabularySet/${vocabularySetid}`}
        className="custom-cursor flex flex-col flex-1 no-underline"
        style={{ color: "var(--ws-ink)" }}
      >
        {image ? (
          <div
            className="w-full h-32 overflow-hidden border-b-2 shrink-0"
            style={{
              backgroundColor: "var(--ws-paper-back)",
              borderColor: "var(--ws-border-color)",
            }}
          >
            <img className="w-full h-full object-cover" src={image} alt={title} />
          </div>
        ) : (
          <div
            className="w-full h-24 border-b-2 flex flex-col items-center justify-center gap-1 font-pixel text-xs shrink-0"
            style={{
              backgroundColor: "var(--ws-paper-alt)",
              borderColor: "var(--ws-border-color)",
              color: "var(--ws-brass)",
            }}
          >
            <PixelBookIcon size={20} />
            <span>{themeLabel}</span>
          </div>
        )}

        <div className="p-3.5 flex flex-col flex-1 gap-2">
          <div className="flex items-start justify-between gap-2">
            <h2 className="text-base sm:text-lg font-pixel font-bold leading-snug line-clamp-1">
              {title}
            </h2>
            <span
              className="text-[11px] font-pixel px-2 py-0.5 border shrink-0"
              style={{
                backgroundColor: "var(--ws-paper-alt)",
                borderColor: "var(--ws-border-soft)",
                color: "var(--ws-ink-muted)",
              }}
            >
              {createdByUsername || "System"}
            </span>
          </div>

          <p
            className="text-sm line-clamp-2 flex-1 leading-relaxed"
            style={{ color: "var(--ws-ink-muted)" }}
          >
            {description || t("vocabulary:no_description")}
          </p>

          <div className="flex flex-wrap gap-1.5 justify-end pt-1">
            <span
              className="text-xs font-pixel px-2 py-0.5 border"
              style={{
                backgroundColor: "var(--ws-soul-soft)",
                borderColor: "var(--ws-soul)",
                color: "var(--ws-soul)",
              }}
            >
              {themeLabel}
            </span>
            <span
              className="text-xs font-pixel px-2 py-0.5 border"
              style={{
                backgroundColor: "var(--ws-paper-alt)",
                borderColor: "var(--ws-border-soft)",
                color: "var(--ws-brass)",
              }}
            >
              {diffLabel}
            </span>
          </div>
        </div>
      </Link>

      <style>{`
        @keyframes peelOut {
          0%   { opacity: 1; transform: scale(1); }
          100% { opacity: 0; transform: scale(0.88); }
        }
      `}</style>
    </div>
  );
};

export default Card;
