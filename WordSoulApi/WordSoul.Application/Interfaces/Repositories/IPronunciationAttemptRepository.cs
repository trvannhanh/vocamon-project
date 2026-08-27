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
        Task<IReadOnlyList<PronunciationTrendSourceRow>> GetTrendRowsAsync(
            int userId, DateTime fromInclusiveUtc, DateTime toExclusiveUtc, CancellationToken ct = default);
        Task<IReadOnlyList<PronunciationPracticeSummary>> GetPracticeSummariesAsync(
            int userId, CancellationToken ct = default);
        Task<IReadOnlyList<PronunciationPracticeSummary>> GetPracticeSummariesAsync(
            int userId, DateTime completedBeforeOrAtUtc, CancellationToken ct = default);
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
        int TotalTechnicalFailureCount,
        int TotalSubstandardAudioCount);

    public sealed record PronunciationTrendSourceRow(
        int Id,
        DateTime AttemptTime,
        string TargetAccent,
        string PolicyVersion,
        string Provider,
        string ProviderVersion,
        double PronunciationScore,
        PronunciationResult Result);

    public sealed record PronunciationPracticeSummary(
        int VocabularyId,
        int SubstandardCount,
        DateTime LastPronunciationAtUtc,
        int ScoredAttemptCount = 0,
        double? AveragePronunciationScore = null);

    public enum PronunciationStatsSampleState
    {
        NoData,
        Limited,
        Sufficient
    }

    public sealed class PronunciationStatsDto
    {
        public const int MinimumReliableSampleSize = 5;
        public int TotalScoredAttemptsAcrossCohorts { get; set; }
        public int TotalTechnicalFailures { get; set; }
        public int TotalSubstandardAudioAttempts { get; set; }
        public int ExcludedIncompleteResults { get; set; }
        public int CompatibleCohortCount { get; set; }
        public PronunciationStatsSampleState SampleState { get; set; }
        public string? WarningCode { get; set; }
        public PronunciationStatsCohortDto? SelectedCohort { get; set; }
        public List<PronunciationStatsCohortDto> Cohorts { get; set; } = [];
    }

    public sealed class PronunciationStatsCohortDto
    {
        public required string TargetAccent { get; set; }
        public required string PolicyVersion { get; set; }
        public required string Provider { get; set; }
        public required string ProviderVersion { get; set; }
        public DateTime LastAttemptAt { get; set; }
        public int TotalAttempts { get; set; }
        public int PerfectCount { get; set; }
        public int NearMissCount { get; set; }
        public int WrongCount { get; set; }
        public int DistinctWordsPracticed { get; set; }
        public double AveragePronunciationScore { get; set; }
        public double PerfectRate { get; set; }
        public PronunciationStatsSampleState SampleState { get; set; }
        public int MinimumReliableSampleSize { get; set; } = PronunciationStatsDto.MinimumReliableSampleSize;
        public string? WarningCode { get; set; }
        public List<PronunciationWeakWordDto> WordsNeedingImprovement { get; set; } = [];
    }

    public sealed class PronunciationWeakWordDto
    {
        public int VocabularyId { get; set; }
        public required string ReferenceText { get; set; }
        public int AttemptCount { get; set; }
        public int NonPerfectCount { get; set; }
        public double NonPerfectRate { get; set; }
        public double AveragePronunciationScore { get; set; }
    }
}
