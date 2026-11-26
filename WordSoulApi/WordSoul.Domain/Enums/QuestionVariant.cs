namespace WordSoul.Domain.Enums;

public enum QuestionVariant
{
    // Recognition variants
    WordFromMeaning = 0,        // Mặc định: Xem nghĩa (tiếng Việt) -> chọn từ (tiếng Anh)
    MeaningFromWord = 1,        // Đảo chiều: Xem từ (tiếng Anh) -> chọn nghĩa (tiếng Việt)

    // Guided Recall variants
    FillInContext = 10,         // Mặc định: Điền từ vào câu ví dụ có chỗ trống ___
    FillWithFirstLetter = 11,  // Điền từ với chữ cái đầu gợi ý

    // Productive Recall variants
    ListenAndType = 20,          // Mặc định: Nghe phát âm -> gõ từ
    RecallFromMeaning = 21,      // Thay thế khi không thể nghe: Xem nghĩa/ngữ cảnh -> gõ từ
    TypeInsteadOfSpeaking = 22,  // Thay thế khi không thể phát âm: Xem nghĩa/ngữ cảnh -> gõ từ

    // Flashcard variants
    StandardFlashcard = 30,      // Mặc định: Xem flashcard thông thường

    // Speaking variants
    SpeakWord = 40               // Nhìn từ/IPA -> đọc phát âm từ
}
