import { useEffect, useRef, useState } from "react";
import { motion } from "framer-motion";
import { useTranslation } from "react-i18next";
import type { QuizQuestionDto } from "../../../types/LearningSessionDto";
import { QuestionPhaseEnum, QuestionTypeEnum, QuestionVariantEnum } from "../../../types/LearningSessionDto";
import { PixelStarIcon } from "../../../shared/components/pixel-icons/PixelIcons";

interface GameScreenProps {
  question: QuizQuestionDto | null;
  loading: boolean;
  error: string | null;
  mode?: "learning" | "review";
}

const ContextSentence: React.FC<{ sentence: string }> = ({ sentence }) => {
  const parts = sentence.split("___");
  return (
    <p
      className="text-lg sm:text-xl font-noto font-medium leading-relaxed text-center px-4"
      style={{ color: "var(--ws-ink)" }}
    >
      {parts.map((part, i) => (
        <span key={i}>
          {part}
          {i < parts.length - 1 && (
            <span
              className="px-2 py-0.5 font-pixel font-bold border-2 mx-1"
              style={{
                color: "var(--ws-brass)",
                backgroundColor: "var(--ws-paper-alt)",
                borderColor: "var(--ws-brass)",
              }}
            >
              ___
            </span>
          )}
        </span>
      ))}
    </p>
  );
};

const TypeBadge: React.FC<{ label: string; variant: "green" | "blue" | "purple" | "gray" }> = ({ label, variant }) => {
  const styles: Record<"green" | "blue" | "purple" | "gray", { color: string; borderColor: string }> = {
    green: { color: "var(--ws-emerald)", borderColor: "var(--ws-emerald)" },
    blue: { color: "var(--ws-soul)", borderColor: "var(--ws-soul)" },
    purple: { color: "var(--ws-legendary)", borderColor: "var(--ws-legendary)" },
    gray: { color: "var(--ws-ink-muted)", borderColor: "var(--ws-border-soft)" },
  };
  return (
    <span
      className="text-xs font-pixel font-bold px-3 py-0.5 border-2 uppercase tracking-widest"
      style={{
        color: styles[variant].color,
        borderColor: styles[variant].borderColor,
        backgroundColor: "var(--ws-paper-alt)",
      }}
    >
      {label}
    </span>
  );
};

const MetaRow: React.FC<{ pronunciation?: string; partOfSpeech?: string }> = ({ pronunciation, partOfSpeech }) => {
  if (!pronunciation && !partOfSpeech) return null;
  return (
    <div className="flex items-center gap-2.5 flex-wrap justify-center">
      {pronunciation && (
        <span
          className="text-xs font-mono border px-2 py-0.5"
          style={{
            color: "var(--ws-soul)",
            borderColor: "var(--ws-soul)",
            backgroundColor: "var(--ws-soul-soft)",
          }}
        >
          /{pronunciation}/
        </span>
      )}
      {partOfSpeech && (
        <span
          className="text-xs font-pixel border px-2 py-0.5"
          style={{
            color: "var(--ws-brass)",
            borderColor: "var(--ws-brass)",
            backgroundColor: "var(--ws-paper-alt)",
          }}
        >
          {partOfSpeech}
        </span>
      )}
    </div>
  );
};

