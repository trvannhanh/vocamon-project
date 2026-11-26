import { describe, expect, it } from "vitest";
import { QuestionPhaseEnum, QuestionTypeEnum, QuestionVariantEnum, type QuizQuestionDto } from "../../../types/LearningSessionDto";
import { applyRevealedAnswerToQuestion, isAnswerSubmissionLocked } from "./answerFeedbackState";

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

describe("applyRevealedAnswerToQuestion", () => {
  it("reveals Vietnamese meaning without overwriting the English word on MeaningFromWord", () => {
    const question: QuizQuestionDto = {
      vocabularyId: 10,
      questionType: QuestionTypeEnum.MultipleChoice,
      phase: QuestionPhaseEnum.Recognition,
      variant: QuestionVariantEnum.MeaningFromWord,
      revealsAnswer: false,
      countsAsRecall: true,
      questionPrompt: "apple",
    };

    applyRevealedAnswerToQuestion(question, "Quả táo");

    expect(question.word).toBe("apple");
    expect(question.meaning).toBe("Quả táo");
  });

  it("reveals target English word for standard recall variants", () => {
    const question: QuizQuestionDto = {
      vocabularyId: 11,
      questionType: QuestionTypeEnum.FillInBlank,
      phase: QuestionPhaseEnum.GuidedRecall,
      variant: QuestionVariantEnum.FillInContext,
      revealsAnswer: false,
      countsAsRecall: true,
      meaning: "Quả chuối",
    };

    applyRevealedAnswerToQuestion(question, "banana");

    expect(question.word).toBe("banana");
    expect(question.meaning).toBe("Quả chuối");
  });
});
