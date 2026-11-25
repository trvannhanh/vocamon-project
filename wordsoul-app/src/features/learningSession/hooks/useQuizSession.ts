import { useCallback, useEffect, useRef, useState } from "react";
import i18n from "../../../i18n";
import { fetchQuizOfSession, completeLearningSession, completeReviewSession, answerQuiz, setLearningSessionListeningMode } from "../../../services/learningSession";
import { getCurrentUser } from "../../../services/user";
import { fetchPetById } from "../../../services/pet";
import { toast } from "../../../shared/toast";
import { QuestionPhaseEnum, type AnswerResponseDto, type AnswerSubmissionResult, type CompleteLearningSessionResponseDto, type CompleteReviewSessionResponseDto, type QuizQuestionDto } from "../../../types/LearningSessionDto";
import type { AnswerRequestDto } from "../../../types/LearningSessionDto";
import { computeListeningCooldownState, mergeListeningModeQuestions } from "./listeningCooldown";

export const useQuizSession = (
  sessionId: number,
  mode: "learning" | "review",
  petId?: number,
  initialCatchRate?: number,
  currentCorrectAnswered?: number,
  setCurrentCorrectAnswered?: (value: number) => void,

  initialBuffPetId?: number,
  initialBuffName?: string,
  initialBuffDescription?: string,
  initialBuffIcon?: string,
  initialPetXpMultiplier?: number,
  initialPetCatchBonus?: number,
  initialPetHintShield?: boolean,
  initialPetReducePenalty?: boolean,
) => {
  const buffPetId = initialBuffPetId;
  const buffName = initialBuffName;
  const buffDescription = initialBuffDescription;
  const buffIcon = initialBuffIcon;
  const petXpMultiplier = initialPetXpMultiplier;
  const petCatchBonus = initialPetCatchBonus;
  const petHintShield = initialPetHintShield;
  const petReducePenalty = initialPetReducePenalty;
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
  const [catchRate, setCatchRate] = useState<number>(initialCatchRate || 0);
  const [hintBalance, setHintBalance] = useState<number>(0);
  const [comboCount, setComboCount] = useState(0);
  const [listeningMutedUntilUtc, setListeningMutedUntilUtc] = useState<string | null>(null);
  const [isTogglingListeningMode, setIsTogglingListeningMode] = useState(false);
  const [nowMs, setNowMs] = useState(() => Date.now());
  const submissionIdsRef = useRef(new WeakMap<QuizQuestionDto, string>());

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

      if (mode === "learning" && petId) {
        try {
          const pet = await fetchPetById(petId);
          setEncounteredPet({
            id: pet.id,
            name: pet.name,
            imageUrl: pet.imageUrl || "https://via.placeholder.com/100",
          });
        } catch (petError) {
          console.warn("Failed to load pet:", petError);
        }
      }
    } catch (err) {
      setError("Failed to load quiz questions");
      console.error("Load questions error:", err);
    } finally {
      setLoading(false);
    }
  }, [sessionId, mode, petId, handleCompleteSession]);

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
      if (response.catchRate !== undefined && response.catchRate !== null) {
        setCatchRate(response.catchRate);
      }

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

      if (setCurrentCorrectAnswered) {
        setCurrentCorrectAnswered(
          Math.max(0, Math.min(25, (currentCorrectAnswered || 0) + (response.isCorrect ? 1 : -1)))
        );
      }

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
  }, [sessionId, currentQuestionIndex, questionsBatch.length, currentCorrectAnswered, setCurrentCorrectAnswered, mode]);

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
    catchRate,
    hintBalance,
    setHintBalance,
    comboCount,
    isListeningMuted,
    remainingListeningMuteMinutes,
    isTogglingListeningMode,
    toggleListeningMode,
    // ── Buff fields ──
    buffPetId,
    buffName,
    buffDescription,
    buffIcon,
    petXpMultiplier,
    petCatchBonus,
    petHintShield,
    petReducePenalty,
  };
};
