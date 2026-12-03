import { useCallback, useEffect, useRef, useState } from "react";
import i18n from "../../../i18n";
import {
  fetchLearningSessionById,
  fetchQuizOfSession,
  completeLearningSession,
  completeReviewSession,
  answerQuiz,
  submitSpeakingAnswer,
  setLearningSessionListeningMode,
  setLearningSessionSpeakingMode,
} from "../../../services/learningSession";
import { extractApiError } from "../../../shared/errors";
import { getCurrentUser } from "../../../services/user";
import { fetchPetById } from "../../../services/pet";
import { toast } from "../../../shared/toast";
import { applyRevealedAnswerToQuestion } from "../components/answerFeedbackState";
import {
  QuestionPhaseEnum,
  type AnswerResponseDto,
  type AnswerSubmissionResult,
  type CompleteLearningSessionResponseDto,
  type CompleteReviewSessionResponseDto,
  type LearningSessionDto,
  type QuizQuestionDto,
} from "../../../types/LearningSessionDto";
import type { AnswerRequestDto } from "../../../types/LearningSessionDto";
import {
  computeMediaCooldownState,
  mergeListeningModeQuestions,
  mergeSpeakingModeQuestions,
} from "./listeningCooldown";

interface SessionRuntimeMeta {
  petId?: number;
  catchRate: number;
  completedVocabularies: number;
  totalVocabularies: number;
  completedStageSteps: number;
  totalStageSteps: number;
  progressPercent: number;
  buffPetId?: number;
  buffName?: string;
  buffDescription?: string;
  buffIcon?: string;
  petXpMultiplier?: number;
  petCatchBonus?: number;
  petHintShield?: boolean;
  petHintShieldConsumed?: boolean;
  petReducePenalty?: boolean;
  petEffectValidUntilUtc?: string | null;
  vocabularySetId?: number | null;
  vocabularySetTitle?: string | null;
  vocabularySetTheme?: string | null;
  backgroundImageUrl?: string | null;
}

