import { motion, AnimatePresence } from "framer-motion";
import { useState, useRef, useEffect } from "react";
import { useTranslation } from "react-i18next";
import { QuestionTypeEnum, QuestionVariantEnum, type AnswerSubmissionResult, type QuizQuestionDto } from "../../../types/LearningSessionDto";
import { consumeHint } from "../../../services/user";
import { consumeSessionHint } from "../../../services/learningSession";
import { useAudioRecorder } from "../../../hooks/useAudioRecorder";
import { validateAudioQuality } from "../../../services/pronunciation";
import { isAnswerSubmissionLocked, type AnswerFeedbackState } from "./answerFeedbackState";

const RECORDER_ERROR_KEYS = {
  "permission-denied": "pronunciation.recorder_errors.permission-denied",
  "permission-blocked": "pronunciation.recorder_errors.permission-blocked",
  "missing-device": "pronunciation.recorder_errors.missing-device",
  "recording-failed": "pronunciation.recorder_errors.recording-failed",
} as const;

const AUDIO_QUALITY_ERROR_KEYS = {
  AUDIO_TOO_LARGE: "pronunciation.errors.audio_too_large",
  AUDIO_SILENT: "pronunciation.errors.audio_silent",
  AUDIO_CLIPPED: "pronunciation.errors.audio_clipped",
  AUDIO_NOISY: "pronunciation.errors.audio_noisy",
  AUDIO_DECODE_FAILED: "pronunciation.errors.audio_decode_failed",
  AUDIO_DURATION_INVALID: "pronunciation.errors.audio_decode_failed",
} as const;

interface AnswerScreenProps {
  question: QuizQuestionDto | null;
  loading: boolean;
  error: string | null;
  handleAnswer: (
    question: QuizQuestionDto,
    answer: string,
    onResult?: (isCorrect: boolean) => void,
    responseTimeSeconds?: number,
    usedHintCount?: number
  ) => Promise<boolean | AnswerSubmissionResult>;
  handleSpeakingAnswer?: (
    question: QuizQuestionDto,
    audioBlob: Blob,
    onResult?: (isCorrect: boolean) => void,
    responseTimeSeconds?: number,
    usedHintCount?: number
  ) => Promise<AnswerSubmissionResult>;
  /** Called when user explicitly confirms to go to next question */
  confirmAndNext?: () => void;
  showPopup: (question: QuizQuestionDto) => void;
  hintBalance?: number;
  setHintBalance?: (value: number) => void;
  sessionId?: number;
  petHintShield?: boolean;
  petHintShieldConsumed?: boolean;
  petEffectValidUntilUtc?: string | null;
  onHintShieldConsumed?: () => void;
  /** Called with result so parent (ReviewLayout) can react */
  onAnswerResult?: (isCorrect: boolean) => void;
  comboCount?: number;
  isListeningMuted?: boolean;
  remainingListeningMuteMinutes?: number;
  isTogglingListeningMode?: boolean;
  onToggleListeningMode?: (muted: boolean) => Promise<void> | void;
  isSpeakingMuted?: boolean;
  remainingSpeakingMuteMinutes?: number;
  isTogglingSpeakingMode?: boolean;
  onToggleSpeakingMode?: (muted: boolean) => Promise<void> | void;
}

