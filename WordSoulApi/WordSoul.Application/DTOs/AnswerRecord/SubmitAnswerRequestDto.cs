

using WordSoul.Domain.Enums;

namespace WordSoul.Application.DTOs.AnswerRecord
{
    public class SubmitAnswerRequestDto
    {
        public Guid SubmissionId { get; set; }
        public int VocabularyId { get; set; }
        public QuestionType QuestionType { get; set; }
        public QuestionVariant? Variant { get; set; }
        public bool IsBonusChallenge { get; set; }
        public string Answer { get; set; } = string.Empty;
        public double ResponseTimeSeconds { get; set; }
        public int HintCount { get; set; }
    }

    
}
