export interface PlaySpeechOptions {
  text: string;
  audioUrl?: string | null;
  lang?: string;
  onEnd?: () => void;
}

export const playWordOrSpeech = ({
  text,
  audioUrl,
  lang = 'en-US',
  onEnd,
}: PlaySpeechOptions): void => {
  const speakFallback = () => {
    if (typeof window === 'undefined' || !('speechSynthesis' in window)) {
      onEnd?.();
      return;
    }
    window.speechSynthesis.cancel();
    const utterance = new SpeechSynthesisUtterance(text);
    utterance.lang = lang;
    utterance.onend = () => onEnd?.();
    utterance.onerror = () => onEnd?.();
    window.speechSynthesis.speak(utterance);
  };

  if (audioUrl) {
    const audio = new Audio(audioUrl);
    audio.onended = () => onEnd?.();
    audio.onerror = speakFallback;
    audio.play().catch(speakFallback);
  } else {
    speakFallback();
  }
};
