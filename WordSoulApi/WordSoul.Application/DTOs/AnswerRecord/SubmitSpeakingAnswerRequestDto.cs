namespace WordSoul.Application.DTOs.AnswerRecord
{
    public class SubmitSpeakingAnswerRequestDto
    {
        public Guid SubmissionId { get; set; }
        public int VocabularyId { get; set; }
        public double ResponseTimeSeconds { get; set; }
        public int HintCount { get; set; }
        public string TargetAccent { get; set; } = "en-US";
        public byte[] AudioBytes { get; set; } = [];
        public string AudioContentType { get; set; } = string.Empty;
    }
}
