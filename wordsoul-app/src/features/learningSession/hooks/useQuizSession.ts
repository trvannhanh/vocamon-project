import { useCallback, useEffect, useRef, useState } from "react";
import i18n from "../../../i18n";
import {
  fetchLearningSessionById,
  fetchQuizOfSession,
  completeLearningSession,
  completeReviewSession,
  answerQuiz,
  setLearningSessionListeningMode,
} from "../../../services/learningSession";
import { getCurrentUser } from "../../../services/user";
import { fetchPetById } from "../../../services/pet";
import { toast } from "../../../shared/toast";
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
import { computeListeningCooldownState, mergeListeningModeQuestions } from "./listeningCooldown";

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
  petReducePenalty?: boolean;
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
    petReducePenalty: initialSessionState?.petReducePenalty,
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
          petReducePenalty: detail.petReducePenalty ?? prev.petReducePenalty,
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
      } catch (e) {
         console.warn("Could not fetch user hints", e);
      }
    };
    fetchUserHints();
  }, []);

  useEffect(() => {
    if (!listeningMutedUntilUtc) return;
    const targetMs = new Date(listeningMutedUntilUtc).getTime();
    const currentMs = Date.now();
    setNowMs(currentMs);
    if (Number.isNaN(targetMs) || targetMs <= currentMs) {
      return;
    }
    const timeoutId = window.setTimeout(() => {
      setNowMs(Date.now());
    }, targetMs - currentMs + 250);
    return () => window.clearTimeout(timeoutId);
  }, [listeningMutedUntilUtc]);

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


      let submissionId = submissionIdsRef.current.get(question);
      if (!submissionId) {
        submissionId = crypto.randomUUID();
        submissionIdsRef.current.set(question, submissionId);
      }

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

      // ── Debug log ──
      console.group(`📤 [AnswerRequest] Q${currentQuestionIndex + 1}/${questionsBatch.length}`);
      console.groupEnd();

      const response: AnswerResponseDto = await answerQuiz(sessionId, requestPayload);
      submissionIdsRef.current.delete(question);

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

      // If near-miss allows immediate retry, keep current state and prompt user to re-type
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
        };
      }

      // The answer is intentionally absent from recall-question payloads.
      // Reveal it only after the server has graded the submission.
      question.word = response.correctAnswer;

      if (response.isCorrect) {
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
      };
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
  }, [sessionId, currentQuestionIndex, questionsBatch.length, mode]);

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

  const {
    isMuted: isListeningMuted,
    remainingMinutes: remainingListeningMuteMinutes,
  } = computeListeningCooldownState(listeningMutedUntilUtc, nowMs);


  useEffect(() => {
    if (questionsBatch.length === 0 && currentQuestion === null && !loading && !sessionData) {
      handleCompleteSession();
    }
  }, [questionsBatch.length, currentQuestion, loading, sessionData, handleCompleteSession]);


  return {
    currentQuestion,
    loading,
    error,
    handleAnswer,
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
    // ── Buff fields ──
    buffPetId: sessionMeta.buffPetId,
    buffName: sessionMeta.buffName,
    buffDescription: sessionMeta.buffDescription,
    buffIcon: sessionMeta.buffIcon,
    petXpMultiplier: sessionMeta.petXpMultiplier,
    petCatchBonus: sessionMeta.petCatchBonus,
    petHintShield: sessionMeta.petHintShield,
    petReducePenalty: sessionMeta.petReducePenalty,
  };
};
