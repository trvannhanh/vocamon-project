import { useEffect, useRef } from "react";
import { useTranslation } from "react-i18next";

interface LoadingScreenProps {
  disableAudio?: boolean;
}

const LoadingScreen: React.FC<LoadingScreenProps> = ({ disableAudio = false }) => {
  const { t } = useTranslation("learning");
  const audioRef = useRef<HTMLAudioElement>(null);

  useEffect(() => {
    if (audioRef.current && !disableAudio) {
      audioRef.current.play().catch(() => {
        // Autoplay can be blocked until the user interacts with the page.
      });
    }
  }, [disableAudio]);

  return (
    <div className="fixed inset-0 z-50 desk-bg flex flex-col items-center justify-center p-4 font-pixel">
      {/* Audio element for battle intro sound */}
      <audio
        ref={audioRef}
        src="https://res.cloudinary.com/dqpkxxzaf/video/upload/v1759229095/tmpq91k5v_6_cz3e3l.mp3"
      />

      <div className="double-ink rounded-lg p-8 sm:p-10 flex flex-col items-center max-w-sm w-full text-center">
        {/* Creature sprite */}
        <img
          src="https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759229729/wooper-pokemon_xn87cu.gif"
          alt={t("loading.alt")}
          className="w-36 h-36 sm:w-44 sm:h-44 object-contain pixel-art mb-6"
        />

        {/* Spinner */}
        <div
          className="w-12 h-12 border-4 border-dashed rounded-full animate-spin mb-4"
          style={{ borderColor: "var(--ws-soul)" }}
        />

        {/* Loading text */}
        <p className="text-base sm:text-lg tracking-wider" style={{ color: "var(--ws-ink)" }}>
          {t("loading.message")}
        </p>
      </div>
    </div>
  );
};

export default LoadingScreen;
