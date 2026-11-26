using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using WordSoul.Application.DTOs.AnswerRecord;
using WordSoul.Application.DTOs.LearningSession;
using WordSoul.Application.DTOs.QuizQuestion;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Interfaces.Services
{
    /// <summary>
    /// Giao diện dịch vụ quản lý LearningSession.
    /// </summary>
    public interface ILearningSessionService
    {
        /// <summary>
        /// Tạo phiên học mới (tự động chọn N từ chưa học đầu tiên).
        /// </summary>
        Task<LearningSessionDto> CreateLearningSessionAsync(
            int userId,
            int setId,
            CancellationToken ct = default);

        /// <summary>
        /// Tạo phiên học mới với danh sách từ vựng tùy chọn đã được xem trước (hoặc mặc định nếu request null).
        /// </summary>
        Task<LearningSessionDto> CreateLearningSessionAsync(
            int userId,
            int setId,
            CreateLearningSessionRequestDto? request,
            CancellationToken ct = default);

        /// <summary>
        /// Xem trước danh sách từ vựng sẽ được đưa vào phiên học mới (hoặc phiên đang học dở).
        /// </summary>
        Task<LearningSessionPreviewDto> GetLearningSessionPreviewAsync(
            int userId,
            int setId,
            CancellationToken ct = default);

        /// <summary>
        /// Đổi 1 từ trong danh sách xem trước sang 1 từ khác chưa học trong bộ từ vựng.
        /// </summary>
        Task<SwapPreviewVocabularyResponseDto> SwapPreviewVocabularyAsync(
            int userId,
            int setId,
            SwapPreviewVocabularyRequestDto request,
            CancellationToken ct = default);

        /// <summary>
        /// Tạo phiên ôn tập mới.
        /// </summary>
        Task<LearningSessionDto> CreateReviewingSessionAsync(
            int userId,
            CancellationToken ct = default);

        /// <summary>
        /// Lấy metadata và tiến độ thực tế của một phiên học/ôn tập.
        /// </summary>
        Task<LearningSessionDto> GetLearningSessionByIdAsync(
            int userId,
            int sessionId,
            CancellationToken ct = default);

        /// <summary>
        /// Lấy danh sách câu hỏi của session.
        /// </summary>
        Task<IEnumerable<QuizQuestionDto>> GetSessionQuestionsAsync(
            int userId,
            int sessionId,
            CancellationToken ct = default);

        /// <summary>
        /// Hoàn thành session.
        /// </summary>
        Task<object> CompleteSessionAsync(
            int userId,
            int sessionId,
            SessionType sessionType,
            CancellationToken ct = default);

        /// <summary>
        /// Người dùng gửi câu trả lời.
        /// </summary>
        Task<SubmitAnswerResponseDto> SubmitAnswerAsync(
            int userId,
            int sessionId,
            SubmitAnswerRequestDto request,
            CancellationToken ct = default);

        /// <summary>
        /// Người dùng gửi bản ghi âm phát âm cho câu hỏi Speaking trong phiên học.
        /// </summary>
        Task<SubmitAnswerResponseDto> SubmitSpeakingAnswerAsync(
            int userId,
            int sessionId,
            SubmitSpeakingAnswerRequestDto request,
            CancellationToken ct = default);

        /// <summary>
        /// Tạm tắt hoặc bật lại dạng câu hỏi Listening theo cooldown trên tài khoản người dùng.
        /// </summary>
        Task<ListeningModeResponseDto> SetListeningModeAsync(
            int userId,
            int sessionId,
            bool isMuted,
            CancellationToken ct = default);

        /// <summary>
        /// Tạm tắt hoặc bật lại dạng câu hỏi Speaking theo cooldown trên tài khoản người dùng.
        /// </summary>
        Task<SpeakingModeResponseDto> SetSpeakingModeAsync(
            int userId,
            int sessionId,
            bool isMuted,
            CancellationToken ct = default);

        /// <summary>
        /// Tiêu thụ 1 lượt gợi ý trong ngữ cảnh phiên học (ưu tiên dùng khiên PetHintShield trước khi trừ HintBalance).
        /// </summary>
        Task<ConsumeSessionHintResponseDto> ConsumeSessionHintAsync(
            int userId,
            int sessionId,
            CancellationToken ct = default);
    }
}
