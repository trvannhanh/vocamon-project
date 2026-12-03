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
import type { AnswerSubmissionResult, LearningSessionDto, QuizQuestionDto } from "../../types/LearningSessionDto";
import type { PetDto } from "../../types/PetDto";
import LoadingScreen from "./components/LoadingScreen";
import { useAuth } from "../../hooks/Auth/useAuth";
import { fetchPetById } from "../../services/pet";
import { PixelSpeakerIcon } from "../../shared/components/pixel-icons/PixelIcons";
import { SoulButton } from "../../shared/components/soul-ui/SoulButton";
import { resolveBiomeBackdrop } from "../../shared/utils/biomeBackdrop";
import { soundEngine } from "../../shared/audio/soundEngine";

const MILESTONE_PERCENTAGES = [25, 50, 75] as const;

const LearningSession: React.FC = () => {
  const { t, i18n } = useTranslation("learning");
  const isEn = i18n.language?.startsWith("en");
  const { id } = useParams<{ id: string }>();
  const [searchParams] = useSearchParams();
  const mode = searchParams.get("mode") as "learning" | "review";
  const sessionId = Number(id);
  const { state } = useLocation();
  const navigate = useNavigate();
  const initialSessionState = (state as Partial<LearningSessionDto> | null) ?? undefined;

  const {
    currentQuestion,
    loading,
    error,
    handleAnswer: originalHandleAnswer,
    handleSpeakingAnswer: originalHandleSpeakingAnswer,
    confirmAndNext: originalConfirmAndNext,
    sessionData,
    encounteredPet,
    showRewardAnimation,
    captureComplete,
    setCaptureComplete,
    sessionHydrated,
    catchRate: currentCatchRate,
    completedVocabularies,
    totalVocabularies,
    completedStageSteps,
    progressPercent,
    hintBalance,
    setHintBalance,
    comboCount,
    isListeningMuted,
    remainingListeningMuteMinutes,
    isTogglingListeningMode,
    toggleListeningMode,
    isSpeakingMuted,
    remainingSpeakingMuteMinutes,
    isTogglingSpeakingMode,
    toggleSpeakingMode,
    buffPetId,
    buffName,
    buffDescription,
    buffIcon,
    petXpMultiplier,
    petCatchBonus,
    petHintShield,
    petHintShieldConsumed,
    petReducePenalty,
    petEffectValidUntilUtc,
    vocabularySetTitle,
    vocabularySetTheme,
    backgroundImageUrl,
    markHintShieldConsumed,
  } = useQuizSession(sessionId, mode, initialSessionState);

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
  const milestonesInitializedRef = useRef(false);

  const [userPet, setUserPet] = useState<{
    id: number;
    name: string;
    imageUrl: string;
  } | null>(null);

  const [buffPet, setBuffPet] = useState<PetDto | null>(null);
  const [failedBgUrl, setFailedBgUrl] = useState<string | null>(null);
  const reviewLayoutRef = useRef<ReviewLayoutHandle | null>(null);

  const biomeBackdrop = mode === "learning"
    ? resolveBiomeBackdrop(vocabularySetTheme, backgroundImageUrl)
    : null;
  const activeBgImageUrl =
    biomeBackdrop?.imageUrl && biomeBackdrop.imageUrl !== failedBgUrl
      ? biomeBackdrop.imageUrl
      : null;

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
      audio.volume = soundEngine.getVoiceVolume();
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
      audio.volume = soundEngine.getVoiceVolume();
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
      sessionHydrated &&
      completedStageSteps === 0 &&
      encounteredPet &&
      !showIntro &&
      !encounterShownRef.current
    ) {
      encounterShownRef.current = true;
      setShowEncounterIntro(true);
    }
  }, [encounteredPet, showIntro, mode, sessionHydrated, completedStageSteps]);

  useEffect(() => {
    if (!sessionHydrated) return;
    if (!milestonesInitializedRef.current) {
      milestonesInitializedRef.current = true;
      for (const threshold of MILESTONE_PERCENTAGES) {
        if (progressPercent >= threshold) {
          reachedMilestones.current.add(threshold);
        }
      }
      return;
    }
    if (showEncounterIntro || showIntro || showRewardAnimation || progressPercent >= 100) return;
    for (const threshold of MILESTONE_PERCENTAGES) {
      if (progressPercent >= threshold && !reachedMilestones.current.has(threshold)) {
        reachedMilestones.current.add(threshold);
        setActiveMilestone(threshold);
        break;
      }
    }
  }, [sessionHydrated, progressPercent, showEncounterIntro, showIntro, showRewardAnimation]);

  const handleCloseReward = () => navigate(-1);

  const handleAnswer = useCallback(
    async (
      question: QuizQuestionDto,
      answer: string,
      onResult?: (isCorrect: boolean) => void,
      responseTimeSeconds?: number,
      usedHintCount?: number
    ): Promise<AnswerSubmissionResult | boolean> => {
      const result = await originalHandleAnswer(question, answer, onResult, responseTimeSeconds, usedHintCount);
      const isCorrect = typeof result === "boolean" ? result : result.isCorrect;
      const isNearMiss = typeof result === "object" && result !== null && "isNearMiss" in result && Boolean(result.isNearMiss);

      if (isCorrect) {
        if (question.isBonusChallenge) {
          soundEngine.playSfx("sfx_learn_bonus");
        } else {
          soundEngine.playSfx("sfx_learn_correct", { comboCount: comboCount + 1 });
        }
      } else if (isNearMiss) {
        soundEngine.playSfx("sfx_learn_nearmiss");
      } else {
        soundEngine.playSfx("sfx_learn_wrong");
      }
      return result;
    },
    [originalHandleAnswer, comboCount]
  );

  const handleSpeakingAnswer = useCallback(
    async (
      question: QuizQuestionDto,
      audioBlob: Blob,
      onResult?: (isCorrect: boolean) => void,
      responseTimeSeconds?: number,
      usedHintCount?: number
    ): Promise<AnswerSubmissionResult> => {
      const result = await originalHandleSpeakingAnswer(question, audioBlob, onResult, responseTimeSeconds, usedHintCount);
      if (result.isCorrect) {
        soundEngine.playSfx("sfx_learn_correct", { comboCount: comboCount + 1 });
      } else {
        soundEngine.playSfx("sfx_learn_wrong");
      }
      return result;
    },
    [originalHandleSpeakingAnswer, comboCount]
  );

  useEffect(() => {
    if (showRewardAnimation) {
      soundEngine.playSfx("sfx_learn_complete");
    }
  }, [showRewardAnimation]);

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
        audio.volume = soundEngine.getVoiceVolume();
        cardAudioRef.current = audio;
        audio.play().catch(() => { /* autoplay may be blocked on some browsers */ });
      }
    }, 600);
  }, []);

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
    <div className="h-[100dvh] w-full desk-bg flex flex-col items-center justify-center p-2 sm:p-4 relative overflow-hidden">
      {/* ── 2-Tier Biome Background Layer (Learning mode) ── */}
      {biomeBackdrop && (
        <div className="absolute inset-0 pointer-events-none select-none overflow-hidden" aria-hidden="true">
          <div
            className="absolute inset-0"
            style={{ background: biomeBackdrop.fallbackGradient }}
          />
          {activeBgImageUrl && (
            <img
              src={activeBgImageUrl}
              alt=""
              onError={() => setFailedBgUrl(activeBgImageUrl)}
              className="absolute inset-0 w-full h-full object-cover opacity-55"
            />
          )}
          {/* Atmospheric readability scrim so Grimoire Slate stays crisp */}
          <div
            className="absolute inset-0"
            style={{
              background:
                "radial-gradient(circle at 50% 45%, rgba(16, 18, 28, 0.22) 0%, rgba(12, 14, 22, 0.56) 100%)",
            }}
          />
        </div>
      )}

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
          petHintShieldConsumed={petHintShieldConsumed}
          petReducePenalty={petReducePenalty}
        />
      )}

      {/* ── Main Grimoire Slate Container ── */}
      <div className="double-ink w-full max-w-[1680px] h-full flex flex-col overflow-hidden relative z-10">
        {/* Top Session Utility Strip */}
        <div
          className="flex items-center justify-between px-3 sm:px-4 py-2 border-b-2 gap-2"
          style={{
            backgroundColor: "var(--ws-paper-back)",
            borderColor: "var(--ws-border-soft)",
          }}
        >
          <button
            type="button"
            onClick={() => navigate(-1)}
            className="desk-tool px-3 py-1 font-pixel text-sm font-bold cursor-pointer shrink-0"
          >
            {t("session.exit")}
          </button>
          <span
            className="font-pixel text-sm uppercase tracking-widest font-bold truncate"
            style={{ color: "var(--ws-ink-muted)" }}
          >
            {mode === "learning"
              ? (vocabularySetTitle || t("session.mode_learning"))
              : t("session.mode_review")}
          </span>
          {biomeBackdrop ? (
            <span
              className="hidden sm:inline-flex items-center gap-1.5 px-2.5 py-0.5 border-2 font-pixel text-xs font-bold shrink-0"
              style={{
                backgroundColor: "var(--ws-paper)",
                borderColor: biomeBackdrop.accentColor,
                color: biomeBackdrop.accentColor,
              }}
            >
              {isEn ? biomeBackdrop.regionEn : biomeBackdrop.regionVi}
            </span>
          ) : (
            <span className="w-20 hidden sm:inline-block" aria-hidden="true" />
          )}
        </div>

        {/* Progress bar — always shown */}
        <PokemonProgressBar
          progressPercent={progressPercent}
          completedVocabularies={completedVocabularies}
          totalVocabularies={totalVocabularies}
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
              <div className="h-full ledger-box flex items-center justify-center">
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
                className="h-full border-2 overflow-hidden"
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
                  handleSpeakingAnswer={handleSpeakingAnswer}
                  confirmAndNext={confirmAndNext}
                  showPopup={handleShowPopup}
                  hintBalance={hintBalance}
                  setHintBalance={setHintBalance}
                  sessionId={sessionId}
                  petHintShield={petHintShield}
                  petHintShieldConsumed={petHintShieldConsumed}
                  petEffectValidUntilUtc={petEffectValidUntilUtc}
                  onHintShieldConsumed={markHintShieldConsumed}
                  comboCount={comboCount}
                  isListeningMuted={isListeningMuted}
                  remainingListeningMuteMinutes={remainingListeningMuteMinutes}
                  isTogglingListeningMode={isTogglingListeningMode}
                  onToggleListeningMode={toggleListeningMode}
                  isSpeakingMuted={isSpeakingMuted}
                  remainingSpeakingMuteMinutes={remainingSpeakingMuteMinutes}
                  isTogglingSpeakingMode={isTogglingSpeakingMode}
                  onToggleSpeakingMode={toggleSpeakingMode}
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
              handleSpeakingAnswer={handleSpeakingAnswer}
              confirmAndNext={confirmAndNext}
              showPopup={handleShowPopup}
              hintBalance={hintBalance}
              setHintBalance={setHintBalance}
              sessionId={sessionId}
              petHintShield={petHintShield}
              petHintShieldConsumed={petHintShieldConsumed}
              petEffectValidUntilUtc={petEffectValidUntilUtc}
              onHintShieldConsumed={markHintShieldConsumed}
              userPet={userPet}
              comboCount={comboCount}
              isListeningMuted={isListeningMuted}
              remainingListeningMuteMinutes={remainingListeningMuteMinutes}
              isTogglingListeningMode={isTogglingListeningMode}
              onToggleListeningMode={toggleListeningMode}
              isSpeakingMuted={isSpeakingMuted}
              remainingSpeakingMuteMinutes={remainingSpeakingMuteMinutes}
              isTogglingSpeakingMode={isTogglingSpeakingMode}
              onToggleSpeakingMode={toggleSpeakingMode}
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
              className="double-ink p-6 sm:p-8 font-pixel text-center w-full max-w-lg"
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
                    className="text-xs border-2 px-2 py-0.5 font-bitmap font-bold uppercase"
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
                  type="button"
                  onClick={() => playWordAudio(answeredQuestion.word ?? "", answeredQuestion.pronunciationUrl)}
                  disabled={isPlayingWordAudio}
                  className="desk-tool disabled:opacity-50 p-1.5 cursor-pointer"
                  style={{ color: "var(--ws-brass)" }}
                  title={t("session.play_word_title")}
                  aria-label={t("session.play_word_title")}
                >
                  <PixelSpeakerIcon
                    size={16}
                    active={isPlayingWordAudio}
                    className={isPlayingWordAudio ? "animate-pulse" : ""}
                  />
                </button>
              </div>

              <p className="text-lg sm:text-xl mb-2 font-noto font-medium" style={{ color: "var(--ws-ink)" }}>
                {t("session.meaning_label", { meaning: answeredQuestion.meaning })}
              </p>

              <div className="flex justify-center gap-3 text-xs mb-4 flex-wrap">
                {answeredQuestion.pronunciation && (
                  <span
                    className="font-mono px-2 py-0.5 border"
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
                    className="italic px-2 py-0.5 border"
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
                  className="w-28 h-28 object-contain mx-auto mb-4 border-2 p-1 bg-[var(--ws-paper-alt)]"
                  style={{ borderColor: "var(--ws-border-soft)" }}
                />
              )}

              {/* Description */}
              {answeredQuestion.description && (
                <div
                  className="ledger-box border-l-4 p-3 mb-3 text-left"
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
                  className="ledger-box flex items-start gap-2 border-l-4 p-3 mb-4 text-left"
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
                    type="button"
                    onClick={() => playExampleAudio(
                      answeredQuestion.exampleSentence!,
                      answeredQuestion.exampleSentenceAudioUrl
                    )}
                    disabled={isPlayingExampleAudio}
                    className="desk-tool disabled:opacity-50 p-1.5 flex-shrink-0 self-center cursor-pointer"
                    style={{ color: "var(--ws-soul)" }}
                    title={t("session.play_example_title")}
                    aria-label={t("session.play_example_title")}
                  >
                    <PixelSpeakerIcon
                      size={16}
                      active={isPlayingExampleAudio}
                      className={isPlayingExampleAudio ? "animate-pulse" : ""}
                    />
                  </button>
                </div>
              )}

              <SoulButton
                type="button"
                variant="soul"
                size="md"
                fullWidth
                onClick={confirmAndNext}
                className="mt-2"
              >
                {t("session.next_btn")}
              </SoulButton>
            </motion.div>
          </motion.div>
        )}
      </AnimatePresence>
    </div>
  );
};

export default LearningSession;