const GameScreen: React.FC<GameScreenProps> = ({ question, loading, error }) => {
  const { t } = useTranslation("learning");
  const sampleAudioRef = useRef<HTMLAudioElement | null>(null);
  const [isPlayingSample, setIsPlayingSample] = useState(false);

  useEffect(() => {
    setIsPlayingSample(false);
    if (sampleAudioRef.current) {
      sampleAudioRef.current.pause();
      sampleAudioRef.current = null;
    }
    return () => {
      if (sampleAudioRef.current) {
        sampleAudioRef.current.pause();
        sampleAudioRef.current = null;
      }
    };
  }, [question]);

  const handlePlaySample = (url?: string) => {
    if (!url || isPlayingSample) return;
    const audio = new Audio(url);
    sampleAudioRef.current = audio;
    setIsPlayingSample(true);
    audio.onended = () => setIsPlayingSample(false);
    audio.onerror = () => setIsPlayingSample(false);
    audio.play().catch(() => setIsPlayingSample(false));
  };

  if (loading) {
    return (
      <div className="font-pixel text-sm animate-pulse" style={{ color: "var(--ws-ink-muted)" }}>
        {t("game.loading_question")}
      </div>
    );
  }
  if (error) {
    return (
      <div className="font-pixel text-sm" style={{ color: "var(--ws-crimson)" }}>
        {error}
      </div>
    );
  }
  if (!question) {
    return (
      <div className="font-pixel text-sm" style={{ color: "var(--ws-ink)" }}>
        {t("answer.session_completed")}
      </div>
    );
  }

  const { questionType, questionPrompt, word, meaning, pronunciation, partOfSpeech, imageUrl, phase, variant } = question;

  // ── MultipleChoice ────────────────────────────────────────────────
  if (questionType === QuestionTypeEnum.MultipleChoice) {
    return (
      <motion.div
        className="relative w-full h-full flex flex-col items-center justify-center gap-3 px-6"
        initial={{ opacity: 0, y: 8 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.3 }}
        key={word + "mc"}
      >
        <TypeBadge
          label={
            phase === QuestionPhaseEnum.BonusChallenge || question.isBonusChallenge
              ? t("game.bonus_challenge_label")
              : phase === QuestionPhaseEnum.PreTest
              ? t("game.pre_test_label")
              : variant === QuestionVariantEnum.MeaningFromWord
              ? t("game.choose_meaning_label")
              : phase === QuestionPhaseEnum.Recognition
              ? t("game.recognition_label")
              : t("game.choose_word_label")
          }
          variant={
            phase === QuestionPhaseEnum.BonusChallenge || question.isBonusChallenge
              ? "purple"
              : phase === QuestionPhaseEnum.PreTest
              ? "purple"
              : variant === QuestionVariantEnum.MeaningFromWord
              ? "blue"
              : "green"
          }
        />
        {(phase === QuestionPhaseEnum.BonusChallenge || question.isBonusChallenge) && (
          <motion.div
            initial={{ scale: 0.9, opacity: 0 }}
            animate={{ scale: 1, opacity: 1 }}
            className="inline-flex items-center gap-1.5 text-xs font-pixel px-3 py-1 bg-[var(--ws-paper-alt)] border-2 border-[var(--ws-brass)] text-[var(--ws-brass)]"
          >
            <PixelStarIcon size={12} />
            <span>{t("game.bonus_challenge_desc")}</span>
          </motion.div>
        )}

        {/* Decorative divider */}
        <div className="w-20 h-px" style={{ backgroundColor: "var(--ws-border-soft)" }} />

        {/* Meaning — the actual question */}
        <p className="font-pixel text-2xl sm:text-3xl font-bold text-center leading-snug max-w-md" style={{ color: "var(--ws-ink)" }}>
          {questionPrompt ?? meaning}
        </p>

        <MetaRow pronunciation={pronunciation} partOfSpeech={partOfSpeech} />

        {imageUrl && (
          <motion.img
            src={imageUrl}
            alt={word}
            className="w-16 h-16 object-contain mx-auto border-2 p-1 bg-[var(--ws-paper-alt)]"
            style={{ borderColor: "var(--ws-border-soft)" }}
            initial={{ scale: 0.8, opacity: 0 }}
            animate={{ scale: 1, opacity: 1 }}
            transition={{ delay: 0.15 }}
          />
        )}
      </motion.div>
    );
  }

  // ── FillInBlank ───────────────────────────────────────────────────
  if (questionType === QuestionTypeEnum.FillInBlank) {
    const isRecallWithoutAudio = variant === QuestionVariantEnum.RecallFromMeaning;
    const isRecallWithoutSpeaking = variant === QuestionVariantEnum.TypeInsteadOfSpeaking;
    const isFallbackRecall = isRecallWithoutAudio || isRecallWithoutSpeaking;
    return (
      <motion.div
        className="relative w-full h-full flex flex-col items-center justify-center gap-3 px-6"
        initial={{ opacity: 0, y: 8 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.3 }}
        key={(word ?? String(question.vocabularyId)) + (variant ?? "") + "fib"}
      >
        <TypeBadge
          label={
            isRecallWithoutSpeaking
              ? t("game.recall_without_speaking_label")
              : isRecallWithoutAudio
              ? phase === QuestionPhaseEnum.CorrectiveRecall
                ? t("game.corrective_recall_label")
                : t("game.recall_without_audio_label")
              : phase === QuestionPhaseEnum.InitialRecall
              ? t("game.initial_recall_label")
              : phase === QuestionPhaseEnum.CorrectiveRecall
              ? t("game.corrective_recall_label")
              : t("game.fill_blank_label")
          }
          variant={isFallbackRecall ? "purple" : "blue"}
        />

        <div className="w-20 h-px" style={{ backgroundColor: "var(--ws-border-soft)" }} />

        {isFallbackRecall ? (
          <div className="flex flex-col items-center gap-2 max-w-md">
            <p className="font-pixel text-2xl sm:text-3xl font-bold text-center" style={{ color: "var(--ws-ink)" }}>
              {meaning}
            </p>
            {questionPrompt && <ContextSentence sentence={questionPrompt} />}
          </div>
        ) : questionPrompt ? (
          <ContextSentence sentence={questionPrompt} />
        ) : (
          <p className="font-pixel text-2xl font-bold text-center" style={{ color: "var(--ws-ink)" }}>
            {meaning}
          </p>
        )}

        <MetaRow pronunciation={pronunciation} partOfSpeech={partOfSpeech} />

        {imageUrl && (
          <motion.img
            src={imageUrl}
            alt={word}
            className="w-16 h-16 object-contain mx-auto border-2 p-1 bg-[var(--ws-paper-alt)]"
            style={{ borderColor: "var(--ws-border-soft)" }}
            initial={{ scale: 0.8, opacity: 0 }}
            animate={{ scale: 1, opacity: 1 }}
            transition={{ delay: 0.15 }}
          />
        )}
      </motion.div>
    );
  }

  // ── Flashcard ─────────────────────────────────────────────────────
  if (questionType === QuestionTypeEnum.Flashcard) {
    return (
      <motion.div
        className="relative w-full h-full flex flex-col items-center justify-center gap-3 px-6"
        initial={{ opacity: 0, scale: 0.97 }}
        animate={{ opacity: 1, scale: 1 }}
        transition={{ duration: 0.35 }}
        key={word + "fc"}
      >
        <TypeBadge
          label={phase === QuestionPhaseEnum.Feedback ? t("game.feedback_label") : t("game.learn_new_label")}
          variant="gray"
        />

        <div className="w-20 h-px" style={{ backgroundColor: "var(--ws-border-soft)" }} />

        {/* Word front-and-center */}
        <h2 className="text-4xl sm:text-5xl font-pixel font-bold text-center tracking-wide" style={{ color: "var(--ws-ink)" }}>
          {word}
        </h2>

        {/* Meaning with parchment ledger background */}
        <div className="ledger-box px-4 py-2 max-w-sm text-center">
          <h3 className="text-lg font-noto font-medium" style={{ color: "var(--ws-ink)" }}>
            {meaning}
          </h3>
        </div>

        <MetaRow pronunciation={pronunciation} partOfSpeech={partOfSpeech} />

        {imageUrl && (
          <motion.img
            src={imageUrl}
            alt={word}
            className="w-20 h-20 object-contain mx-auto border-2 p-1 bg-[var(--ws-paper-alt)] mt-1"
            style={{ borderColor: "var(--ws-border-soft)" }}
            initial={{ scale: 0.8, opacity: 0 }}
            animate={{ scale: 1, opacity: 1 }}
            transition={{ delay: 0.2 }}
          />
        )}
      </motion.div>
    );
  }

  // ── Speaking ──────────────────────────────────────────────────────
  if (questionType === QuestionTypeEnum.Speaking) {
    return (
      <motion.div
        className="relative w-full h-full flex flex-col items-center justify-center gap-2.5 px-6"
        initial={{ opacity: 0, y: 8 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.3 }}
        key={(word ?? String(question.vocabularyId)) + "spk"}
      >
        <TypeBadge
          label={
            phase === QuestionPhaseEnum.InitialRecall
              ? t("game.initial_recall_speaking_label")
              : t("game.speaking_label")
          }
          variant="purple"
        />

        <div className="w-20 h-px" style={{ backgroundColor: "var(--ws-border-soft)" }} />

        <h2 className="text-3xl sm:text-4xl font-pixel font-bold text-center tracking-wide" style={{ color: "var(--ws-ink)" }}>
          {word}
        </h2>

        {meaning && (
          <p className="text-base font-noto font-medium text-center" style={{ color: "var(--ws-ink-muted)" }}>
            {meaning}
          </p>
        )}

        <MetaRow pronunciation={pronunciation} partOfSpeech={partOfSpeech} />

        {question.pronunciationUrl && (
          <button
            type="button"
            disabled={isPlayingSample}
            onClick={() => handlePlaySample(question.pronunciationUrl)}
            className="desk-tool px-3 py-1 font-pixel text-xs font-bold disabled:opacity-50 cursor-pointer"
          >
            {isPlayingSample ? t("answer.playing_audio") : t("game.speaking_play_sample")}
          </button>
        )}

        {imageUrl && (
          <motion.img
            src={imageUrl}
            alt={word}
            className="w-16 h-16 object-contain mx-auto border-2 p-1 bg-[var(--ws-paper-alt)]"
            style={{ borderColor: "var(--ws-border-soft)" }}
            initial={{ scale: 0.8, opacity: 0 }}
            animate={{ scale: 1, opacity: 1 }}
            transition={{ delay: 0.15 }}
          />
        )}

        <p className="text-xs font-noto text-center" style={{ color: "var(--ws-ink-muted)" }}>
          {t("game.speaking_instruction")}
        </p>
      </motion.div>
    );
  }

  // ── Listening ─────────────────────────────────────────────────────
  return (
    <motion.div
      className="relative w-full h-full flex flex-col items-center justify-center gap-3 px-6"
      initial={{ opacity: 0, y: 8 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.3 }}
      key={word + "ls"}
    >
      <TypeBadge
        label={
          phase === QuestionPhaseEnum.CorrectiveRecall
            ? t("game.corrective_recall_label")
            : phase === QuestionPhaseEnum.InitialRecall
            ? t("game.initial_recall_listening_label")
            : t("game.listening_label")
        }
        variant="purple"
      />

      <div className="w-20 h-px" style={{ backgroundColor: "var(--ws-border-soft)" }} />

      {/* Visual hint: sound waves icon */}
      <div className="flex items-end gap-1 h-8">
        {[3, 5, 7, 5, 3].map((h, i) => (
          <motion.div
            key={i}
            className="w-1.5"
            style={{ height: `${h * 4}px`, backgroundColor: "var(--ws-soul)" }}
            animate={{ scaleY: [1, 1.5, 1] }}
            transition={{ duration: 0.8, repeat: Infinity, delay: i * 0.12 }}
          />
        ))}
      </div>

      {partOfSpeech && (
        <span
          className="text-xs font-pixel border px-2 py-0.5"
          style={{
            color: "var(--ws-brass)",
            borderColor: "var(--ws-brass)",
            backgroundColor: "var(--ws-paper-alt)",
          }}
        >
          {partOfSpeech}
        </span>
      )}

      {imageUrl && (
        <motion.img
          src={imageUrl}
          alt={word}
          className="w-20 h-20 object-contain mx-auto border-2 p-1 bg-[var(--ws-paper-alt)]"
          style={{ borderColor: "var(--ws-border-soft)" }}
          initial={{ scale: 0.8, opacity: 0 }}
          animate={{ scale: 1, opacity: 1 }}
          transition={{ delay: 0.15 }}
        />
      )}

      <p className="text-xs font-noto text-center" style={{ color: "var(--ws-ink-muted)" }}>
        {t("game.listening_instruction")}
      </p>
    </motion.div>
  );
};

export default GameScreen;
