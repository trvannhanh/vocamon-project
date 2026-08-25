using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Application.DTOs.Pronunciation;

namespace WordSoul.Application.Interfaces.Repositories
{
    public interface IPronunciationAttemptRepository
    {
        /// <summary>Thêm một lần thử phát âm mới vào DB.</summary>
        Task AddAsync(PronunciationAttempt attempt, CancellationToken ct = default);
        Task<PronunciationQuotaReservationResult> TryReserveQuotaAsync(
            PronunciationAttempt attempt,
            DateTime windowStartUtc,
            DateTime windowEndUtc,
            DateTime activeReservationStartUtc,
            int dailyUserLimit,
            int dailyVocabularyLimit,
            CancellationToken ct = default);
        Task<PronunciationAttempt?> GetByAudioAttemptIdAsync(int userId, Guid audioAttemptId, CancellationToken ct = default);
        Task<PronunciationStreakUpdateResult> CompleteWithStreakAsync(
            PronunciationAttempt attempt,
            bool qualifiesForStreak,
            CancellationToken ct = default);

        /// <summary>Lấy lịch sử phát âm của user cho một từ cụ thể, giới hạn số lượng kết quả.</summary>
        Task<List<PronunciationAttempt>> GetByUserAndVocabAsync(
            int userId,
            int vocabularyId,
            int limit = 10,
            CancellationToken ct = default);
        Task<PronunciationHistoryPageData> GetHistoryPageAsync(
            int userId,
            int vocabularyId,
            PronunciationHistoryKind kind,
            int pageNumber,
            int pageSize,
            CancellationToken ct = default);

        /// <summary>Lấy tổng số lần Perfect của user (dùng cho Achievement check).</summary>
        Task<int> GetTotalPerfectCountAsync(int userId, CancellationToken ct = default);

        /// <summary>Lấy số từ khác nhau mà user đã luyện phát âm.</summary>
        Task<int> GetDistinctWordsPracticedAsync(int userId, CancellationToken ct = default);

        /// <summary>Lấy thống kê tổng quan phát âm của user.</summary>
        Task<PronunciationStatsDto> GetUserStatsAsync(int userId, CancellationToken ct = default);
    }

    public sealed record PronunciationQuotaReservationResult(
        bool Reserved,
        string? ExceededScope,
        int Limit,
        DateTime RetryAtUtc);

    public sealed record PronunciationStreakUpdateResult(
        int ConsecutiveMasteredCount,
        string Disposition,
        string PolicyVersion);

    public sealed record PronunciationHistoryPageData(
        IReadOnlyList<PronunciationAttempt> Items,
        int TotalCount,
        int TotalScoredCount,
        int TotalTechnicalFailureCount);

    /// <summary>DTO nội bộ repository, không expose ra ngoài Application layer.</summary>
    public class PronunciationStatsDto
    {
        public int TotalAttempts { get; set; }
        public int PerfectCount { get; set; }
        public int NearMissCount { get; set; }
        public int WrongCount { get; set; }
        public int DistinctWordsPracticed { get; set; }
        public double PerfectRate { get; set; }  // 0-100%
    }
}
