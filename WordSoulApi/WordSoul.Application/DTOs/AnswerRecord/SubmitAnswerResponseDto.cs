using WordSoul.Domain.Enums;

namespace WordSoul.Application.DTOs.AnswerRecord
{
    public class SubmitAnswerResponseDto
    {
        public bool IsCorrect { get; set; }
        public string CorrectAnswer { get; set; } = string.Empty;
        public QuestionVariant? Variant { get; set; }
        public bool IsBonusChallenge { get; set; }
        public double? BonusCatchRateAwarded { get; set; }
        public int AttemptNumber { get; set; }
        public int NewStageIndex { get; set; }
        public bool IsVocabularyCompleted { get; set; }
        public int CompletedVocabularies { get; set; }
        public int TotalVocabularies { get; set; }
        public int CompletedStageSteps { get; set; }
        public int TotalStageSteps { get; set; }
        public double ProgressPercent { get; set; }
        public double? CatchRate { get; set; }

        // Error-aware remediation (Adaptive Question Flow v3).
        // Null for v1/v2 legacy; populated for error-aware evaluation.
        public AnswerOutcome? AnswerOutcome { get; set; }
        public string? FeedbackHint { get; set; }
        public bool? AllowImmediateRetry { get; set; }
        public double? PronunciationScore { get; set; }
        public double? AccuracyScore { get; set; }
        public double? FluencyScore { get; set; }
        public double? CompletenessScore { get; set; }

        public string PetEffectBoundaryPolicyVersion { get; set; } = string.Empty;
        public string? PetEffectPolicyVersion { get; set; }
        public string? PetEffectCompositionVersion { get; set; }
        public IReadOnlyList<AppliedLearningPetEffectDto> AppliedPetEffects { get; set; } = [];
    }
}
