import { useEffect, useState, useCallback, useRef } from "react";
import { useParams, useSearchParams, useNavigate, useLocation } from "react-router-dom";
import { motion, AnimatePresence } from "framer-motion";
import { useTranslation } from "react-i18next";
import GameScreen from "./components/GameScreen";
import AnswerScreen from "./components/AnswerScreen";
import ReviewLayout, { type ReviewLayoutHandle } from "./components/ReviewLayout";
import PetScreen from "./components/PetScreen";
import PokemonEncounterIntro from "./components/PetEncounterIntro";
import MilestoneOverlay from "./components/MilestoneOverlay";
import PokemonProgressBar from "./components/PetProgressBar";
import BuffBadge from "./components/BuffBadge";
import { useQuizSession } from "./hooks/useQuizSession";
import type { AnswerSubmissionResult, QuizQuestionDto } from "../../types/LearningSessionDto";
import type { PetDto } from "../../types/PetDto";
import LoadingScreen from "./components/LoadingScreen";
import { useAuth } from "../../hooks/Auth/useAuth";
import { fetchPetById } from "../../services/pet";
import { translatePetRarity, translatePetType } from "../../shared/utils/i18nBridge";

const MILESTONE_THRESHOLDS = [5, 10, 15] as const;
const MAX_QUESTIONS = 20;

