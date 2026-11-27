using System.ComponentModel.DataAnnotations;
using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities
{
    public class VocabularyReviewHistory
    {
        public int Id { get; set; } // Primary key

        public int UserId { get; set; } // Foreign key to User
        public User? User { get; set; } // Navigation property to User

        public int VocabularyId { get; set; } // Foreign key to Vocabulary
        public Vocabulary? Vocabulary { get; set; } // Navigation property to Vocabulary
        // Direct audit link for versioned review flows.
        public int? InitialRecallAnswerRecordId { get; set; }
        public AnswerRecord? InitialRecallAnswerRecord { get; set; }

        public DateTime ReviewTime { get; set; } = DateTime.UtcNow; // Timestamp of the review

        public bool IsCorrect { get; set; } // Whether the answer was correct

        public double ResponseTimeSeconds { get; set; } // Time taken to answer the question

        public int HintCount { get; set; } = 0; // Number of hints used during the review

        public int Grade { get; set; } = 0; // Grade inferred from the review (0-5, based on SM-2)
        public int? GradingPolicyVersion { get; set; }
        public ReviewGradeReason? GradeReason { get; set; }
        public int? SrsPolicyVersion { get; set; }

        public string? Notes { get; set; } // Optional notes for additional context (e.g., "User struggled with synonyms")

        public double EaseFactorBefore { get; set; }   // EF trước khi review
        public double EaseFactorAfter { get; set; }    // EF sau khi review
        public int IntervalBefore { get; set; }     // Interval cũ
        public int IntervalAfter { get; set; }      // Interval mới
        public DateTime? NextReviewBefore { get; set; }
        public DateTime? NextReviewAfter { get; set; }

        // FSRS-5 Shadow Telemetry (Pha 2A/2B — phục vụ đối chiếu Log-Loss / RMSE)
        public int? FsrsRating { get; set; }
        public double? FsrsDifficultyBefore { get; set; }
        public double? FsrsDifficultyAfter { get; set; }
        public double? FsrsStabilityBefore { get; set; }
        public double? FsrsStabilityAfter { get; set; }
        public double? FsrsPredictedRetrievability { get; set; }
        public int? FsrsScheduledIntervalDays { get; set; }
        [MaxLength(40)]
        public string? FsrsParameterVersion { get; set; }
    }
}
