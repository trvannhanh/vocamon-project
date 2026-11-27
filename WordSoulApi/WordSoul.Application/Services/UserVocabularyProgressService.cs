using Microsoft.Extensions.Logging;
using WordSoul.Application.DTOs.User;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Services.SRS;

namespace WordSoul.Application.Services
{
    public class UserVocabularyProgressService : IUserVocabularyProgressService
    {
        private readonly IUnitOfWork _uow;
        private readonly ILogger<UserVocabularyProgressService> _logger;
        private readonly SRSAlgorithm _srsAlgorithm = new();

        public UserVocabularyProgressService(
            IUnitOfWork uow,
            ILogger<UserVocabularyProgressService> logger)
        {
            _uow = uow;
            _logger = logger;
        }

        /// <summary>
        /// Lấy thông tin tiến trình học từ vựng của người dùng:
        /// - Số từ cần ôn tập ngay hôm nay
        /// - Thời gian ôn tập tiếp theo gần nhất
        /// - Thống kê số lượng từ theo mức độ thành thạo (ProficiencyLevel)
        /// - Top 5 chủ đề yêu thích (ThemePreferences)
        /// - Gợi ý bộ từ vựng phù hợp (RecommendedSets)
        /// </summary>
        /// <param name="userId">ID của người dùng.</param>
        /// <param name="cancellationToken">Token để hủy thao tác bất đồng bộ.</param>
        /// <returns>DTO chứa thông tin tiến trình học từ vựng.</returns>
        /// <exception cref="KeyNotFoundException">Khi người dùng không tồn tại.</exception>
        public async Task<UserProgressDto> GetUserProgressAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Fetching vocabulary learning progress for User ID {UserId}", userId);

            var user = await _uow.User.GetUserWithRelationsAsync(userId, cancellationToken)
                ?? throw new KeyNotFoundException($"User with ID {userId} not found.");

            var progresses = user.UserVocabularyProgresses;

            if (progresses == null || !progresses.Any())
            {
                _logger.LogDebug("User {UserId} has no vocabulary progress records yet.", userId);
                return new UserProgressDto
                {
                    ReviewWordCount = 0,
                    NextReviewTime = null,
                    VocabularyStats = new List<LevelStatDto>(),
                    MemoryStateStats = new List<SrsMemoryStateStatDto>(),
                    RetentionRate = 0.0,
                    AverageEstimatedRetrievability = 0.0,
                    AverageRecallSpeed = 0.0,
                    WeeklyActivities = new List<DailyActivityDto>()
                };
            }

            var now = DateTime.UtcNow;
            var reviewEligibleProgresses = progresses
                .Where(p => p.IsEligibleForReview)
                .ToList();

            // Từ cần ôn tập ngay (chỉ tính từ đã hoàn thành học lần đầu, chặn rò rỉ từ "New")
            int reviewWordCount = reviewEligibleProgresses.Count(p => p.NextReviewTime <= now);

            // Thời gian ôn tập tiếp theo gần nhất
            DateTime? nextReviewTime = reviewEligibleProgresses
                .Where(p => p.NextReviewTime > now)
                .OrderBy(p => p.NextReviewTime)
                .Select(p => (DateTime?)p.NextReviewTime)
                .FirstOrDefault();

            // Thống kê số từ theo từng mức độ thành thạo
            var vocabularyStats = progresses
                .GroupBy(p => p.ProficiencyLevel)
                .Select(g => new LevelStatDto
                {
                    Level = g.Key,
                    Count = g.Count()
                })
                .OrderBy(s => s.Level)
                .ToList();

            // Những từ vựng sai nhiều nhất (Struggle words)
            var struggleWords = progresses
                .Where(p =>
                    p.InitialRecallCount - p.InitialRecallCorrectCount > 0
                    && p.Vocabulary != null)
                .OrderByDescending(
                    p => p.InitialRecallCount - p.InitialRecallCorrectCount)
                .Take(10)
                .Select(p => new StruggleWordDto
                {
                    VocabularyId = p.VocabularyId,
                    Word = p.Vocabulary!.Word,
                    Meaning = p.Vocabulary.Meaning,
                    WrongCount =
                        p.InitialRecallCount - p.InitialRecallCorrectCount
                })
                .ToList();

            // 1. Thống kê theo trạng thái trí nhớ (MemoryState)
            var memoryStateStats = progresses
                .GroupBy(p => p.MemoryState)
                .Select(g => new SrsMemoryStateStatDto
                {
                    State = g.Key ?? "New",
                    Count = g.Count()
                })
                .ToList();