const LearningSession: React.FC = () => {
  const { t } = useTranslation("learning");
  const { id } = useParams<{ id: string }>();
  const [searchParams] = useSearchParams();
  const mode = searchParams.get("mode") as "learning" | "review";
  const sessionId = Number(id);
  const { state } = useLocation();
  const navigate = useNavigate();
  const petId = state?.petId;
  const catchRate = state?.catchRate;
  const initialBuffPetId = state?.buffPetId;
  const initialBuffName = state?.buffName;
  const initialBuffDescription = state?.buffDescription;
  const initialBuffIcon = state?.buffIcon;
  const initialPetXpMultiplier = state?.petXpMultiplier;
  const initialPetCatchBonus = state?.petCatchBonus;
  const initialPetHintShield = state?.petHintShield;
  const initialPetReducePenalty = state?.petReducePenalty;

  const [currentCorrectAnswered, setCurrentCorrectAnswered] = useState(
    state?.currentCorrectAnswered || 0
  );

  const {
    currentQuestion,
    loading,
    error,
    handleAnswer: originalHandleAnswer,
    confirmAndNext: originalConfirmAndNext,
    sessionData,
    encounteredPet,
    showRewardAnimation,
    captureComplete,
    setCaptureComplete,
    catchRate: currentCatchRate,
    hintBalance,
    setHintBalance,
    comboCount,
    isListeningMuted,
    remainingListeningMuteMinutes,
    isTogglingListeningMode,
    toggleListeningMode,
    buffPetId,
    buffName,
    buffDescription,
    buffIcon,
    petXpMultiplier,
    petCatchBonus,
    petHintShield,
    petReducePenalty,
  } = useQuizSession(
    sessionId, mode, petId, catchRate,
    currentCorrectAnswered, setCurrentCorrectAnswered,
    initialBuffPetId,
    initialBuffName,
    initialBuffDescription,
    initialBuffIcon,
    initialPetXpMultiplier,
    initialPetCatchBonus,
    initialPetHintShield,
    initialPetReducePenalty
  );

  const { user } = useAuth();
  const [showPopup, setShowPopup] = useState(false);
  const [answeredQuestion, setAnsweredQuestion] = useState<QuizQuestionDto | null>(null);
  const [showIntro, setShowIntro] = useState(true);

  // audio ref for auto-play in vocabulary card
  const cardAudioRef = useRef<HTMLAudioElement | null>(null);
  const audioTimeoutRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const [isPlayingWordAudio, setIsPlayingWordAudio] = useState(false);
  const [isPlayingExampleAudio, setIsPlayingExampleAudio] = useState(false);

  const [showEncounterIntro, setShowEncounterIntro] = useState(false);
  const encounterShownRef = useRef(false);

  const [activeMilestone, setActiveMilestone] = useState<25 | 50 | 75 | null>(null);
  const reachedMilestones = useRef<Set<number>>(new Set());

  const [userPet, setUserPet] = useState<{
    id: number;
    name: string;
    imageUrl: string;
  } | null>(null);

  const [buffPet, setBuffPet] = useState<PetDto | null>(null);
  const reviewLayoutRef = useRef<ReviewLayoutHandle | null>(null);

  // Cleanup speech synthesis and timeouts on unmount
  useEffect(() => {
    return () => {
      window.speechSynthesis.cancel();
      if (audioTimeoutRef.current) {
        clearTimeout(audioTimeoutRef.current);
      }
    };
  }, []);

  const playWordAudio = useCallback((word: string, pronunciationUrl?: string) => {
    if (isPlayingWordAudio) return;
    setIsPlayingWordAudio(true);
    if (pronunciationUrl) {
      const audio = new Audio(pronunciationUrl);
      audio.onended = () => setIsPlayingWordAudio(false);
      audio.onerror = () => {
        const utterance = new SpeechSynthesisUtterance(word);
        utterance.lang = "en-US";
        utterance.onend = () => setIsPlayingWordAudio(false);
        window.speechSynthesis.speak(utterance);
      };
      audio.play().catch(() => {
        const utterance = new SpeechSynthesisUtterance(word);
        utterance.lang = "en-US";
        utterance.onend = () => setIsPlayingWordAudio(false);
        window.speechSynthesis.speak(utterance);
      });
    } else {
      const utterance = new SpeechSynthesisUtterance(word);
      utterance.lang = "en-US";
      utterance.onend = () => setIsPlayingWordAudio(false);
      window.speechSynthesis.speak(utterance);
    }
  }, [isPlayingWordAudio]);

  const playExampleAudio = useCallback((text: string, audioUrl?: string) => {
    if (isPlayingExampleAudio) return;
    setIsPlayingExampleAudio(true);
    if (audioUrl) {
      const audio = new Audio(audioUrl);
      audio.onended = () => setIsPlayingExampleAudio(false);
      audio.onerror = () => {
        const utterance = new SpeechSynthesisUtterance(text);
        utterance.lang = "en-US";
        utterance.onend = () => setIsPlayingExampleAudio(false);
        window.speechSynthesis.speak(utterance);
      };
      audio.play().catch(() => {
        const utterance = new SpeechSynthesisUtterance(text);
        utterance.lang = "en-US";
        utterance.onend = () => setIsPlayingExampleAudio(false);
        window.speechSynthesis.speak(utterance);
      });
    } else {
      const utterance = new SpeechSynthesisUtterance(text);
      utterance.lang = "en-US";
      utterance.onend = () => setIsPlayingExampleAudio(false);
      window.speechSynthesis.speak(utterance);
    }
  }, [isPlayingExampleAudio]);

  useEffect(() => {
    const timer = setTimeout(() => setShowIntro(false), 2000);
    return () => clearTimeout(timer);
  }, []);

  useEffect(() => {
    const fetchPet = async () => {
      if (typeof user?.petActiveId === "number") {
        try {
          const pet = await fetchPetById(user.petActiveId);
          setUserPet({
            id: pet.id,
            name: pet.name,
            imageUrl: pet.imageUrl || "https://via.placeholder.com/100",
          });
        } catch (petError) {
          console.warn("Failed to load pet:", petError);
        }
      }
    };
    fetchPet();
  }, [user?.petActiveId]);

  useEffect(() => {
    const fetchBuffPet = async () => {
      if (typeof buffPetId === "number") {
        try {
          const pet = await fetchPetById(buffPetId);
          setBuffPet(pet as unknown as PetDto);
        } catch (err) {
          console.warn("Failed to load buff pet:", err);
        }
      }
    };
    fetchBuffPet();
  }, [buffPetId]);

  useEffect(() => {
    if (
      mode === "learning" &&
      encounteredPet &&
      !showIntro &&
      !encounterShownRef.current
    ) {
      encounterShownRef.current = true;
      setShowEncounterIntro(true);
    }
  }, [encounteredPet, showIntro, mode]);

  useEffect(() => {
    if (showEncounterIntro || showIntro) return;
    const thresholdMap: Record<number, 25 | 50 | 75> = { 5: 25, 10: 50, 15: 75 };
    for (const threshold of MILESTONE_THRESHOLDS) {
      if (
        currentCorrectAnswered >= threshold &&
        !reachedMilestones.current.has(threshold) &&
        !showRewardAnimation
      ) {
        reachedMilestones.current.add(threshold);
        setActiveMilestone(thresholdMap[threshold]);
        break;
      }
    }
  }, [currentCorrectAnswered, showEncounterIntro, showIntro, showRewardAnimation]);

  const handleCloseReward = () => navigate(-1);

  const handleAnswer = useCallback(
    async (
      question: QuizQuestionDto,
      answer: string,
      onResult?: (isCorrect: boolean) => void,
      responseTimeSeconds?: number,
      usedHintCount?: number
    ): Promise<AnswerSubmissionResult | boolean> => {
      return originalHandleAnswer(question, answer, onResult, responseTimeSeconds, usedHintCount);
    },
    [originalHandleAnswer]
  );

  const confirmAndNext = useCallback(() => {
    setShowPopup(false);
    setAnsweredQuestion(null);
    if (audioTimeoutRef.current) {
      clearTimeout(audioTimeoutRef.current);
      audioTimeoutRef.current = null;
    }
    if (cardAudioRef.current) {
      cardAudioRef.current.pause();
      cardAudioRef.current.currentTime = 0;
    }
    // Cancel SpeechSynthesis and reset playing flags
    window.speechSynthesis.cancel();
    setIsPlayingWordAudio(false);
    setIsPlayingExampleAudio(false);

    if (mode === "review" && reviewLayoutRef.current) {
      reviewLayoutRef.current.triggerBerryDrop();
    }

    originalConfirmAndNext();
  }, [originalConfirmAndNext, mode]);

  const handleShowPopup = useCallback((question: QuizQuestionDto) => {
    setAnsweredQuestion(question);
    setShowPopup(true);

    if (audioTimeoutRef.current) {
      clearTimeout(audioTimeoutRef.current);
    }

    // Auto-play pronunciation audio with a 0.6-second delay to avoid clashing with feedback sounds
    audioTimeoutRef.current = setTimeout(() => {
      if (question.pronunciationUrl) {
        const audio = new Audio(question.pronunciationUrl);
        cardAudioRef.current = audio;
        audio.play().catch(() => { /* autoplay may be blocked on some browsers */ });
      }
    }, 600);
  }, []);

  const getMessage = () => {
    if (mode === "learning" && sessionData && "isPetAlreadyOwned" in sessionData) {
      if (sessionData.isPetAlreadyOwned) return t("pet_screen.already_owned");
      if (sessionData.isPetRewardGranted)
        return t("pet_screen.captured", { name: sessionData.petName });
      return t("pet_screen.fled", { name: sessionData.petName });
    }
    return sessionData?.message || t("pet_screen.default_complete");
  };

  // ─── Render gates ────────────────────────────────────────────────
  if (showIntro) return <LoadingScreen />;

  if (showEncounterIntro) {
    return (
      <PokemonEncounterIntro
        encounteredPet={encounteredPet}
        onComplete={() => setShowEncounterIntro(false)}
      />
    );
  }

  return (
    <div className="h-screen w-screen desk-bg flex flex-col items-center justify-center p-2 sm:p-4 relative overflow-hidden">

      {/* ── Buff Badge ── */}
      {(buffName || buffPet) && (
        <BuffBadge
          buffPet={buffPet}
          buffName={buffName}
          buffDescription={buffDescription}
          buffIcon={buffIcon}
          petXpMultiplier={petXpMultiplier}
          petCatchBonus={petCatchBonus}
          petHintShield={petHintShield}
          petReducePenalty={petReducePenalty}
        />
      )}

      {/* ── Main Grimoire Slate Container ── */}
      <div className="double-ink w-full max-w-[1680px] h-full rounded-lg flex flex-col overflow-hidden relative">
        {/* Top Session Utility Strip */}
        <div
          className="flex items-center justify-between px-3 sm:px-4 py-2 border-b-2"
          style={{
            backgroundColor: "var(--ws-paper-back)",
            borderColor: "var(--ws-border-soft)",
          }}
        >
          <button
            type="button"
            onClick={() => navigate(-1)}
            className="desk-tool px-3 py-1 rounded font-pixel text-sm font-bold cursor-pointer"
          >
            {t("session.exit")}
          </button>
          <span
            className="font-pixel text-sm uppercase tracking-widest font-bold"
            style={{ color: "var(--ws-ink-muted)" }}
          >
            {mode === "learning" ? t("session.mode_learning") : t("session.mode_review")}
          </span>
          <span className="w-20 hidden sm:inline-block" aria-hidden="true" />
        </div>

        {/* Progress bar — always shown */}
        <PokemonProgressBar
          currentCorrectAnswered={currentCorrectAnswered}
          maxQuestions={MAX_QUESTIONS}
          catchRate={currentCatchRate}
          encounteredPet={mode === "learning" ? encounteredPet : null}
        />

        {/* ── LEARNING MODE ── */}
        {mode === "learning" && (
          <div className="flex-1 flex flex-col overflow-hidden min-h-0" style={{ backgroundColor: "var(--ws-paper)" }}>
            <div
              className="flex-1 border-b-2 p-3 sm:p-4 min-h-0"
              style={{ borderColor: "var(--ws-border-soft)" }}
            >
              <div className="h-full ledger-box rounded flex items-center justify-center">
                <GameScreen
                  question={currentQuestion}
                  loading={loading}
                  error={error}
                  mode="learning"
                />
              </div>
            </div>

            <div className="flex-1 p-3 sm:p-4 min-h-0">
              <div
                className="h-full rounded border flex items-center justify-center overflow-hidden"
                style={{
                  backgroundColor: "var(--ws-paper)",
                  borderColor: "var(--ws-border-soft)",
                }}
              >
                <AnswerScreen
                  question={currentQuestion}
                  loading={loading}
                  error={error}
                  handleAnswer={handleAnswer}
                  confirmAndNext={confirmAndNext}
                  showPopup={handleShowPopup}
                  hintBalance={hintBalance}
                  setHintBalance={setHintBalance}
                  comboCount={comboCount}
                  isListeningMuted={isListeningMuted}
                  remainingListeningMuteMinutes={remainingListeningMuteMinutes}
                  isTogglingListeningMode={isTogglingListeningMode}
                  onToggleListeningMode={toggleListeningMode}
                />
              </div>
            </div>
          </div>
        )}

        {/* ── REVIEW MODE ── */}
        {mode === "review" && (
          <div className="flex-1 overflow-hidden min-h-0">
            <ReviewLayout
              ref={reviewLayoutRef}
              question={currentQuestion}
              loading={loading}
              error={error}
              handleAnswer={handleAnswer}
              confirmAndNext={confirmAndNext}
              showPopup={handleShowPopup}
              hintBalance={hintBalance}
              setHintBalance={setHintBalance}
              userPet={userPet}
              currentCorrectAnswered={currentCorrectAnswered}
              maxQuestions={MAX_QUESTIONS}
              comboCount={comboCount}
              isListeningMuted={isListeningMuted}
              remainingListeningMuteMinutes={remainingListeningMuteMinutes}
              isTogglingListeningMode={isTogglingListeningMode}
              onToggleListeningMode={toggleListeningMode}
            />
          </div>
        )}
      </div>

      {/* ── Milestone Overlay ── */}
      {activeMilestone && (
        <MilestoneOverlay
          milestone={activeMilestone}
          encounteredPet={mode === "learning" ? encounteredPet : null}
          onClose={() => setActiveMilestone(null)}
        />
      )}

      {/* ── End-of-session PetScreen ── */}
      {showRewardAnimation && (
        <PetScreen
          showRewardAnimation={showRewardAnimation}
          captureComplete={captureComplete}
          setCaptureComplete={setCaptureComplete}
          encounteredPet={encounteredPet}
          userPet={userPet}
          sessionData={sessionData}
          mode={mode}
          petId={petId}
          catchRate={currentCatchRate}
          handleCloseReward={handleCloseReward}
          showBattleAnimation={false}
          isAnswerCorrect={null}
        />
      )}

      {/* ── Word detail popup — stays until user confirms "Tiếp theo" ── */}
      <AnimatePresence>
        {showPopup && answeredQuestion && (
          <motion.div
            className="absolute inset-0 flex items-center justify-center p-4 z-50"
            style={{ backgroundColor: "rgba(10, 12, 18, 0.45)" }}
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            transition={{ duration: 0.25 }}
          >
            <motion.div
              className="double-ink p-6 sm:p-8 rounded-lg font-pixel text-center w-full max-w-lg"
              initial={{ scale: 0.85, y: 40 }}
              animate={{ scale: 1, y: 0 }}
              exit={{ scale: 0.85, y: 40 }}
              transition={{ type: "spring", stiffness: 280, damping: 22 }}
            >
              {/* Word Header with Speaker and CEFR Level */}
              <div className="flex items-center justify-center gap-3 mb-3 flex-wrap">
                <h2 className="text-3xl sm:text-4xl font-bold" style={{ color: "var(--ws-brass)" }}>
                  {answeredQuestion.word}
                </h2>
                {answeredQuestion.cefrLevel && (
                  <span
                    className="text-xs border px-2 py-0.5 rounded font-pixel font-bold uppercase"
                    style={{
                      backgroundColor: "var(--ws-soul-soft)",
                      borderColor: "var(--ws-soul)",
                      color: "var(--ws-soul)",
                    }}
                  >
                    {answeredQuestion.cefrLevel}
                  </span>
                )}
                <button
                  onClick={() => playWordAudio(answeredQuestion.word ?? "", answeredQuestion.pronunciationUrl)}
                  disabled={isPlayingWordAudio}
                  className="disabled:opacity-50 transition-opacity p-1.5 rounded border hover:opacity-80 cursor-pointer"
                  style={{
                    color: "var(--ws-brass)",
                    borderColor: "var(--ws-border-soft)",
                    backgroundColor: "var(--ws-paper-alt)",
                  }}
                  title={t("session.play_word_title")}
                >
                  {isPlayingWordAudio ? (
                    <svg className="w-5 h-5 animate-pulse" fill="currentColor" viewBox="0 0 20 20">
                      <path fillRule="evenodd" d="M9.383 3.076A1 1 0 0110 4v12a1 1 0 01-1.617.784L4.586 13H2a1 1 0 01-1-1V8a1 1 0 011-1h2.586l3.797-3.784a1 1 0 011 .076zM12.293 7.293a1 1 0 011.414 0A5.003 5.003 0 0115 10a5.003 5.003 0 01-1.293 2.707 1 1 0 01-1.414-1.414A3.003 3.003 0 0013 10a3.003 3.003 0 00-.707-1.293 1 1 0 010-1.414z" clipRule="evenodd" />
                    </svg>
                  ) : (
                    <svg className="w-5 h-5" fill="currentColor" viewBox="0 0 20 20">
                      <path fillRule="evenodd" d="M9.383 3.076A1 1 0 0110 4v12a1 1 0 01-1.617.784L4.586 13H2a1 1 0 01-1-1V8a1 1 0 011-1h2.586l3.797-3.784a1 1 0 011 .076z" clipRule="evenodd" />
                    </svg>
                  )}
                </button>
              </div>

              <p className="text-lg sm:text-xl mb-2 font-noto font-medium" style={{ color: "var(--ws-ink)" }}>
                {t("session.meaning_label", { meaning: answeredQuestion.meaning })}
              </p>

              <div className="flex justify-center gap-3 text-xs mb-4 flex-wrap">
                {answeredQuestion.pronunciation && (
                  <span
                    className="font-mono px-2 py-0.5 rounded border"
                    style={{
                      color: "var(--ws-soul)",
                      borderColor: "var(--ws-soul)",
                      backgroundColor: "var(--ws-soul-soft)",
                    }}
                  >
                    [{answeredQuestion.pronunciation}]
                  </span>
                )}
                {answeredQuestion.partOfSpeech && (
                  <span
                    className="italic px-2 py-0.5 rounded border"
                    style={{
                      color: "var(--ws-brass)",
                      borderColor: "var(--ws-border-soft)",
                      backgroundColor: "var(--ws-paper-alt)",
                    }}
                  >
                    ({answeredQuestion.partOfSpeech})
                  </span>
                )}
              </div>

              {answeredQuestion.imageUrl && (
                <img
                  src={answeredQuestion.imageUrl}
                  alt={answeredQuestion.word ?? t("session.word_image_fallback")}
                  className="w-28 h-28 object-contain mx-auto mb-4 rounded border p-1 bg-[var(--ws-paper-alt)]"
                  style={{ borderColor: "var(--ws-border-soft)" }}
                />
              )}

              {/* Description */}
              {answeredQuestion.description && (
                <div
                  className="ledger-box border-l-4 p-3 rounded mb-3 text-left"
                  style={{ borderLeftColor: "var(--ws-emerald)" }}
                >
                  <p className="text-xs font-pixel font-bold uppercase tracking-wider mb-1" style={{ color: "var(--ws-emerald)" }}>
                    {t("session.definition_heading")}
                  </p>
                  <p className="text-sm leading-relaxed font-noto" style={{ color: "var(--ws-ink)" }}>
                    {answeredQuestion.description}
                  </p>
                </div>
              )}

              {/* Example sentence */}
              {answeredQuestion.exampleSentence && (
                <div
                  className="ledger-box flex items-start gap-2 border-l-4 p-3 rounded mb-4 text-left"
                  style={{ borderLeftColor: "var(--ws-soul)" }}
                >
                  <div className="flex-1">
                    <p className="text-xs font-pixel font-bold uppercase tracking-wider mb-1" style={{ color: "var(--ws-soul)" }}>
                      {t("session.example_heading")}
                    </p>
                    <p className="text-sm italic leading-relaxed font-noto" style={{ color: "var(--ws-ink)" }}>
                      &ldquo;{answeredQuestion.exampleSentence}&rdquo;
                    </p>
                  </div>
                  <button
                    onClick={() => playExampleAudio(
                      answeredQuestion.exampleSentence!,
                      answeredQuestion.exampleSentenceAudioUrl
                    )}
                    disabled={isPlayingExampleAudio}
                    className="disabled:opacity-50 transition-opacity p-1.5 rounded border hover:opacity-80 flex-shrink-0 self-center cursor-pointer"
                    style={{
                      color: "var(--ws-soul)",
                      borderColor: "var(--ws-border-soft)",
                      backgroundColor: "var(--ws-paper)",
                    }}
                    title={t("session.play_example_title")}
                  >
                    {isPlayingExampleAudio ? (
                      <svg className="w-5 h-5 animate-pulse" fill="currentColor" viewBox="0 0 20 20">
                        <path fillRule="evenodd" d="M9.383 3.076A1 1 0 0110 4v12a1 1 0 01-1.617.784L4.586 13H2a1 1 0 01-1-1V8a1 1 0 011-1h2.586l3.797-3.784a1 1 0 011 .076zM12.293 7.293a1 1 0 011.414 0A5.003 5.003 0 0115 10a5.003 5.003 0 01-1.293 2.707 1 1 0 01-1.414-1.414A3.003 3.003 0 0013 10a3.003 3.003 0 00-.707-1.293 1 1 0 010-1.414z" clipRule="evenodd" />
                      </svg>
                    ) : (
                      <svg className="w-5 h-5" fill="currentColor" viewBox="0 0 20 20">
                        <path fillRule="evenodd" d="M9.383 3.076A1 1 0 0110 4v12a1 1 0 01-1.617.784L4.586 13H2a1 1 0 01-1-1V8a1 1 0 011-1h2.586l3.797-3.784a1 1 0 011 .076z" clipRule="evenodd" />
                      </svg>
                    )}
                  </button>
                </div>
              )}

              <motion.button
                onClick={confirmAndNext}
                className="mt-2 px-8 py-3 border-2 rounded font-pixel font-bold text-base hover:opacity-90 transition-opacity custom-cursor w-full"
                style={{
                  backgroundColor: "var(--ws-soul)",
                  borderColor: "var(--ws-border)",
                  color: "var(--ws-text-on-soul)",
                }}
                whileHover={{ scale: 1.02 }}
                whileTap={{ scale: 0.97 }}
                initial={{ opacity: 0, y: 8 }}
                animate={{ opacity: 1, y: 0 }}
                transition={{ delay: 0.2 }}
              >
                {t("session.next_btn")}
              </motion.button>
            </motion.div>
          </motion.div>
        )}
      </AnimatePresence>

      {/* Reward Complete overlay */}
      <AnimatePresence>
        {showRewardAnimation && sessionData && captureComplete && (
          <motion.div
            className="absolute inset-0 flex items-center justify-center p-4 z-50"
            style={{ backgroundColor: "rgba(10, 12, 18, 0.58)" }}
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            transition={{ duration: 0.3 }}
          >
            <div className="double-ink flex flex-col items-center justify-center text-center p-7 sm:p-8 rounded-lg w-full max-w-xl">
              {mode === "learning" &&
                !("isPetRewardGranted" in sessionData && sessionData.isPetRewardGranted) && (
                  <motion.p
                    className="font-pixel font-bold mb-4 text-sm"
                    style={{ color: "var(--ws-crimson)" }}
                    initial={{ scale: 0.8, opacity: 0 }}
                    animate={{ scale: 1, opacity: 1 }}
                  >
                    {"petName" in sessionData && sessionData.petName
                      ? t("pet_screen.fled", { name: sessionData.petName })
                      : t("pet_screen.not_captured_fallback")}
                  </motion.p>
                )}
              {/* Review mode: friendly companion fullness summary */}
              {mode === "review" && (
                <motion.div
                  className="flex flex-col items-center gap-2 mb-4"
                  initial={{ scale: 0.8, opacity: 0 }}
                  animate={{ scale: 1, opacity: 1 }}
                >
                  {userPet ? (
                    <>
                      <motion.img
                        src={`https://img.pokemondb.net/sprites/black-white/anim/normal/${userPet.name.toLowerCase()}.gif`}
                        alt={userPet.name}
                        className="w-24 h-24 object-contain"
                        style={{ imageRendering: "pixelated" }}
                        animate={{ y: [0, -6, 0] }}
                        transition={{ duration: 1.8, repeat: Infinity, ease: "easeInOut" }}
                        onError={(e) => { e.currentTarget.src = userPet.imageUrl; }}
                      />
                      <motion.p
                        className="font-pixel font-bold text-lg"
                        style={{ color: "var(--ws-emerald)" }}
                        animate={{ scale: [1, 1.05, 1] }}
                        transition={{ duration: 2, repeat: Infinity }}
                      >
                        {t("pet_screen.full_pet", { name: userPet.name })}
                      </motion.p>
                    </>
                  ) : (
                    <motion.p
                      className="font-pixel font-bold text-2xl"
                      style={{ color: "var(--ws-emerald)" }}
                      animate={{ scale: [1, 1.05, 1] }}
                      transition={{ duration: 2, repeat: Infinity }}
                    >
                      {t("session.review_done_generic")}
                    </motion.p>
                  )}
                </motion.div>
              )}

              <motion.h2
                className="text-xl font-pixel font-bold mb-4"
                style={{ color: "var(--ws-ink)" }}
                initial={{ y: 20, opacity: 0 }}
                animate={{ y: 0, opacity: 1 }}
              >
                {getMessage()}
              </motion.h2>

              <div className="space-y-1.5 mb-5">
                <motion.p className="font-pixel font-bold" style={{ color: "var(--ws-emerald)" }}>
                  {t("pet_screen.xp_earned", { xp: sessionData.xpEarned })}
                </motion.p>
                {mode === "review" && "apEarned" in sessionData && (
                  <motion.p className="font-pixel font-bold" style={{ color: "var(--ws-soul)" }}>
                    {t("pet_screen.ap_earned", { ap: sessionData.apEarned })}
                  </motion.p>
                )}
              </div>

              {mode === "learning" &&
                "isPetRewardGranted" in sessionData &&
                sessionData.petId &&
                sessionData.isPetRewardGranted && (
                  <motion.div
                    className="ledger-box flex flex-col items-center space-y-2 mb-6 p-4 rounded border w-full max-w-xs"
                    style={{ borderColor: "var(--ws-brass)" }}
                    initial={{ scale: 0, rotate: 180 }}
                    animate={{ scale: 1, rotate: 0 }}
                    transition={{ delay: 0.5, type: "spring" }}
                  >
                    <img
                      src={`https://img.pokemondb.net/sprites/black-white/anim/normal/${encounteredPet?.name.toLowerCase()}.gif`}
                      alt={sessionData.petName}
                      className="w-28 h-28 object-contain pixel-art rounded border p-1 bg-[var(--ws-paper)]"
                      style={{ borderColor: "var(--ws-brass)" }}
                      onError={(e) => {
                        e.currentTarget.src = encounteredPet?.imageUrl ?? "";
                      }}
                    />
                    <h3 className="font-pixel font-bold text-lg" style={{ color: "var(--ws-brass)" }}>
                      {sessionData.petName}
                    </h3>
                    <div className="text-xs font-noto space-y-0.5" style={{ color: "var(--ws-ink-muted)" }}>
                      <p>{t("pet_screen.type_label")} {translatePetType(sessionData.petType)}</p>
                      <p>{t("pet_screen.rarity_label")} {translatePetRarity(sessionData.petRarity)}</p>
                    </div>
                  </motion.div>
                )}

              <motion.button
                onClick={handleCloseReward}
                className="px-7 py-2.5 rounded text-white font-pixel font-bold border-2 hover:opacity-90 transition-opacity custom-cursor"
                style={{
                  backgroundColor: "var(--ws-emerald)",
                  borderColor: "var(--ws-border)",
                }}
                whileHover={{ scale: 1.04 }}
                whileTap={{ scale: 0.96 }}
                initial={{ y: 20, opacity: 0 }}
                animate={{ y: 0, opacity: 1 }}
                transition={{ delay: 0.8 }}
              >
                {t("session.close_btn")}
              </motion.button>
            </div>
          </motion.div>
        )}
      </AnimatePresence>
    </div>
  );
};

export default LearningSession;
