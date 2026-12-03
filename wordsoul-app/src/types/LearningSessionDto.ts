export const QuestionVariantEnum = {
  WordFromMeaning: "WordFromMeaning",
  MeaningFromWord: "MeaningFromWord",
  FillInContext: "FillInContext",
  FillWithFirstLetter: "FillWithFirstLetter",
  ListenAndType: "ListenAndType",
  RecallFromMeaning: "RecallFromMeaning",
  TypeInsteadOfSpeaking: "TypeInsteadOfSpeaking",
  StandardFlashcard: "StandardFlashcard",
  SpeakWord: "SpeakWord",
} as const;

export type QuestionVariantEnum =
  typeof QuestionVariantEnum[keyof typeof QuestionVariantEnum];

export interface PreviewVocabularyItemDto {
  id: number;
  word: string;
  meaning: string;
  pronunciation?: string | null;
  partOfSpeech?: string | null;
  cefrLevel?: string | null;
  exampleSentence?: string | null;
  pronunciationUrl?: string | null;
}

export interface LearningSessionPreviewDto {
  vocabularySetId: number;
  hasActiveSession: boolean;
  canSwap: boolean;
  vocabularies: PreviewVocabularyItemDto[];
}

export interface SwapPreviewVocabularyRequestDto {
  excludeVocabularyIds: number[];
}

export interface SwapPreviewVocabularyResponseDto {
  replacementVocabulary: PreviewVocabularyItemDto;
  canSwap: boolean;
}

export interface LearningSessionDto {
  id: number;
  vocabularySetId?: number | null;
  vocabularySetTitle?: string | null;
  vocabularySetTheme?: string | null;
  backgroundImageUrl?: string | null;
  vocabularyIds: number[];
  isCompleted: boolean;
  petId?: number;
  buffPetId?: number;
  catchRate?: number;
  currentCorrectAnswered?: number;
  completedVocabularies?: number;
  totalVocabularies?: number;
  completedStageSteps?: number;
  totalStageSteps?: number;
  progressPercent?: number;

  buffName?: string;
  buffDescription?: string;
  buffIcon?: string;
  petXpMultiplier?: number;
  petCatchBonus?: number;
  petHintShield?: boolean;
  petHintShieldConsumed?: boolean;
  petReducePenalty?: boolean;
  petEffectValidUntilUtc?: string | null;
}

export interface ConsumeSessionHintResponseDto {
  usedPetShield: boolean;
  petHintShieldConsumed: boolean;
  remainingHintBalance: number;
  message: string;
}

export interface QuizQuestionDto {
  vocabularyId: number;
  questionType: QuestionTypeEnum;
  phase: QuestionPhaseEnum;
  variant?: QuestionVariantEnum;
  isBonusChallenge?: boolean;
  revealsAnswer: boolean;
  countsAsRecall: boolean;
  word?: string;
  meaning?: string;
  partOfSpeech?: string;
  cefrLevel?: string;
  pronunciation?: string;
  imageUrl?: string;
  description?: string;
  options?: string[];
  hintOptionsToEliminate?: string[];
  hintText?: string;
  pronunciationUrl?: string;
  isRetry?: boolean;
  exampleSentence?: string;
  exampleSentenceAudioUrl?: string;
  /**
   * Câu hỏi được hiển thị trên GameScreen:
   * - MultipleChoice: nghĩa của từ (Meaning) → user chọn Word đúng
   * - FillInBlank: câu ví dụ với ___ thay cho từ cần học (nếu có Description)
   * - undefined: Flashcard / Listening hiển thị word + meaning bình thường
   */
  questionPrompt?: string;
}


export interface AnswerRequestDto {
  submissionId: string;
  vocabularyId: number;
  questionType: QuestionTypeEnum;
  variant?: QuestionVariantEnum;
  isBonusChallenge?: boolean;
  answer: string;
  responseTimeSeconds: number;
  hintCount: number;
}

