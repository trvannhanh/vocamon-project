namespace WordSoul.Application.DTOs.SRS;

public class VocabularyDueDto
{
    public int VocabularyId { get; set; } // ID of the vocabulary
    public string? Word { get; set; } // The word itself
    public string? Meaning { get; set; } // Vietnamese/localized meaning for queue preview
    public string? MemoryState { get; set; } // Current SRS lifecycle state
    public DateTime NextReviewDate { get; set; } // When the word is due for review
    public int Repetition { get; set; } // Number of successful repetitions
    public decimal RetentionScore { get; set; } // Retention score for the word
    public double? EstimatedRetrievability { get; set; } // Dynamic FSRS-style recall probability [0..1]
    public int DaysOverdue { get; set; } // Number of days the review is overdue
}
