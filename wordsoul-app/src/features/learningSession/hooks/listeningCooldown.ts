import {
  QuestionTypeEnum,
  QuestionVariantEnum,
  type QuizQuestionDto,
} from "../../../types/LearningSessionDto";

export interface ListeningCooldownState {
  isMuted: boolean;
  remainingMinutes: number;
}

export function computeListeningCooldownState(
  listeningMutedUntilUtc: string | null | undefined,
  nowMs: number
): ListeningCooldownState {
  if (!listeningMutedUntilUtc) {
    return { isMuted: false, remainingMinutes: 0 };
  }

  const targetMs = new Date(listeningMutedUntilUtc).getTime();
  if (Number.isNaN(targetMs) || targetMs <= nowMs) {
    return { isMuted: false, remainingMinutes: 0 };
  }

  return {
    isMuted: true,
    remainingMinutes: Math.max(1, Math.ceil((targetMs - nowMs) / 60000)),
  };
}

export function mergeListeningModeQuestions(
  currentBatch: QuizQuestionDto[],
  currentQuestionIndex: number,
  refreshedQuestions: QuizQuestionDto[]
): QuizQuestionDto[] {
  if (currentBatch.length === 0) {
    return currentBatch;
  }

  const refreshedByVocabId = new Map<number, QuizQuestionDto>();
  for (const question of refreshedQuestions) {
    if (!question.isBonusChallenge) {
      refreshedByVocabId.set(question.vocabularyId, question);
    }
  }

  return currentBatch.map((item, idx) => {
    if (idx < currentQuestionIndex || item.isBonusChallenge) {
      return item;
    }

    const refreshed = refreshedByVocabId.get(item.vocabularyId);
    if (!refreshed) {
      return item;
    }

    const isItemAudioStage =
      item.questionType === QuestionTypeEnum.Listening ||
      item.variant === QuestionVariantEnum.RecallFromMeaning;
    const isRefreshedAudioStage =
      refreshed.questionType === QuestionTypeEnum.Listening ||
      refreshed.variant === QuestionVariantEnum.RecallFromMeaning;

    return isItemAudioStage && isRefreshedAudioStage ? refreshed : item;
  });
}