const AnswerScreen: React.FC<AnswerScreenProps> = ({
  question,
  loading,
  error,
  handleAnswer,
  handleSpeakingAnswer,
  showPopup,
  hintBalance,
  setHintBalance,
  sessionId,
  petHintShield = false,
  petHintShieldConsumed = false,
  petEffectValidUntilUtc,
  onHintShieldConsumed,
  onAnswerResult,
  comboCount = 0,
  isListeningMuted = false,
  remainingListeningMuteMinutes = 0,
  isTogglingListeningMode = false,
  onToggleListeningMode,
  isSpeakingMuted = false,
  remainingSpeakingMuteMinutes = 0,
  isTogglingSpeakingMode = false,
  onToggleSpeakingMode,
}) => {
  const { t } = useTranslation("learning");
  const [answerFeedback, setAnswerFeedback] = useState<AnswerFeedbackState>(null);
  const [nearMissHint, setNearMissHint] = useState<string | null>(null);
  const [showFeedback, setShowFeedback] = useState(false);
  /** true = waiting for user to click "Tiếp theo" before loading next question */
  const [waitingConfirm, setWaitingConfirm] = useState(false);
  const [userAnswer, setUserAnswer] = useState("");
  const inputRef = useRef<HTMLInputElement>(null);
  const isAnswerLocked = isAnswerSubmissionLocked(waitingConfirm, showFeedback, answerFeedback);

  const audioRef = useRef<HTMLAudioElement>(null);
  const [isPlaying, setIsPlaying] = useState(false);
  const [audioProgress, setAudioProgress] = useState(0);
  const [audioDuration, setAudioDuration] = useState(0);
  const [audioError, setAudioError] = useState(false);

  // Speaking recorder state (1-step auto-submit on stop)
  const recorder = useAudioRecorder(6000);
  const { reset: resetRecorder } = recorder;
  const submittedBlobRef = useRef<Blob | null>(null);
  const activeQuestionRef = useRef<QuizQuestionDto | null>(question);
  const [isAssessingSpeaking, setIsAssessingSpeaking] = useState(false);
  const [speakingErrorMessage, setSpeakingErrorMessage] = useState<string | null>(null);
  const [speakingScore, setSpeakingScore] = useState<number | null>(null);

  // XP floaty text
  const [showXpFloaty, setShowXpFloaty] = useState(false);

  const startTimeRef = useRef<number>(Date.now());

  const [usedHint, setUsedHint] = useState(false);
  const [eliminatedOptions, setEliminatedOptions] = useState<string[]>([]);
  const [isConsumingHint, setIsConsumingHint] = useState(false);

  // Reset per question
  useEffect(() => {
    activeQuestionRef.current = question;
    if (question) {
      startTimeRef.current = Date.now();
      setUsedHint(false);
      setEliminatedOptions([]);
      setUserAnswer("");
      setWaitingConfirm(false);
      setShowFeedback(false);
      setAnswerFeedback(null);
      setNearMissHint(null);
      setShowXpFloaty(false);
      setIsPlaying(false);
      setAudioProgress(0);
      setAudioDuration(0);
      setAudioError(false);
      setIsAssessingSpeaking(false);
      setSpeakingErrorMessage(null);
      setSpeakingScore(null);
      submittedBlobRef.current = null;
      resetRecorder();
    }
  }, [question, resetRecorder]);

  const hasActiveHintShield = Boolean(
    petHintShield &&
      !petHintShieldConsumed &&
      (!petEffectValidUntilUtc || new Date(petEffectValidUntilUtc).getTime() > Date.now())
  );
  const effectiveHintAvailable = hasActiveHintShield || (hintBalance ?? 0) > 0;

  const handleUseHint = async () => {
    if (usedHint || !effectiveHintAvailable || !question || isConsumingHint) return;
    setIsConsumingHint(true);
    try {
      if (sessionId && sessionId > 0) {
        const res = await consumeSessionHint(sessionId);
        setHintBalance?.(res.remainingHintBalance);
        if (res.petHintShieldConsumed) {
          onHintShieldConsumed?.();
        }
      } else {
        await consumeHint();
        setHintBalance?.(Math.max(0, (hintBalance ?? 0) - 1));
      }
      setUsedHint(true);
      if (question.questionType === QuestionTypeEnum.MultipleChoice) {
        setEliminatedOptions(question.hintOptionsToEliminate ?? []);
      }
    } catch (e) {
      console.error("Failed to use hint", e);
    } finally {
      setIsConsumingHint(false);
    }
  };

  const applyCompletedOutcome = (
    targetQuestion: QuizQuestionDto,
    res: boolean | AnswerSubmissionResult
  ) => {
    const isCorrect = typeof res === "boolean" ? res : res.isCorrect;
    const allowRetry = typeof res === "object" && !!res.allowImmediateRetry;
    const feedbackHint = typeof res === "object" ? res.feedbackHint : undefined;
    const score = typeof res === "object" ? res.pronunciationScore : undefined;

    if (typeof score === "number") {
      setSpeakingScore(Math.round(score));
    }

    if (allowRetry) {
      setAnswerFeedback("near_miss");
      setNearMissHint(feedbackHint || "Gần đúng rồi! Hãy kiểm tra lại chính tả.");
      setShowFeedback(true);
      inputRef.current?.focus();
      return;
    }

    setNearMissHint(null);
    setUserAnswer("");
    setShowFeedback(true);
    setAnswerFeedback(isCorrect ? "correct" : "wrong");
    if (isCorrect) {
      setShowXpFloaty(true);
      setTimeout(() => setShowXpFloaty(false), 1400);
    }
    showPopup(targetQuestion);
    // Enter "waiting for confirm" mode — user must press "Tiếp theo"
    setWaitingConfirm(true);
  };

  const handleSubmitAnswer = async (answer: string) => {
    if (!question || isAnswerLocked) return;
    if (answerFeedback === "near_miss") {
      setShowFeedback(false);
      setAnswerFeedback(null);
      setNearMissHint(null);
    }
    const responseTimeSeconds = (Date.now() - startTimeRef.current) / 1000;
    const res = await handleAnswer(
      question,
      answer,
      (result) => { onAnswerResult?.(result); },
      responseTimeSeconds,
      usedHint ? 1 : 0
    );

    applyCompletedOutcome(question, res);
  };

  useEffect(() => {
    const blob = recorder.audioBlob;
    if (
      !question ||
      question.questionType !== QuestionTypeEnum.Speaking ||
      recorder.state !== "done" ||
      !blob ||
      isAnswerLocked ||
      !handleSpeakingAnswer ||
      submittedBlobRef.current === blob
    ) {
      return;
    }

    submittedBlobRef.current = blob;
    const targetQuestion = question;

    const assessRecordedSpeaking = async () => {
      if (answerFeedback === "near_miss") {
        setShowFeedback(false);
        setAnswerFeedback(null);
        setNearMissHint(null);
      }
      setSpeakingErrorMessage(null);
      setIsAssessingSpeaking(true);

      try {
        await validateAudioQuality(blob);
      } catch (audioErr) {
        if (activeQuestionRef.current !== targetQuestion) return;
        const code = audioErr instanceof Error ? audioErr.message : "AUDIO_DECODE_FAILED";
        const key = code in AUDIO_QUALITY_ERROR_KEYS
          ? AUDIO_QUALITY_ERROR_KEYS[code as keyof typeof AUDIO_QUALITY_ERROR_KEYS]
          : "pronunciation.errors.audio_decode_failed";
        setSpeakingErrorMessage(t(key));
        setIsAssessingSpeaking(false);
        resetRecorder();
        return;
      }

      const responseTimeSeconds = (Date.now() - startTimeRef.current) / 1000;
      const res = await handleSpeakingAnswer(
        targetQuestion,
        blob,
        (result) => { onAnswerResult?.(result); },
        responseTimeSeconds,
        usedHint ? 1 : 0
      );

      if (activeQuestionRef.current !== targetQuestion) return;
      setIsAssessingSpeaking(false);
      resetRecorder();

      if (res.speakingUnavailable) {
        setSpeakingErrorMessage(res.feedbackHint || t("answer.speaking_unavailable"));
        return;
      }

      applyCompletedOutcome(targetQuestion, res);
    };

    void assessRecordedSpeaking();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [question, recorder.state, recorder.audioBlob]);

  const handlePlayAudio = () => {
    if (audioRef.current && question?.pronunciationUrl) {
      audioRef.current.currentTime = 0;
      audioRef.current.play().then(() => setIsPlaying(true)).catch(console.error);
    }
  };

  const handleAudioEnded = () => {
    setIsPlaying(false);
    setAudioProgress(0);
  };

  useEffect(() => {
    if (!loading && answerFeedback === "near_miss" && inputRef.current) {
      inputRef.current.focus();
    }
  }, [loading, answerFeedback]);

  useEffect(() => {
    if (question && question.questionType === QuestionTypeEnum.Listening && inputRef.current) {
      inputRef.current.focus();
    }
  }, [question]);

  useEffect(() => {
    const audio = audioRef.current;
    if (!audio) return;
    const updateProgress = () => {
      if (audio.duration) {
        setAudioProgress((audio.currentTime / audio.duration) * 100);
        setAudioDuration(audio.duration);
      }
    };
    audio.addEventListener("timeupdate", updateProgress);
    audio.addEventListener("loadedmetadata", updateProgress);
    audio.addEventListener("ended", handleAudioEnded);
    return () => {
      audio.removeEventListener("timeupdate", updateProgress);
      audio.removeEventListener("loadedmetadata", updateProgress);
      audio.removeEventListener("ended", handleAudioEnded);
    };
  }, [question]);

  useEffect(() => {
    if (question?.questionType === QuestionTypeEnum.Listening && question.pronunciationUrl) {
      const audio = audioRef.current;
      if (!audio) return;
      audio.currentTime = 0;
      const handleReady = () => {
        audio.play().then(() => setIsPlaying(true)).catch(console.warn);
      };
      if (audio.readyState >= 3) {
        handleReady();
      } else {
        audio.addEventListener("canplaythrough", handleReady, { once: true });
      }
      return () => audio.removeEventListener("canplaythrough", handleReady);
    }
  }, [question]);

  if (loading) return <div className="h-full w-full flex items-center justify-center font-pixel text-sm" style={{ color: "var(--ws-ink-muted)" }} />;
  if (error) return <div className="h-full w-full flex items-center justify-center font-pixel text-sm" style={{ color: "var(--ws-crimson)" }}>{error}</div>;
  if (!question) return <div className="h-full w-full flex items-center justify-center font-pixel text-sm" style={{ color: "var(--ws-ink)" }}>{t("answer.session_completed")}</div>;

  const showHintButton =
    question.questionType !== QuestionTypeEnum.Flashcard &&
    question.questionType !== QuestionTypeEnum.Speaking;

  return (
    <motion.div
      className="h-full w-full flex flex-col min-h-0"
      animate={{
        borderColor: showFeedback
          ? answerFeedback === "correct"
            ? "#059669"
            : answerFeedback === "near_miss"
              ? "var(--ws-brass)"
              : "#dc2626"
          : "transparent",
        borderWidth: showFeedback ? 2 : 0,
      }}
      transition={{ duration: 0.2 }}
    >
      {/* Feedback sound */}
      {showFeedback && answerFeedback !== "near_miss" && (
        <audio
          autoPlay
          src={
            answerFeedback === "correct"
              ? "https://res.cloudinary.com/dqpkxxzaf/video/upload/v1757509870/correct-choice-43861_gjqbjp.mp3"
              : "https://res.cloudinary.com/dqpkxxzaf/video/upload/v1757509870/wrong-47985_mr3adc.mp3"
          }
        />
      )}

      {/* Answer content area */}
      <div className="flex-1 min-h-0 overflow-y-auto flex flex-col items-center relative p-2 sm:p-3">
        {/* Correct/Wrong/NearMiss banner */}
        <AnimatePresence>
          {showFeedback && (
            <motion.div
              className="absolute top-2 left-1/2 -translate-x-1/2 z-10 pointer-events-none font-pixel text-sm font-bold px-4 py-1 rounded-full border-2 text-center max-w-sm"
              style={{
                backgroundColor: "var(--ws-paper)",
                borderColor: answerFeedback === "correct"
                  ? "var(--ws-emerald)"
                  : answerFeedback === "near_miss"
                    ? "var(--ws-brass)"
                    : "var(--ws-crimson)",
                color: answerFeedback === "correct"
                  ? "var(--ws-emerald)"
                  : answerFeedback === "near_miss"
                    ? "var(--ws-brass)"
                    : "var(--ws-crimson)",
              }}
              initial={{ scale: 0, opacity: 0, y: -10 }}
              animate={{ scale: 1, opacity: 1, y: 0 }}
              exit={{ scale: 0, opacity: 0 }}
              transition={{ duration: 0.25 }}
            >
              {answerFeedback === "correct"
                ? t("answer.correct")
                : answerFeedback === "near_miss"
                  ? (nearMissHint ?? "Gần đúng rồi! Hãy kiểm tra lại.")
                  : t("answer.incorrect")}
            </motion.div>
          )}
        </AnimatePresence>

        {/* +XP floaty */}
        <AnimatePresence>
          {showXpFloaty && (
            <motion.div
              className="absolute top-10 right-6 z-20 font-pixel font-bold text-sm pointer-events-none select-none"
              style={{ color: "var(--ws-brass)" }}
              initial={{ opacity: 1, y: 0, scale: 1 }}
              animate={{ opacity: 0, y: -36, scale: 1.2 }}
              exit={{ opacity: 0 }}
              transition={{ duration: 1.2, ease: "easeOut" }}
            >
              +XP
            </motion.div>
          )}
        </AnimatePresence>

        {/* Combo flash */}
        <AnimatePresence>
          {comboCount >= 2 && showFeedback && answerFeedback === "correct" && (
            <motion.div
              key={comboCount}
              className="absolute bottom-3 left-1/2 -translate-x-1/2 z-20 font-pixel font-bold px-3 py-1 rounded-full text-xs pointer-events-none border"
              style={{
                backgroundColor: "var(--ws-paper-alt)",
                borderColor: "var(--ws-brass)",
                color: "var(--ws-brass)",
              }}
              initial={{ scale: 0.5, opacity: 0, y: 10 }}
              animate={{ scale: 1, opacity: 1, y: 0 }}
              exit={{ scale: 0.5, opacity: 0 }}
              transition={{ duration: 0.3, type: "spring" }}
            >
              {t("answer.combo", { count: comboCount })}
            </motion.div>
          )}
        </AnimatePresence>

        {/* ── Question UI ── */}
        <div className="my-auto w-full flex items-center justify-center">
        {(() => {
          switch (question.questionType) {
            case QuestionTypeEnum.Flashcard:
              return (
                <motion.button
                  onClick={() => handleSubmitAnswer("viewed")}
                  className="w-3/4 h-2/4 border-2 rounded-lg font-pixel font-bold text-lg custom-cursor disabled:opacity-50 transition-opacity text-white shadow-md"
                  style={{
                    backgroundColor: "var(--ws-emerald)",
                    borderColor: "var(--ws-border)",
                  }}
                  disabled={isAnswerLocked}
                  whileHover={{ scale: 1.02 }}
                  whileTap={{ scale: 0.98 }}
                >
                  {t("answer.memorized")}
                </motion.button>
              );

            case QuestionTypeEnum.FillInBlank:
              return (
                <div className="flex flex-col items-center gap-3 w-full max-w-md px-2">
                  <AnimatePresence>
                    {usedHint && (
                      <motion.div
                        initial={{ opacity: 0, y: -8 }}
                        animate={{ opacity: 1, y: 0 }}
                        exit={{ opacity: 0 }}
                        className="ledger-box font-noto text-sm px-4 py-2 rounded text-center w-full border"
                        style={{
                          borderColor: "var(--ws-brass)",
                          color: "var(--ws-brass)",
                        }}
                      >
                        {question.hintText ?? t("answer.hint_fill_fallback")}
                      </motion.div>
                    )}
                  </AnimatePresence>
                  <input
                    ref={inputRef}
                    type="text"
                    value={userAnswer}
                    className="p-3 rounded w-full text-xl font-pixel text-center border-2 focus:outline-none transition-colors"
                    style={{
                      backgroundColor: "var(--ws-paper)",
                      borderColor: "var(--ws-border)",
                      color: "var(--ws-ink)",
                    }}
                    autoFocus
                    onChange={(e) => setUserAnswer(e.target.value)}
                    onKeyDown={(e) => {
                      if (e.key === "Enter" && !isAnswerLocked && userAnswer.trim()) {
                        handleSubmitAnswer(userAnswer);
                      }
                    }}
                    disabled={isAnswerLocked}
                    placeholder={t("answer.type_word_placeholder")}
                  />
                  <motion.button
                    onClick={() => userAnswer.trim() && handleSubmitAnswer(userAnswer)}
                    disabled={isAnswerLocked || !userAnswer.trim()}
                    className="w-full py-2.5 border-2 rounded font-pixel font-bold text-sm text-white disabled:opacity-40 transition-opacity custom-cursor"
                    style={{
                      backgroundColor: "var(--ws-emerald)",
                      borderColor: "var(--ws-border)",
                    }}
                    whileHover={{ scale: 1.01 }}
                    whileTap={{ scale: 0.98 }}
                  >
                    {t("answer.submit")}
                  </motion.button>
                  {question.variant === QuestionVariantEnum.RecallFromMeaning && onToggleListeningMode && !isAnswerLocked && (
                    <MediaMuteNotice
                      isMuted={isListeningMuted}
                      noticeText={t("answer.listening_muted_notice", { minutes: remainingListeningMuteMinutes || 1 })}
                      buttonText={t("answer.enable_listening")}
                      disabled={isTogglingListeningMode}
                      onEnable={() => onToggleListeningMode(false)}
                    />
                  )}
                  {question.variant === QuestionVariantEnum.TypeInsteadOfSpeaking && onToggleSpeakingMode && !isAnswerLocked && (
                    <MediaMuteNotice
                      isMuted={isSpeakingMuted}
                      noticeText={t("answer.speaking_muted_notice", { minutes: remainingSpeakingMuteMinutes || 1 })}
                      buttonText={t("answer.enable_speaking")}
                      disabled={isTogglingSpeakingMode}
                      onEnable={() => onToggleSpeakingMode(false)}
                    />
                  )}
                </div>
              );

            case QuestionTypeEnum.MultipleChoice:
              return (
                <div className="grid grid-cols-2 gap-3 w-full max-w-lg px-2">
                  {question.options?.map((opt) => {
                    const isEliminated = eliminatedOptions.includes(opt);
                    return (
                      <motion.button
                        key={opt}
                        onClick={() => !isEliminated && handleSubmitAnswer(opt)}
                        className={`p-3.5 sm:p-4 rounded font-pixel text-lg sm:text-xl text-center transition-colors custom-cursor border-2 ${isEliminated
                          ? "opacity-40 cursor-not-allowed"
                          : "hover:border-[var(--ws-soul)] hover:bg-[var(--ws-soul-soft)] disabled:opacity-50"
                          }`}
                        style={{
                          backgroundColor: isEliminated ? "var(--ws-paper-back)" : "var(--ws-paper-alt)",
                          borderColor: isEliminated ? "var(--ws-border-soft)" : "var(--ws-border)",
                          color: isEliminated ? "var(--ws-ink-muted)" : "var(--ws-ink)",
                        }}
                        disabled={isAnswerLocked || isEliminated}
                        whileHover={!isEliminated ? { scale: 1.02, y: -1 } : {}}
                        whileTap={!isEliminated ? { scale: 0.98 } : {}}
                      >
                        {isEliminated ? (
                          <span className="line-through">{opt}</span>
                        ) : opt}
                      </motion.button>
                    );
                  })}
                </div>
              );

            case QuestionTypeEnum.Listening: {
              const isAudioUnavailable = !question.pronunciationUrl || audioError;
              return (
                <div className="flex flex-col items-center gap-2 sm:gap-2.5 w-full max-w-md px-2">
                  {/* Audio player */}
                  <div className="w-full ledger-box rounded p-2.5 sm:p-3">
                    <div className="flex flex-wrap items-center justify-center gap-2">
                      <motion.button
                        onClick={handlePlayAudio}
                        disabled={isPlaying || isAnswerLocked || isAudioUnavailable}
                        className="px-4 py-1.5 rounded-full font-pixel font-bold text-xs sm:text-sm border-2 disabled:opacity-45 disabled:cursor-not-allowed transition-all"
                        style={
                          isPlaying
                            ? {
                                backgroundColor: "var(--ws-crimson)",
                                borderColor: "var(--ws-border)",
                                color: "#ffffff",
                              }
                            : {
                                backgroundColor: "var(--ws-soul)",
                                borderColor: "var(--ws-border)",
                                color: "var(--ws-text-on-soul)",
                              }
                        }
                        whileHover={!isAudioUnavailable ? { scale: 1.04 } : {}}
                        whileTap={!isAudioUnavailable ? { scale: 0.96 } : {}}
                      >
                        {isPlaying ? t("answer.playing_audio") : t("answer.play_audio")}
                      </motion.button>

                      {onToggleListeningMode && !isAnswerLocked && (
                        <button
                          type="button"
                          onClick={() => onToggleListeningMode(true)}
                          disabled={isTogglingListeningMode}
                          className="px-3 py-1.5 rounded-full font-pixel font-bold text-xs border transition-opacity hover:opacity-85 disabled:opacity-40 cursor-pointer"
                          style={
                            isAudioUnavailable
                              ? {
                                  backgroundColor: "var(--ws-crimson)",
                                  borderColor: "var(--ws-border)",
                                  color: "#ffffff",
                                }
                              : {
                                  backgroundColor: "var(--ws-paper)",
                                  borderColor: "var(--ws-border-soft)",
                                  color: "var(--ws-ink-muted)",
                                }
                          }
                        >
                          {t("answer.cant_listen_now")}
                        </button>
                      )}
                    </div>

                    {audioDuration > 0 && (
                      <div className="space-y-1 mt-2">
                        <div
                          className="w-full rounded-full h-1.5 overflow-hidden"
                          style={{ backgroundColor: "var(--ws-paper-back)" }}
                        >
                          <motion.div
                            className="h-1.5 rounded-full"
                            style={{ backgroundColor: "var(--ws-soul)" }}
                            animate={{ width: `${audioProgress}%` }}
                            transition={{ duration: 0.1 }}
                          />
                        </div>
                        <div className="flex justify-between text-xs font-pixel" style={{ color: "var(--ws-ink-muted)" }}>
                          <span>{Math.floor(audioProgress)}%</span>
                          <span>{Math.floor(audioDuration)}s</span>
                        </div>
                      </div>
                    )}

                    {question.pronunciationUrl && (
                      <audio
                        ref={audioRef}
                        src={question.pronunciationUrl}
                        preload="auto"
                        onPlay={() => setIsPlaying(true)}
                        onPause={() => setIsPlaying(false)}
                        onEnded={handleAudioEnded}
                        onError={() => {
                          setIsPlaying(false);
                          setAudioError(true);
                        }}
                        className="hidden"
                      />
                    )}
                    {isAudioUnavailable && (
                      <p className="text-xs font-noto text-center mt-2" style={{ color: "var(--ws-crimson)" }}>
                        {t("answer.audio_unavailable")}
                      </p>
                    )}
                  </div>

                  <AnimatePresence>
                    {usedHint && (
                      <motion.div
                        initial={{ opacity: 0, y: -8 }}
                        animate={{ opacity: 1, y: 0 }}
                        exit={{ opacity: 0 }}
                        className="ledger-box font-pixel text-sm px-4 py-2 rounded tracking-widest border w-full text-center"
                        style={{
                          borderColor: "var(--ws-brass)",
                          color: "var(--ws-brass)",
                        }}
                      >
                        {question.hintText ?? t("answer.hint_listen_fallback")}
                      </motion.div>
                    )}
                  </AnimatePresence>

                  <input
                    ref={inputRef}
                    type="text"
                    value={userAnswer}
                    placeholder={t("answer.type_heard_placeholder")}
                    className="p-2.5 sm:p-3 rounded w-full font-pixel text-center text-lg border-2 focus:outline-none transition-colors disabled:opacity-50"
                    style={{
                      backgroundColor: "var(--ws-paper)",
                      borderColor: "var(--ws-border)",
                      color: "var(--ws-ink)",
                    }}
                    autoFocus
                    disabled={isAnswerLocked}
                    onChange={(e) => setUserAnswer(e.target.value)}
                    onKeyDown={(e) => {
                      if (e.key === "Enter" && !isAnswerLocked && userAnswer.trim()) {
                        handleSubmitAnswer(userAnswer);
                      }
                    }}
                  />
                  <motion.button
                    onClick={() => userAnswer.trim() && handleSubmitAnswer(userAnswer)}
                    disabled={isAnswerLocked || !userAnswer.trim()}
                    className="w-full py-2 sm:py-2.5 border-2 rounded font-pixel font-bold text-sm disabled:opacity-40 transition-opacity custom-cursor"
                    style={{
                      backgroundColor: "var(--ws-soul)",
                      borderColor: "var(--ws-border)",
                      color: "var(--ws-text-on-soul)",
                    }}
                    whileHover={{ scale: 1.01 }}
                    whileTap={{ scale: 0.98 }}
                  >
                    {t("answer.submit")}
                  </motion.button>
                </div>
              );
            }

            case QuestionTypeEnum.Speaking: {
              const isRecording = recorder.state === "recording";
              const isRequestingMic = recorder.state === "requesting";
              const isSpeakingBusy = isAssessingSpeaking || isRequestingMic || isAnswerLocked;
              const recorderErrText = recorder.error ? t(RECORDER_ERROR_KEYS[recorder.error]) : null;
              const hasMicIssue = Boolean(recorderErrText || speakingErrorMessage);

              return (
                <div className="flex flex-col items-center gap-2.5 w-full max-w-md px-2">
                  <div className="w-full ledger-box rounded p-3 flex flex-col items-center gap-2.5">
                    {speakingScore !== null && (
                      <span
                        className="px-3 py-0.5 rounded-full border font-pixel text-xs font-bold"
                        style={{
                          borderColor: "var(--ws-brass)",
                          color: "var(--ws-brass)",
                          backgroundColor: "var(--ws-paper)",
                        }}
                      >
                        {t("answer.speaking_score_badge", { score: speakingScore })}
                      </span>
                    )}

                    <motion.button
                      type="button"
                      disabled={isAssessingSpeaking || isRequestingMic || isAnswerLocked || !handleSpeakingAnswer}
                      onClick={() => {
                        setSpeakingErrorMessage(null);
                        if (isRecording) {
                          recorder.stopRecording();
                        } else {
                          void recorder.startRecording();
                        }
                      }}
                      className="px-6 py-2.5 rounded-full font-pixel font-bold text-sm border-2 disabled:opacity-45 disabled:cursor-not-allowed transition-all cursor-pointer"
                      style={
                        isRecording
                          ? {
                              backgroundColor: "var(--ws-crimson)",
                              borderColor: "var(--ws-border)",
                              color: "#ffffff",
                            }
                          : {
                              backgroundColor: "var(--ws-soul)",
                              borderColor: "var(--ws-border)",
                              color: "var(--ws-text-on-soul)",
                            }
                      }
                      whileHover={!isSpeakingBusy ? { scale: 1.03 } : {}}
                      whileTap={!isSpeakingBusy ? { scale: 0.97 } : {}}
                    >
                      {isAssessingSpeaking
                        ? t("answer.speaking_grading")
                        : isRequestingMic
                          ? t("answer.speaking_requesting_mic")
                          : isRecording
                            ? t("answer.speaking_recording")
                            : t("answer.speaking_tap_to_record")}
                    </motion.button>

                    <p className="text-xs font-noto text-center" style={{ color: "var(--ws-ink-muted)" }}>
                      {t("answer.speaking_record_hint")}
                    </p>

                    {(recorderErrText || speakingErrorMessage) && (
                      <p className="text-xs font-noto text-center" style={{ color: "var(--ws-crimson)" }}>
                        {recorderErrText ?? speakingErrorMessage}
                      </p>
                    )}
                  </div>

                  {onToggleSpeakingMode && !isAnswerLocked && (
                    <button
                      type="button"
                      onClick={() => onToggleSpeakingMode(true)}
                      disabled={isTogglingSpeakingMode || isAssessingSpeaking}
                      className="px-3 py-1.5 rounded-full font-pixel font-bold text-xs border transition-opacity hover:opacity-85 disabled:opacity-40 cursor-pointer"
                      style={
                        hasMicIssue
                          ? {
                              backgroundColor: "var(--ws-crimson)",
                              borderColor: "var(--ws-border)",
                              color: "#ffffff",
                            }
                          : {
                              backgroundColor: "var(--ws-paper)",
                              borderColor: "var(--ws-border-soft)",
                              color: "var(--ws-ink-muted)",
                            }
                      }
                    >
                      {t("answer.cant_speak_now")}
                    </button>
                  )}
                </div>
              );
            }

            default:
              return <div className="font-pixel" style={{ color: "var(--ws-ink)" }}>{t("answer.invalid_question_type")}</div>;
          }
        })()}
        </div>
      </div>

      {/* ── Hint Footer ── */}
      {showHintButton && !waitingConfirm && (
        <div
          className="shrink-0 flex items-center justify-between px-4 py-2 border-t-2"
          style={{
            backgroundColor: "var(--ws-paper-alt)",
            borderColor: "var(--ws-border-soft)",
          }}
        >
          <button
            onClick={handleUseHint}
            disabled={usedHint || isConsumingHint || !effectiveHintAvailable || isAnswerLocked}
            className="flex items-center gap-2 px-3 py-1 rounded-full font-pixel text-xs font-bold transition-opacity border custom-cursor disabled:opacity-45 disabled:cursor-not-allowed"
            style={{
              backgroundColor: "var(--ws-paper)",
              borderColor: !effectiveHintAvailable
                ? "var(--ws-crimson)"
                : hasActiveHintShield
                  ? "var(--ws-legendary)"
                  : "var(--ws-brass)",
              color: !effectiveHintAvailable
                ? "var(--ws-crimson)"
                : hasActiveHintShield
                  ? "var(--ws-legendary)"
                  : "var(--ws-brass)",
            }}
          >
            <span>{t("answer.hint_btn")}</span>
            <span
              className="px-2 py-0.5 rounded-full text-xs"
              style={{
                backgroundColor: "var(--ws-paper-back)",
                color: "var(--ws-ink)",
              }}
            >
              {hasActiveHintShield ? t("answer.shield_free_badge") : (hintBalance ?? 0)}
            </span>
          </button>
          <span className="text-xs font-noto" style={{ color: "var(--ws-ink-muted)" }}>
            {question.questionType === QuestionTypeEnum.Flashcard
              ? ""
              : question.questionType === QuestionTypeEnum.MultipleChoice
                ? t("answer.select_option_prompt")
                : t("answer.press_enter_prompt")}
          </span>
        </div>
      )}
    </motion.div>
  );
};

const MediaMuteNotice: React.FC<{
  isMuted: boolean;
  noticeText: string;
  buttonText: string;
  disabled: boolean;
  onEnable: () => void;
}> = ({ isMuted, noticeText, buttonText, disabled, onEnable }) => (
  <div className="flex flex-wrap items-center justify-center gap-2 text-xs font-noto text-center" style={{ color: "var(--ws-ink-muted)" }}>
    {isMuted && <span>{noticeText}</span>}
    <button
      type="button"
      onClick={onEnable}
      disabled={disabled}
      className="underline underline-offset-4 font-medium transition-opacity hover:opacity-80 disabled:opacity-40 cursor-pointer"
      style={{ color: "var(--ws-soul)" }}
    >
      {buttonText}
    </button>
  </div>
);

export default AnswerScreen;
