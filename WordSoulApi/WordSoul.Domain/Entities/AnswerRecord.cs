using System.ComponentModel.DataAnnotations;
using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities
{
    public class AnswerRecord
    {
        public int Id { get; set; }
        public Guid SubmissionId { get; set; }
        public int VocabularyId { get; set; }   // tham chiếu trực tiếp Vocabulary
        public Vocabulary? Vocabulary { get; set; }
        public int LearningSessionId { get; set; }
        public LearningSession? LearningSession { get; set; }
        public QuestionType QuestionType { get; set; } // Loại câu hỏi (Flashcard, MCQ, v.v.)
        // Nullable for records created before versioned question-flow telemetry.
        public QuestionPhase? QuestionPhase { get; set; }
        public int? FlowVersion { get; set; }
        public int? StageIndexBefore { get; set; }
        [MaxLength(100)]
        public required string Answer { get; set; }
        public bool IsCorrect { get; set; }
        [MaxLength(100)]
        public string? CorrectAnswerSnapshot { get; set; }
        public int AttemptCount { get; set; } = 1;
        public int ResultingLevel { get; set; }
        public bool IsVocabularyCompleted { get; set; }
        public int HintCount { get; set; } = 0; // Số gợi ý đã sử dụng trong lần trả lời này
        public double ResponseTimeSeconds { get; set; } // Thời gian phản hồi tính bằng giây
        public double? CatchRateAfter { get; set; }

        // Error-aware remediation (Adaptive Question Flow v3).
        // Null for records created before v3; populated for error-aware sessions.
        public AnswerOutcome? Outcome { get; set; }
        public int? LevenshteinDistance { get; set; }
        [MaxLength(100)]
        public string? ConfusedWithWord { get; set; }
        public QuestionVariant? Variant { get; set; }

        [MaxLength(50)]
        public string? PetEffectBoundaryPolicyVersion { get; set; }
        [MaxLength(30)]
        public string? PetEffectPolicyVersion { get; set; }
        [MaxLength(50)]
        public string? PetEffectCompositionVersion { get; set; }
        [MaxLength(1000)]
        public string? AppliedPetEffectsJson { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