export const useQuizSession = (
  sessionId: number,
  mode: "learning" | "review",
  initialSessionState?: Partial<LearningSessionDto>,
) => {
  const [sessionMeta, setSessionMeta] = useState<SessionRuntimeMeta>(() => ({
    petId: initialSessionState?.petId,
    catchRate: initialSessionState?.catchRate ?? 0,
    completedVocabularies: initialSessionState?.completedVocabularies ?? 0,
    totalVocabularies:
      initialSessionState?.totalVocabularies ??
      initialSessionState?.vocabularyIds?.length ??
      0,
    completedStageSteps: initialSessionState?.completedStageSteps ?? 0,
    totalStageSteps: initialSessionState?.totalStageSteps ?? 0,
    progressPercent: initialSessionState?.progressPercent ?? 0,
    buffPetId: initialSessionState?.buffPetId,
    buffName: initialSessionState?.buffName,
    buffDescription: initialSessionState?.buffDescription,
    buffIcon: initialSessionState?.buffIcon,
    petXpMultiplier: initialSessionState?.petXpMultiplier,
    petCatchBonus: initialSessionState?.petCatchBonus,
    petHintShield: initialSessionState?.petHintShield,
    petHintShieldConsumed: initialSessionState?.petHintShieldConsumed,
    petReducePenalty: initialSessionState?.petReducePenalty,
    petEffectValidUntilUtc: initialSessionState?.petEffectValidUntilUtc,
    vocabularySetId: initialSessionState?.vocabularySetId,
    vocabularySetTitle: initialSessionState?.vocabularySetTitle,
    vocabularySetTheme: initialSessionState?.vocabularySetTheme,
    backgroundImageUrl: initialSessionState?.backgroundImageUrl,
  }));
  const [sessionHydrated, setSessionHydrated] = useState(
    () =>
      typeof initialSessionState?.totalStageSteps === "number" &&
      initialSessionState.totalStageSteps > 0
  );
  const [questionsBatch, setQuestionsBatch] = useState<QuizQuestionDto[]>([]);
  const [currentQuestionIndex, setCurrentQuestionIndex] = useState(0);
  const [currentQuestion, setCurrentQuestion] = useState<QuizQuestionDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [sessionData, setSessionData] = useState<
    CompleteLearningSessionResponseDto | CompleteReviewSessionResponseDto | null
  >(null);
  const [levelFeedback, setLevelFeedback] = useState<{
    message: string;
    isCompleted?: boolean;
  } | null>(null);
  const [encounteredPet, setEncounteredPet] = useState<{
    id: number;
    name: string;
    imageUrl: string;
  } | null>(null);
  const [showRewardAnimation, setShowRewardAnimation] = useState(false);
  const [captureComplete, setCaptureComplete] = useState(false);
  const [hintBalance, setHintBalance] = useState<number>(0);
  const [comboCount, setComboCount] = useState(0);
  const [listeningMutedUntilUtc, setListeningMutedUntilUtc] = useState<string | null>(null);
  const [isTogglingListeningMode, setIsTogglingListeningMode] = useState(false);
  const [speakingMutedUntilUtc, setSpeakingMutedUntilUtc] = useState<string | null>(null);
  const [isTogglingSpeakingMode, setIsTogglingSpeakingMode] = useState(false);
  const [nowMs, setNowMs] = useState(() => Date.now());
  const submissionIdsRef = useRef(new WeakMap<QuizQuestionDto, string>());

  useEffect(() => {
    let active = true;
    const hydrateSession = async () => {
      try {
        const detail = await fetchLearningSessionById(sessionId);
        if (!active) return;
        setSessionMeta((prev) => ({
          petId: detail.petId ?? prev.petId,
          catchRate: detail.catchRate ?? prev.catchRate,
          completedVocabularies: detail.completedVocabularies ?? prev.completedVocabularies,
          totalVocabularies:
            detail.totalVocabularies ??
            detail.vocabularyIds?.length ??
            prev.totalVocabularies,
          completedStageSteps: detail.completedStageSteps ?? prev.completedStageSteps,
          totalStageSteps: detail.totalStageSteps ?? prev.totalStageSteps,
          progressPercent: detail.progressPercent ?? prev.progressPercent,
          buffPetId: detail.buffPetId ?? prev.buffPetId,
          buffName: detail.buffName ?? prev.buffName,
          buffDescription: detail.buffDescription ?? prev.buffDescription,
          buffIcon: detail.buffIcon ?? prev.buffIcon,
          petXpMultiplier: detail.petXpMultiplier ?? prev.petXpMultiplier,
          petCatchBonus: detail.petCatchBonus ?? prev.petCatchBonus,
          petHintShield: detail.petHintShield ?? prev.petHintShield,
          petHintShieldConsumed:
            detail.petHintShieldConsumed ?? prev.petHintShieldConsumed,
          petReducePenalty: detail.petReducePenalty ?? prev.petReducePenalty,
          petEffectValidUntilUtc:
            detail.petEffectValidUntilUtc ?? prev.petEffectValidUntilUtc,
          vocabularySetId: detail.vocabularySetId ?? prev.vocabularySetId,
          vocabularySetTitle: detail.vocabularySetTitle ?? prev.vocabularySetTitle,
          vocabularySetTheme: detail.vocabularySetTheme ?? prev.vocabularySetTheme,
          backgroundImageUrl: detail.backgroundImageUrl ?? prev.backgroundImageUrl,
        }));
      } catch (e) {
        console.warn("Could not hydrate learning session metadata", e);
      } finally {
        if (active) {
          setSessionHydrated(true);
        }
      }
    };
    hydrateSession();
    return () => {
      active = false;
    };
  }, [sessionId]);

  useEffect(() => {
    if (mode !== "learning" || !sessionMeta.petId) return;
    let active = true;
    fetchPetById(sessionMeta.petId)
      .then((pet) => {
        if (!active) return;
        setEncounteredPet({
          id: pet.id,
          name: pet.name,
          imageUrl: pet.imageUrl || "https://via.placeholder.com/100",
        });
      })
      .catch((petError) => {
        console.warn("Failed to load pet:", petError);
      });
    return () => {
      active = false;
    };
  }, [mode, sessionMeta.petId]);

  useEffect(() => {
    const fetchUserHints = async () => {
      try {
         const user = await getCurrentUser();
         setHintBalance(user.hintBalance || 0);
         setListeningMutedUntilUtc(user.listeningMutedUntilUtc ?? null);
         setSpeakingMutedUntilUtc(user.speakingMutedUntilUtc ?? null);
      } catch (e) {
         console.warn("Could not fetch user hints", e);
      }
    };
    fetchUserHints();
  }, []);

  useEffect(() => {
    const timestamps = [listeningMutedUntilUtc, speakingMutedUntilUtc]
      .filter((ts): ts is string => Boolean(ts))
      .map((ts) => new Date(ts).getTime())
      .filter((targetMs) => !Number.isNaN(targetMs));
    if (timestamps.length === 0) return;

    const currentMs = Date.now();
    setNowMs(currentMs);
    const futureTargets = timestamps.filter((targetMs) => targetMs > currentMs);
    if (futureTargets.length === 0) return;

    const nearestTargetMs = Math.min(...futureTargets);
    const timeoutId = window.setTimeout(() => {
      setNowMs(Date.now());
    }, Math.min(nearestTargetMs - currentMs + 250, 2_147_483_647));
    return () => window.clearTimeout(timeoutId);
  }, [listeningMutedUntilUtc, speakingMutedUntilUtc]);

  const handleCompleteSession = useCallback(async () => {
    try {
      setLoading(true);
      let data;

      if (mode === "learning") {
        data = await completeLearningSession(sessionId);
        setShowRewardAnimation(true);
      } else {
        data = await completeReviewSession(sessionId);
        setShowRewardAnimation(true);
      }

      setSessionData(data);
      setSessionMeta((prev) => ({
        ...prev,
        completedVocabularies: prev.totalVocabularies,
        completedStageSteps: prev.totalStageSteps,
        progressPercent: 100,
      }));
      setCurrentQuestion(null);
      setQuestionsBatch([]);
      setCurrentQuestionIndex(0);
    } catch (err) {
      setError("Failed to complete session");
      console.error("Complete session error:", err);
    } finally {
      setLoading(false);
    }
  }, [sessionId, mode]);

  const loadNewQuestionsBatch = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);

      const questions = await fetchQuizOfSession(sessionId);

      if (questions.length === 0) {
        await handleCompleteSession();
        setCurrentQuestion(null);
        setQuestionsBatch([]);
        return;
      }

      setQuestionsBatch(questions);
      setCurrentQuestionIndex(0);
      setCurrentQuestion(questions[0]);
    } catch (err) {
      setError("Failed to load quiz questions");
      console.error("Load questions error:", err);
    } finally {
      setLoading(false);
    }
  }, [sessionId, handleCompleteSession]);

  const loadNextQuestion = useCallback(() => {
    if (questionsBatch.length === 0) {
      return;
    }

    const nextIndex = currentQuestionIndex + 1;

    if (nextIndex >= questionsBatch.length) {
      loadNewQuestionsBatch();
    } else {
      setCurrentQuestionIndex(nextIndex);
      setCurrentQuestion(questionsBatch[nextIndex]);
    }
  }, [questionsBatch, currentQuestionIndex, loadNewQuestionsBatch]);

  useEffect(() => {
    loadNewQuestionsBatch();
  }, [loadNewQuestionsBatch]);

  const applyAnswerResponse = useCallback((
    question: QuizQuestionDto,
    response: AnswerResponseDto,
    onResult?: (isCorrect: boolean) => void
  ): AnswerSubmissionResult => {
    setSessionMeta((prev) => ({
      ...prev,
      catchRate:
        response.catchRate !== undefined && response.catchRate !== null
          ? response.catchRate
          : prev.catchRate,
      completedVocabularies:
        typeof response.completedVocabularies === "number"
          ? response.completedVocabularies
          : prev.completedVocabularies,
      totalVocabularies:
        typeof response.totalVocabularies === "number" && response.totalVocabularies > 0
          ? response.totalVocabularies
          : prev.totalVocabularies,
      completedStageSteps:
        typeof response.completedStageSteps === "number"
          ? response.completedStageSteps
          : prev.completedStageSteps,
      totalStageSteps:
        typeof response.totalStageSteps === "number" && response.totalStageSteps > 0
          ? response.totalStageSteps
          : prev.totalStageSteps,
      progressPercent:
        typeof response.progressPercent === "number"
          ? response.progressPercent
          : prev.progressPercent,
    }));

    if (response.allowImmediateRetry) {
      setLevelFeedback({
        message: response.feedbackHint || i18n.t("learning:quiz.near_miss", "Gần đúng rồi! Hãy kiểm tra lại chính tả."),
      });
      setTimeout(() => setLevelFeedback(null), 3000);
      return {
        isCorrect: false,
        allowImmediateRetry: true,
        feedbackHint: response.feedbackHint,
        answerOutcome: response.answerOutcome,
        pronunciationScore: response.pronunciationScore,
      };
    }

    // The answer is intentionally absent from recall-question payloads.
    // Reveal it only after the server has graded the submission.
    applyRevealedAnswerToQuestion(question, response.correctAnswer);

    if (response.isBonusChallenge && response.feedbackHint) {
      setLevelFeedback({
        message: response.feedbackHint,
      });
    } else if (response.isCorrect) {
      setComboCount(c => c + 1);
      if (response.isVocabularyCompleted) {
        setLevelFeedback({
          message: mode === "review"
            ? i18n.t("learning:quiz.remembered", { word: response.correctAnswer })
            : i18n.t("learning:quiz.completed_word", { word: response.correctAnswer }),
          isCompleted: true,
        });
      } else {
        setLevelFeedback({
          message: question.phase === QuestionPhaseEnum.Feedback
            ? i18n.t("learning:quiz.reviewed_continue")
            : i18n.t("learning:quiz.correct_next"),
        });
      }
    } else {
      setComboCount(0);
      setLevelFeedback({
        message: mode === "review"
          ? i18n.t("learning:quiz.not_remembered", { word: response.correctAnswer })
          : i18n.t("learning:quiz.try_again_word", { word: response.correctAnswer }),
      });
    }

    onResult?.(response.isCorrect);
    setTimeout(() => setLevelFeedback(null), 3000);

    return {
      isCorrect: response.isCorrect,
      allowImmediateRetry: false,
      feedbackHint: response.feedbackHint,
      answerOutcome: response.answerOutcome,
      isBonusChallenge: response.isBonusChallenge,
      bonusCatchRateAwarded: response.bonusCatchRateAwarded,
      pronunciationScore: response.pronunciationScore,
    };
  }, [mode]);

  const getOrCreateSubmissionId = useCallback((question: QuizQuestionDto) => {
    let submissionId = submissionIdsRef.current.get(question);
    if (!submissionId) {
      submissionId = crypto.randomUUID();
      submissionIdsRef.current.set(question, submissionId);
    }
    return submissionId;
  }, []);

  const handleAnswer = useCallback(async (
    question: QuizQuestionDto,
    answer: string,
    onResult?: (isCorrect: boolean) => void,
    responseTimeSeconds?: number,
    usedHintCount = 0
  ): Promise<AnswerSubmissionResult> => {
    try {
      setLoading(true);
      setError(null);

      const submissionId = getOrCreateSubmissionId(question);

      const requestPayload: AnswerRequestDto = {
        submissionId,
        vocabularyId: question.vocabularyId,
        questionType: question.questionType,
        variant: question.variant,
        isBonusChallenge: question.isBonusChallenge || question.phase === QuestionPhaseEnum.BonusChallenge,
        answer,
        responseTimeSeconds: responseTimeSeconds ?? 0,
        hintCount: usedHintCount,
      };

      console.group(`📤 [AnswerRequest] Q${currentQuestionIndex + 1}/${questionsBatch.length}`);
      console.groupEnd();

      const response: AnswerResponseDto = await answerQuiz(sessionId, requestPayload);
      submissionIdsRef.current.delete(question);
      return applyAnswerResponse(question, response, onResult);
    } catch (err) {
      setError(i18n.t("learning:quiz.process_error"));
      console.error("Answer error:", err);
      onResult?.(false);
      return {
        isCorrect: false,
        allowImmediateRetry: false,
      };
    } finally {
      setLoading(false);
    }
  }, [sessionId, currentQuestionIndex, questionsBatch.length, getOrCreateSubmissionId, applyAnswerResponse]);

  const handleSpeakingAnswer = useCallback(async (
    question: QuizQuestionDto,
    audioBlob: Blob,
    onResult?: (isCorrect: boolean) => void,
    responseTimeSeconds?: number,
    usedHintCount = 0
  ): Promise<AnswerSubmissionResult> => {
    try {
      const submissionId = getOrCreateSubmissionId(question);
      const response = await submitSpeakingAnswer(sessionId, {
        submissionId,
        vocabularyId: question.vocabularyId,
        audio: audioBlob,
        responseTimeSeconds: responseTimeSeconds ?? 0,
        hintCount: usedHintCount,
      });
      submissionIdsRef.current.delete(question);
      return applyAnswerResponse(question, response, onResult);
    } catch (err) {
      const apiError = extractApiError(err);
      console.error("Speaking answer error:", err);
      return {
        isCorrect: false,
        allowImmediateRetry: false,
        speakingUnavailable: true,
        feedbackHint: apiError.message || i18n.t("learning:answer.speaking_unavailable"),
      };
    }
  }, [sessionId, getOrCreateSubmissionId, applyAnswerResponse]);

  // Called by AnswerScreen when user clicks "Tiếp theo" — loads next question
  const confirmAndNext = useCallback(() => {
    loadNextQuestion();
  }, [loadNextQuestion]);

  const toggleListeningMode = useCallback(async (isMuted: boolean) => {
    if (isTogglingListeningMode) return;
    try {
      setIsTogglingListeningMode(true);
      const response = await setLearningSessionListeningMode(sessionId, isMuted);
      setListeningMutedUntilUtc(response.listeningMutedUntilUtc ?? null);
      setNowMs(Date.now());

      if (questionsBatch.length > 0) {
        const updatedBatch = mergeListeningModeQuestions(
          questionsBatch,
          currentQuestionIndex,
          response.questions
        );
        setQuestionsBatch(updatedBatch);
        setCurrentQuestion(updatedBatch[currentQuestionIndex] ?? null);
      }
    } catch (err) {
      console.error("Failed to toggle listening mode", err);
      toast.error(i18n.t("learning:answer.listening_mute_error"));
    } finally {
      setIsTogglingListeningMode(false);
    }
  }, [isTogglingListeningMode, sessionId, questionsBatch, currentQuestionIndex]);

  const toggleSpeakingMode = useCallback(async (isMuted: boolean) => {
    if (isTogglingSpeakingMode) return;
    try {
      setIsTogglingSpeakingMode(true);
      const response = await setLearningSessionSpeakingMode(sessionId, isMuted);
      setSpeakingMutedUntilUtc(response.speakingMutedUntilUtc ?? null);
      setNowMs(Date.now());

      if (questionsBatch.length > 0) {
        const updatedBatch = mergeSpeakingModeQuestions(
          questionsBatch,
          currentQuestionIndex,
          response.questions
        );
        setQuestionsBatch(updatedBatch);
        setCurrentQuestion(updatedBatch[currentQuestionIndex] ?? null);
      }
    } catch (err) {
      console.error("Failed to toggle speaking mode", err);
      toast.error(i18n.t("learning:answer.speaking_mute_error"));
    } finally {
      setIsTogglingSpeakingMode(false);
    }
  }, [isTogglingSpeakingMode, sessionId, questionsBatch, currentQuestionIndex]);

  const {
    isMuted: isListeningMuted,
    remainingMinutes: remainingListeningMuteMinutes,
  } = computeMediaCooldownState(listeningMutedUntilUtc, nowMs);

  const {
    isMuted: isSpeakingMuted,
    remainingMinutes: remainingSpeakingMuteMinutes,
  } = computeMediaCooldownState(speakingMutedUntilUtc, nowMs);


  useEffect(() => {
    if (questionsBatch.length === 0 && currentQuestion === null && !loading && !sessionData) {
      handleCompleteSession();
    }
  }, [questionsBatch.length, currentQuestion, loading, sessionData, handleCompleteSession]);


  const markHintShieldConsumed = useCallback(() => {
    setSessionMeta((prev) => ({
      ...prev,
      petHintShieldConsumed: true,
    }));
  }, []);

  return {
    currentQuestion,
    loading,
    error,
    handleAnswer,
    handleSpeakingAnswer,
    confirmAndNext,
    sessionData,
    levelFeedback,
    progress: {
      current: currentQuestionIndex + 1,
      total: questionsBatch.length,
    },
    encounteredPet,
    showRewardAnimation,
    captureComplete,
    setCaptureComplete,
    loadNextQuestion,
    sessionHydrated,
    petId: sessionMeta.petId,
    catchRate: sessionMeta.catchRate,
    completedVocabularies: sessionMeta.completedVocabularies,
    totalVocabularies: sessionMeta.totalVocabularies,
    completedStageSteps: sessionMeta.completedStageSteps,
    totalStageSteps: sessionMeta.totalStageSteps,
    progressPercent: sessionMeta.progressPercent,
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
    // ── Buff fields ──
    buffPetId: sessionMeta.buffPetId,
    buffName: sessionMeta.buffName,
    buffDescription: sessionMeta.buffDescription,
    buffIcon: sessionMeta.buffIcon,
    petXpMultiplier: sessionMeta.petXpMultiplier,
    petCatchBonus: sessionMeta.petCatchBonus,
    petHintShield: sessionMeta.petHintShield,
    petHintShieldConsumed: sessionMeta.petHintShieldConsumed,
    petReducePenalty: sessionMeta.petReducePenalty,
    petEffectValidUntilUtc: sessionMeta.petEffectValidUntilUtc,
    vocabularySetId: sessionMeta.vocabularySetId,
    vocabularySetTitle: sessionMeta.vocabularySetTitle,
    vocabularySetTheme: sessionMeta.vocabularySetTheme,
    backgroundImageUrl: sessionMeta.backgroundImageUrl,
    markHintShieldConsumed,
  };
};
