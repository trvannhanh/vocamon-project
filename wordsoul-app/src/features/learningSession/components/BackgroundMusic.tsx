import { useEffect, useRef } from "react";
import { useTranslation } from "react-i18next";
import { PixelSpeakerIcon } from "../../../shared/components/pixel-icons/PixelIcons";

interface BackgroundMusicProps {
  isPlaying: boolean;
  volume: number;
  showRewardAnimation: boolean;
  toggleMusic: () => void;
}

const BackgroundMusic: React.FC<BackgroundMusicProps> = ({
  isPlaying,
  volume,
  showRewardAnimation,
  toggleMusic,
}) => {
  const { t } = useTranslation("learning");
  const audioRef = useRef<HTMLAudioElement | null>(null);

  useEffect(() => {
    if (audioRef.current) {
      if (isPlaying && !showRewardAnimation) {
        audioRef.current.play().catch((err) => console.error("Error playing background music:", err));
      } else {
        audioRef.current.pause();
      }
      audioRef.current.volume = volume;
    }
  }, [isPlaying, volume, showRewardAnimation]);

  return (
    <>
      <button
        type="button"
        onClick={toggleMusic}
        className="desk-tool absolute top-2 lg:top-10 right-6 inline-flex items-center gap-1.5 min-h-[44px] px-3 py-1.5 font-pixel text-xs font-bold z-10 cursor-pointer"
      >
        <PixelSpeakerIcon size={14} style={{ color: isPlaying ? "var(--ws-brass)" : "var(--ws-ink-muted)" }} />
        <span>{isPlaying ? t("music.mute") : t("music.unmute")}</span>
      </button>
      <audio
        ref={audioRef}
        loop
        src="https://res.cloudinary.com/dqpkxxzaf/video/upload/v1758098297/wild-pokemon-battle_oj4ltv.mp3"
      />
    </>
  );
};

export default BackgroundMusic;