export interface AnswerResponseDto {
  isCorrect: boolean;
  correctAnswer: string;
  variant?: QuestionVariantEnum;
  isBonusChallenge?: boolean;
  bonusCatchRateAwarded?: number;
  attemptNumber: number;
  newStageIndex: number; // 0-3: Flashcard → Listening
  isVocabularyCompleted: boolean;
  completedVocabularies?: number;
  totalVocabularies?: number;
  completedStageSteps?: number;
  totalStageSteps?: number;
  progressPercent?: number;
  catchRate?: number;
  answerOutcome?: AnswerOutcomeEnum | string;
  feedbackHint?: string;
  allowImmediateRetry?: boolean;
  pronunciationScore?: number | null;
  accuracyScore?: number | null;
  fluencyScore?: number | null;
  completenessScore?: number | null;
  petEffectBoundaryPolicyVersion: string;
  petEffectPolicyVersion?: string;
  petEffectCompositionVersion?: string;
  appliedPetEffects: AppliedLearningPetEffectDto[];
}

export interface ListeningModeResponseDto {
  isListeningMuted: boolean;
  listeningMutedUntilUtc?: string | null;
  questions: QuizQuestionDto[];
}

export interface SpeakingModeResponseDto {
  isSpeakingMuted: boolean;
  speakingMutedUntilUtc?: string | null;
  questions: QuizQuestionDto[];
}

export interface AnswerSubmissionResult {
  isCorrect: boolean;
  allowImmediateRetry?: boolean;
  feedbackHint?: string;
  answerOutcome?: AnswerOutcomeEnum | string;
  isBonusChallenge?: boolean;
  bonusCatchRateAwarded?: number;
  pronunciationScore?: number | null;
  speakingUnavailable?: boolean;
}

export interface AppliedLearningPetEffectDto {
  effectCode: string;
  category: "REWARD" | "ASSISTANCE" | "REWARD_PROTECTION";
  value: number;
  applicationOrder: number;
}


export interface CompleteLearningSessionResponseDto {
  xpEarned: number;
  petEffectBoundaryPolicyVersion: string;
  petEffectPolicyVersion?: string;
  petEffectCompositionVersion?: string;
  appliedPetEffects: AppliedLearningPetEffectDto[];
  isPetRewardGranted: boolean;
  isPetAlreadyOwned: boolean;
  petId?: number;
  petName?: string;
  description?: string;
  imageUrl?: string;
  petRarity?: string;
  petType?: string;
  petRewardOutcome?: string | null;
  petDuplicateClaimId?: string | null;
  petDuplicatePolicyVersion?: string | null;
  petDuplicateActions?: string[];
  growthMaterialEarned?: number;
  currentGrowthMaterialBalance?: number;
  nextPityCatchBonus?: number;
  message: string;
}

export interface CompleteReviewSessionResponseDto {
  xpEarned: number;
  apEarned: number;
  petEffectBoundaryPolicyVersion: string;
  petEffectPolicyVersion?: string;
  petEffectCompositionVersion?: string;
  appliedPetEffects: AppliedLearningPetEffectDto[];
  message: string;
}

export const QuestionTypeEnum = {
  Flashcard: "Flashcard",
  FillInBlank: "FillInBlank",
  MultipleChoice: "MultipleChoice",
  Listening: "Listening",
  Speaking: "Speaking",
} as const;

export type QuestionTypeEnum = typeof QuestionTypeEnum[keyof typeof QuestionTypeEnum];

export const AnswerOutcomeEnum = {
  Correct: "Correct",
  NearMiss: "NearMiss",
  WrongWord: "WrongWord",
  Forgotten: "Forgotten",
} as const;

export type AnswerOutcomeEnum =
  typeof AnswerOutcomeEnum[keyof typeof AnswerOutcomeEnum];

export const QuestionPhaseEnum = {
  Study: "Study",
  GuidedRecall: "GuidedRecall",
  Recognition: "Recognition",
  ProductiveRecall: "ProductiveRecall",
  InitialRecall: "InitialRecall",
  Feedback: "Feedback",
  CorrectiveRecall: "CorrectiveRecall",
  PreTest: "PreTest",
  BonusChallenge: "BonusChallenge",
} as const;

export type QuestionPhaseEnum =
  typeof QuestionPhaseEnum[keyof typeof QuestionPhaseEnum];
