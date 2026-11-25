namespace WordSoul.Application.DTOs.LearningSession;

/// <summary>
/// Thông tin tóm tắt một từ vựng hiển thị trong màn hình xem trước phiên học.
/// </summary>
public class PreviewVocabularyItemDto
{
    public int Id { get; set; }
    public string Word { get; set; } = string.Empty;
    public string Meaning { get; set; } = string.Empty;
    public string? Pronunciation { get; set; }
    public string? PartOfSpeech { get; set; }
    public string? CEFRLevel { get; set; }
    public string? Description { get; set; }
    public string? ExampleSentence { get; set; }
    public string? ImageUrl { get; set; }
    public string? PronunciationUrl { get; set; }
}

/// <summary>
/// Kết quả xem trước danh sách từ vựng sẽ tạo thành phiên học mới (hoặc phiên đang học dở).
/// </summary>
public class LearningSessionPreviewDto
{
    public int VocabularySetId { get; set; }
    public bool HasActiveSession { get; set; }
    public int? ExistingSessionId { get; set; }
    public int TargetWordCount { get; set; }
    public int TotalUnlearnedCount { get; set; }
    public int RemainingSwapCandidates { get; set; }
    public bool CanSwap { get; set; }
    public List<PreviewVocabularyItemDto> Vocabularies { get; set; } = [];
}

/// <summary>
/// Yêu cầu đổi 1 từ trong danh sách xem trước sang 1 từ khác chưa học trong bộ.
/// </summary>
public class SwapPreviewVocabularyRequestDto
{
    /// <summary>
    /// Danh sách ID cần loại trừ (gồm các từ đang hiển thị và các từ đã bỏ qua trước đó trong preview).
    /// </summary>
    public List<int> ExcludeVocabularyIds { get; set; } = [];
}

/// <summary>
/// Phản hồi khi đổi thành công 1 từ thay thế trong màn hình xem trước.
/// </summary>
public class SwapPreviewVocabularyResponseDto
{
    public PreviewVocabularyItemDto ReplacementVocabulary { get; set; } = null!;
    public int RemainingSwapCandidates { get; set; }
    public bool CanSwap { get; set; }
}

/// <summary>
/// Request tùy chọn khi tạo phiên học mới từ danh sách từ vựng đã chốt trên màn hình preview.
/// Nếu không truyền body hoặc VocabularyIds là null, hệ thống giữ hành vi tự động chọn N từ chưa học đầu tiên.
/// </summary>
public class CreateLearningSessionRequestDto
{
    public List<int>? VocabularyIds { get; set; }
}
