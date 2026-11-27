import { describe, expect, it } from "vitest";
import {
  QuestionPhaseEnum,
  QuestionTypeEnum,
  QuestionVariantEnum,
  type QuizQuestionDto,
} from "../../../types/LearningSessionDto";
import {
  computeListeningCooldownState,
  mergeListeningModeQuestions,
  mergeSpeakingModeQuestions,
} from "./listeningCooldown";

const makeQuestion = (
  vocabularyId: number,
  questionType: QuestionTypeEnum,
  variant: QuestionVariantEnum,
  overrides: Partial<QuizQuestionDto> = {}
): QuizQuestionDto => ({
  vocabularyId,
  questionType,
  phase: QuestionPhaseEnum.ProductiveRecall,
  variant,
  revealsAnswer: false,
  countsAsRecall: true,
  meaning: `meaning-${vocabularyId}`,
  ...overrides,
});

describe("listeningCooldown helpers", () => {
  it("computes inactive cooldown when null or expired", () => {
    const now = Date.UTC(2026, 10, 25, 9, 0, 0);
    expect(computeListeningCooldownState(null, now)).toEqual({
      isMuted: false,
      remainingMinutes: 0,
    });
    expect(
      computeListeningCooldownState(new Date(now - 1000).toISOString(), now)
    ).toEqual({
      isMuted: false,
      remainingMinutes: 0,
    });
  });

  it("computes remaining whole minutes when cooldown is active", () => {
    const now = Date.UTC(2026, 10, 25, 9, 0, 0);
    const future = new Date(now + 14 * 60 * 1000 + 20 * 1000).toISOString();
    expect(computeListeningCooldownState(future, now)).toEqual({
      isMuted: true,
      remainingMinutes: 15,
    });
  });

  it("merges refreshed Listening <-> RecallFromMeaning questions in place from current index onward", () => {
    const currentBatch = [
      makeQuestion(1, QuestionTypeEnum.MultipleChoice, QuestionVariantEnum.WordFromMeaning, {
        phase: QuestionPhaseEnum.Recognition,
      }),
      makeQuestion(2, QuestionTypeEnum.Listening, QuestionVariantEnum.ListenAndType),
      makeQuestion(3, QuestionTypeEnum.Listening, QuestionVariantEnum.ListenAndType, {
        isBonusChallenge: true,
      }),
      makeQuestion(4, QuestionTypeEnum.Listening, QuestionVariantEnum.ListenAndType),
    ];

    const refreshed = [
      makeQuestion(1, QuestionTypeEnum.Listening, QuestionVariantEnum.ListenAndType),
      makeQuestion(2, QuestionTypeEnum.FillInBlank, QuestionVariantEnum.RecallFromMeaning),
      makeQuestion(4, QuestionTypeEnum.FillInBlank, QuestionVariantEnum.RecallFromMeaning),
    ];

    const merged = mergeListeningModeQuestions(currentBatch, 1, refreshed);

    expect(merged[0].questionType).toBe(QuestionTypeEnum.MultipleChoice);
    expect(merged[1].questionType).toBe(QuestionTypeEnum.FillInBlank);
    expect(merged[1].variant).toBe(QuestionVariantEnum.RecallFromMeaning);
    expect(merged[2].questionType).toBe(QuestionTypeEnum.Listening);
    expect(merged[2].isBonusChallenge).toBe(true);
    expect(merged[3].questionType).toBe(QuestionTypeEnum.FillInBlank);
    expect(merged[3].variant).toBe(QuestionVariantEnum.RecallFromMeaning);
  });

  it("merges refreshed Speaking <-> TypeInsteadOfSpeaking questions in place without disturbing Listening questions", () => {
    const currentBatch = [
      makeQuestion(1, QuestionTypeEnum.Listening, QuestionVariantEnum.ListenAndType),
      makeQuestion(2, QuestionTypeEnum.Speaking, QuestionVariantEnum.SpeakWord),
      makeQuestion(3, QuestionTypeEnum.Speaking, QuestionVariantEnum.SpeakWord, {
        isBonusChallenge: true,
      }),
      makeQuestion(4, QuestionTypeEnum.Speaking, QuestionVariantEnum.SpeakWord),
    ];

    const refreshed = [
      makeQuestion(1, QuestionTypeEnum.Listening, QuestionVariantEnum.ListenAndType),
      makeQuestion(2, QuestionTypeEnum.FillInBlank, QuestionVariantEnum.TypeInsteadOfSpeaking),
      makeQuestion(4, QuestionTypeEnum.FillInBlank, QuestionVariantEnum.TypeInsteadOfSpeaking),
    ];

    const merged = mergeSpeakingModeQuestions(currentBatch, 1, refreshed);

    expect(merged[0].questionType).toBe(QuestionTypeEnum.Listening);
    expect(merged[1].questionType).toBe(QuestionTypeEnum.FillInBlank);
    expect(merged[1].variant).toBe(QuestionVariantEnum.TypeInsteadOfSpeaking);
    expect(merged[2].questionType).toBe(QuestionTypeEnum.Speaking);
    expect(merged[2].isBonusChallenge).toBe(true);
    expect(merged[3].questionType).toBe(QuestionTypeEnum.FillInBlank);
    expect(merged[3].variant).toBe(QuestionVariantEnum.TypeInsteadOfSpeaking);
  });

  it("preserves Review v6 Stage 0 InitialRecall phase when merging Listening or Speaking fallbacks", () => {
    const currentBatch = [
      makeQuestion(10, QuestionTypeEnum.Listening, QuestionVariantEnum.ListenAndType, {
        phase: QuestionPhaseEnum.InitialRecall,
      }),
      makeQuestion(11, QuestionTypeEnum.Speaking, QuestionVariantEnum.SpeakWord, {
        phase: QuestionPhaseEnum.InitialRecall,
      }),
    ];

    const refreshedListeningMuted = [
      makeQuestion(10, QuestionTypeEnum.FillInBlank, QuestionVariantEnum.RecallFromMeaning, {
        phase: QuestionPhaseEnum.InitialRecall,
      }),
      makeQuestion(11, QuestionTypeEnum.Speaking, QuestionVariantEnum.SpeakWord, {
        phase: QuestionPhaseEnum.InitialRecall,
      }),
    ];

    const afterMuteListening = mergeListeningModeQuestions(
      currentBatch,
      0,
      refreshedListeningMuted
    );

    expect(afterMuteListening[0].questionType).toBe(QuestionTypeEnum.FillInBlank);
    expect(afterMuteListening[0].variant).toBe(QuestionVariantEnum.RecallFromMeaning);
    expect(afterMuteListening[0].phase).toBe(QuestionPhaseEnum.InitialRecall);
    expect(afterMuteListening[1].questionType).toBe(QuestionTypeEnum.Speaking);

    const refreshedSpeakingMuted = [
      makeQuestion(10, QuestionTypeEnum.FillInBlank, QuestionVariantEnum.RecallFromMeaning, {
        phase: QuestionPhaseEnum.InitialRecall,
      }),
      makeQuestion(11, QuestionTypeEnum.FillInBlank, QuestionVariantEnum.TypeInsteadOfSpeaking, {
        phase: QuestionPhaseEnum.InitialRecall,
      }),
    ];

    const afterMuteSpeaking = mergeSpeakingModeQuestions(
      afterMuteListening,
      0,
      refreshedSpeakingMuted
    );

    expect(afterMuteSpeaking[1].questionType).toBe(QuestionTypeEnum.FillInBlank);
    expect(afterMuteSpeaking[1].variant).toBe(QuestionVariantEnum.TypeInsteadOfSpeaking);
    expect(afterMuteSpeaking[1].phase).toBe(QuestionPhaseEnum.InitialRecall);
  });
});