            // 2. Tính tỷ lệ ghi nhớ trung bình (% Retention Rate)
            int totalCorrect = progresses.Sum(p => p.InitialRecallCorrectCount);
            int totalAttempt = progresses.Sum(p => p.InitialRecallCount);
            double retentionRate = totalAttempt > 0
                ? Math.Round((double)totalCorrect / totalAttempt * 100, 1)
                : 0.0;

            // 3. Tính tốc độ phản xạ trung bình, độ phai trí nhớ (EstimatedRetrievability) & lịch sử 7 ngày
            var history = await _uow.VocabularyReviewHistory.GetReviewHistoryByUserAsync(userId, cancellationToken);
            var historyList = history.ToList();

            var latestReviewByVocab = historyList
                .GroupBy(h => h.VocabularyId)
                .ToDictionary(g => g.Key, g => g.Max(x => x.ReviewTime));

            double avgEstimatedRetrievability = reviewEligibleProgresses.Count > 0
                ? Math.Round(reviewEligibleProgresses.Average(p =>
                {
                    DateTime? latestReview = latestReviewByVocab.TryGetValue(p.VocabularyId, out var reviewTime)
                        ? reviewTime
                        : null;
                    var lastReviewedUtc = SRSAlgorithm.ResolveEffectiveLastReviewUtc(
                        p.NextReviewTime,
                        p.Interval,
                        p.FirstLearnedAt,
                        p.LastUpdated,
                        latestReview,
                        now,
                        p.LastReviewedAt);
                    return _srsAlgorithm.CalculateEstimatedRetrievability(
                        p.Interval,
                        lastReviewedUtc,
                        now) * 100.0;
                }), 1)
                : 0.0;

            double avgRecallSpeed = historyList.Any()
                ? Math.Round(historyList.Average(h => h.ResponseTimeSeconds), 2)
                : 0.0;

            var weeklyActivities = new List<DailyActivityDto>();
            var today = DateTime.UtcNow.Date;
            for (int i = 6; i >= 0; i--)
            {
                var targetDate = today.AddDays(-i);
                int count = historyList.Count(h => h.ReviewTime.Date == targetDate);
                weeklyActivities.Add(new DailyActivityDto
                {
                    DateLabel = targetDate.ToString("dd/MM"),
                    Count = count
                });
            }

            // ──────────────────────────────────────────────────────────────
            // PERSONALIZATION: Sở thích chủ đề + Gợi ý bộ từ vựng
            // ──────────────────────────────────────────────────────────────

            // 1. Lấy Top 5 chủ đề yêu thích dựa trên số phiên học hoàn thành
            var favThemes = await _uow.LearningSession
                .GetUserFavoriteThemesAsync(userId, 5, cancellationToken);

            var themePreferences = favThemes
                .Select(t => new ThemePreferenceDto
                {
                    Theme = t.Theme.ToString(),
                    CompletedSessionsCount = t.Count
                })
                .ToList();

            // 2. Gợi ý bộ từ theo chủ đề yêu thích (chỉ khi đã có data)
            var recommendedSets = new List<RecommendedSetDto>();
            if (favThemes.Count > 0)
            {
                var recommended = await _uow.VocabularySet
                    .GetRecommendedSetsForUserAsync(
                        userId,
                        favThemes.Select(t => t.Theme),
                        4,
                        cancellationToken);

                recommendedSets = recommended
                    .Select(s => new RecommendedSetDto
                    {
                        Id = s.Id,
                        Title = s.Title,
                        Theme = s.Theme.ToString(),
                        ImageUrl = s.ImageUrl,
                        Description = s.Description,
                        DifficultyLevel = s.DifficultyLevel.ToString()
                    })
                    .ToList();
            }

            var result = new UserProgressDto
            {
                ReviewWordCount = reviewWordCount,
                NextReviewTime = nextReviewTime,
                VocabularyStats = vocabularyStats,
                StruggleWords = struggleWords,
                ThemePreferences = themePreferences,
                RecommendedSets = recommendedSets,
                MemoryStateStats = memoryStateStats,
                RetentionRate = retentionRate,
                AverageEstimatedRetrievability = avgEstimatedRetrievability,
                AverageRecallSpeed = avgRecallSpeed,
                WeeklyActivities = weeklyActivities
            };

            _logger.LogInformation(
                "User {UserId} progress: {ReviewCount} words to review, next review at {NextReview:u}, stats: {Stats}, top theme: {TopTheme}",
                userId,
                reviewWordCount,
                nextReviewTime,
                string.Join(", ", vocabularyStats.Select(s => $"{s.Level}:{s.Count}")),
                themePreferences.FirstOrDefault()?.Theme ?? "none");

            return result;
        }
    }
}
