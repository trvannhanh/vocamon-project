export type AnswerFeedbackState = "correct" | "wrong" | "near_miss" | null;

export function isAnswerSubmissionLocked(
  waitingConfirm: boolean,
  showFeedback: boolean,
  answerFeedback: AnswerFeedbackState
): boolean {
  return waitingConfirm || (showFeedback && answerFeedback !== "near_miss");
}
