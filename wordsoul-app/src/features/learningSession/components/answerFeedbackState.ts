import { QuestionVariantEnum, type QuizQuestionDto } from "../../../types/LearningSessionDto";

export type AnswerFeedbackState = "correct" | "wrong" | "near_miss" | null;

export function isAnswerSubmissionLocked(
  waitingConfirm: boolean,
  showFeedback: boolean,
  answerFeedback: AnswerFeedbackState
): boolean {
  return waitingConfirm || (showFeedback && answerFeedback !== "near_miss");
}

export function applyRevealedAnswerToQuestion(
  question: QuizQuestionDto,
  correctAnswer: string
): void {
  if (question.variant === QuestionVariantEnum.MeaningFromWord) {
    question.word = question.word ?? question.questionPrompt ?? correctAnswer;
    question.meaning = correctAnswer;
    return;
  }

  question.word = correctAnswer;
}
