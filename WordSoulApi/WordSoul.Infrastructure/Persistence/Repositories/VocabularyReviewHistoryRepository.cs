using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Domain.Entities;

namespace WordSoul.Infrastructure.Persistence.Repositories
{
    public class VocabularyReviewHistoryRepository : IVocabularyReviewHistoryRepository
    {
        private readonly WordSoulDbContext _context;

        public VocabularyReviewHistoryRepository(WordSoulDbContext context)
        {
            _context = context;
        }

        public async Task CreateReviewHistoryAsync(VocabularyReviewHistory reviewHistory, CancellationToken cancellationToken = default)
        {
            await _context.VocabularyReviewHistories.AddAsync(reviewHistory, cancellationToken);
        }

        public async Task<IEnumerable<VocabularyReviewHistory>> GetReviewHistoryByUserAsync(int userId, CancellationToken cancellationToken = default)
        {
            return await _context.VocabularyReviewHistories
                .AsNoTracking()
                .Where(vrh => vrh.UserId == userId)
                .OrderByDescending(vrh => vrh.ReviewTime)
                .ToListAsync(cancellationToken);
        }

        public async Task<IEnumerable<VocabularyReviewHistory>> GetReviewHistoryByVocabularyAsync(int vocabularyId, CancellationToken cancellationToken = default)
        {
            return await _context.VocabularyReviewHistories
                .AsNoTracking()
                .Where(vrh => vrh.VocabularyId == vocabularyId)
                .OrderByDescending(vrh => vrh.ReviewTime)
                .ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Lấy lịch sử ôn tập của user cho các từ trong một bộ, trong 30 ngày gần nhất.
        /// Được dùng để tạo Heatmap hoạt động học tập.
        /// </summary>
        public async Task<List<VocabularyReviewHistory>> GetReviewHistoryForVocabsAsync(
            int userId,
            List<int> vocabIds,
            DateTime since,
            CancellationToken cancellationToken = default)
        {
            return await _context.VocabularyReviewHistories
                .AsNoTracking()
                .Where(vrh => vrh.UserId == userId
                           && vocabIds.Contains(vrh.VocabularyId)
                           && vrh.ReviewTime >= since)
                .OrderBy(vrh => vrh.ReviewTime)
                .ToListAsync(cancellationToken);
        }

        public async Task<Dictionary<int, DateTime>> GetLatestReviewTimesByUserAsync(
            int userId,
            IEnumerable<int> vocabularyIds,
            CancellationToken cancellationToken = default)
        {
            var vocabIdList = vocabularyIds.Distinct().ToList();
            if (vocabIdList.Count == 0)
                return [];

            return await _context.VocabularyReviewHistories
                .AsNoTracking()
                .Where(vrh => vrh.UserId == userId && vocabIdList.Contains(vrh.VocabularyId))
                .GroupBy(vrh => vrh.VocabularyId)
                .Select(group => new { VocabularyId = group.Key, LastReviewTime = group.Max(x => x.ReviewTime) })
                .ToDictionaryAsync(x => x.VocabularyId, x => x.LastReviewTime, cancellationToken);
        }

        public async Task<(int TotalCount, int RelapseCount)> GetRecentPolicyHealthMetricsAsync(
            int policyVersion,
            DateTime sinceUtc,
            CancellationToken cancellationToken = default)
        {
            var stats = await _context.VocabularyReviewHistories
                .AsNoTracking()
                .Where(vrh => vrh.SrsPolicyVersion == policyVersion && vrh.ReviewTime >= sinceUtc)
                .GroupBy(_ => 1)
                .Select(group => new
                {
                    TotalCount = group.Count(),
                    RelapseCount = group.Count(x => x.Grade < 3)
                })
                .FirstOrDefaultAsync(cancellationToken);

            return stats is null ? (0, 0) : (stats.TotalCount, stats.RelapseCount);
        }
    }
}