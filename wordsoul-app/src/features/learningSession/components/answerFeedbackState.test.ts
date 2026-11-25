import { describe, expect, it } from "vitest";
import { isAnswerSubmissionLocked } from "./answerFeedbackState";

describe("isAnswerSubmissionLocked", () => {
  it("keeps input unlocked during near-miss immediate retry", () => {
    expect(isAnswerSubmissionLocked(false, true, "near_miss")).toBe(false);
  });

  it("locks input for correct/wrong feedback or while waiting for confirm", () => {
    expect(isAnswerSubmissionLocked(false, true, "correct")).toBe(true);
    expect(isAnswerSubmissionLocked(false, true, "wrong")).toBe(true);
    expect(isAnswerSubmissionLocked(true, false, null)).toBe(true);
    expect(isAnswerSubmissionLocked(true, true, "near_miss")).toBe(true);
  });

  it("keeps input unlocked in idle state", () => {
    expect(isAnswerSubmissionLocked(false, false, null)).toBe(false);
  });
});
