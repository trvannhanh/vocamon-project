using System.Data;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Infrastructure.Persistence.Repositories
{
    public class PronunciationAttemptRepository : IPronunciationAttemptRepository
    {
        private readonly WordSoulDbContext _context;

        public PronunciationAttemptRepository(WordSoulDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(PronunciationAttempt attempt, CancellationToken ct = default)
        {
            await _context.PronunciationAttempts.AddAsync(attempt, ct);
        }

        public async Task<PronunciationQuotaReservationResult> TryReserveQuotaAsync(
            PronunciationAttempt attempt,
            DateTime windowStartUtc,
            DateTime windowEndUtc,
            DateTime activeReservationStartUtc,
            int dailyUserLimit,
            int dailyVocabularyLimit,
            CancellationToken ct = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

            var activeAttempts = _context.PronunciationAttempts.Where(pa =>
                pa.UserId == attempt.UserId &&
                pa.AttemptTime >= windowStartUtc &&
                pa.AttemptTime < windowEndUtc &&
                (pa.Status == PronunciationAttemptStatus.Completed ||
                 (pa.Status == PronunciationAttemptStatus.Processing && pa.AttemptTime >= activeReservationStartUtc)));

            var userAttemptCount = await activeAttempts.CountAsync(ct);
            if (userAttemptCount >= dailyUserLimit)
            {
                await transaction.RollbackAsync(ct);
                return new PronunciationQuotaReservationResult(false, "USER_DAILY", dailyUserLimit, windowEndUtc);
            }

            var vocabularyAttemptCount = await activeAttempts.CountAsync(
                pa => pa.VocabularyId == attempt.VocabularyId, ct);
            if (vocabularyAttemptCount >= dailyVocabularyLimit)
            {
                await transaction.RollbackAsync(ct);
                return new PronunciationQuotaReservationResult(false, "VOCABULARY_DAILY", dailyVocabularyLimit, windowEndUtc);
            }

            await _context.PronunciationAttempts.AddAsync(attempt, ct);
            await _context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return new PronunciationQuotaReservationResult(true, null, 0, windowEndUtc);
        }

        public Task<PronunciationAttempt?> GetByAudioAttemptIdAsync(int userId, Guid audioAttemptId, CancellationToken ct = default) =>
            _context.PronunciationAttempts.SingleOrDefaultAsync(
                pa => pa.UserId == userId && pa.AudioAttemptId == audioAttemptId, ct);

        public async Task<PronunciationStreakUpdateResult> CompleteWithStreakAsync(
            PronunciationAttempt attempt,
            bool qualifiesForStreak,
            CancellationToken ct = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

            var previous = await _context.PronunciationAttempts
                .AsNoTracking()
                .Where(pa => pa.UserId == attempt.UserId && pa.Id != attempt.Id &&
                    pa.Status == PronunciationAttemptStatus.Completed)
                .OrderByDescending(pa => pa.CompletedAt)
                .ThenByDescending(pa => pa.Id)
                .Select(pa => new { pa.ConsecutivePerfectCount, pa.PolicyVersion })
                .FirstOrDefaultAsync(ct);

            var policyChanged = previous is not null && previous.PolicyVersion != attempt.PolicyVersion;
            var alreadyContributedToday = qualifiesForStreak && await _context.PronunciationAttempts
                .AsNoTracking()
                .AnyAsync(pa => pa.UserId == attempt.UserId && pa.Id != attempt.Id &&
                    pa.VocabularyId == attempt.VocabularyId &&
                    pa.Status == PronunciationAttemptStatus.Completed &&
                    pa.Classification == "MASTERED" &&
                    pa.AttemptTime >= attempt.AttemptTime.Date &&
                    pa.AttemptTime < attempt.AttemptTime.Date.AddDays(1), ct);

            var previousCount = policyChanged ? 0 : previous?.ConsecutivePerfectCount ?? 0;
            var disposition = !qualifiesForStreak
                ? "RESET_NOT_MASTERED"
                : policyChanged
                    ? alreadyContributedToday ? "RESET_POLICY_CHANGED_DUPLICATE" : "RESET_POLICY_CHANGED_AND_INCREMENTED"
                    : alreadyContributedToday ? "PRESERVED_DUPLICATE_VOCABULARY_DAY" : "INCREMENTED";
            var count = !qualifiesForStreak
                ? 0
                : alreadyContributedToday
                    ? previousCount
                    : previousCount + 1;

            attempt.ConsecutivePerfectCount = count;
            attempt.StreakDisposition = disposition;
            await _context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return new PronunciationStreakUpdateResult(count, disposition, attempt.PolicyVersion);
        }

        public async Task<List<PronunciationAttempt>> GetByUserAndVocabAsync(
            int userId,
            int vocabularyId,
            int limit = 10,
            CancellationToken ct = default)
        {
            return await _context.PronunciationAttempts
                .AsNoTracking()
                .Include(pa => pa.Vocabulary)
                .Where(pa => pa.UserId == userId && pa.VocabularyId == vocabularyId && pa.Status == PronunciationAttemptStatus.Completed)
                .OrderByDescending(pa => pa.AttemptTime)
                .Take(limit)
                .ToListAsync(ct);
        }

        public async Task<PronunciationHistoryPageData> GetHistoryPageAsync(
            int userId,
            int vocabularyId,
            PronunciationHistoryKind kind,
            int pageNumber,
            int pageSize,
            CancellationToken ct = default)
        {
            var finalAttempts = _context.PronunciationAttempts
                .AsNoTracking()
                .Where(pa => pa.UserId == userId && pa.VocabularyId == vocabularyId &&
                    (pa.Status == PronunciationAttemptStatus.Completed ||
                     pa.Status == PronunciationAttemptStatus.TechnicalFailure));
            var scoredCount = await finalAttempts.CountAsync(
                pa => pa.Status == PronunciationAttemptStatus.Completed, ct);
            var technicalFailureCount = await finalAttempts.CountAsync(
                pa => pa.Status == PronunciationAttemptStatus.TechnicalFailure, ct);
            var filtered = kind switch
            {
                PronunciationHistoryKind.Scored => finalAttempts.Where(
                    pa => pa.Status == PronunciationAttemptStatus.Completed),
                PronunciationHistoryKind.TechnicalFailure => finalAttempts.Where(
                    pa => pa.Status == PronunciationAttemptStatus.TechnicalFailure),
                _ => finalAttempts
            };
            var totalCount = await filtered.CountAsync(ct);
            var items = await filtered.OrderByDescending(pa => pa.AttemptTime).ThenByDescending(pa => pa.Id)
                .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(ct);
            return new PronunciationHistoryPageData(items, totalCount, scoredCount, technicalFailureCount);
        }

        public async Task<int> GetTotalPerfectCountAsync(int userId, CancellationToken ct = default)
        {
            return await _context.PronunciationAttempts
                .AsNoTracking()
                .CountAsync(pa => pa.UserId == userId && pa.Status == PronunciationAttemptStatus.Completed && pa.Result == PronunciationResult.Perfect, ct);
        }

        public async Task<int> GetDistinctWordsPracticedAsync(int userId, CancellationToken ct = default)
        {
            return await _context.PronunciationAttempts
                .AsNoTracking()
                .Where(pa => pa.UserId == userId && pa.Status == PronunciationAttemptStatus.Completed)
                .Select(pa => pa.VocabularyId)
                .Distinct()
                .CountAsync(ct);
        }

        public async Task<PronunciationStatsDto> GetUserStatsAsync(int userId, CancellationToken ct = default)
        {
            var stats = await _context.PronunciationAttempts
                .AsNoTracking()
                .Where(pa => pa.UserId == userId && pa.Status == PronunciationAttemptStatus.Completed)
                .GroupBy(pa => pa.UserId)
                .Select(g => new
                {
                    TotalAttempts = g.Count(),
                    PerfectCount = g.Count(pa => pa.Result == PronunciationResult.Perfect),
                    NearMissCount = g.Count(pa => pa.Result == PronunciationResult.NearMiss),
                    WrongCount = g.Count(pa => pa.Result == PronunciationResult.Wrong),
                    DistinctWordsPracticed = g.Select(pa => pa.VocabularyId).Distinct().Count()
                })
                .FirstOrDefaultAsync(ct);

            if (stats == null)
            {
                return new PronunciationStatsDto();
            }

            return new PronunciationStatsDto
            {
                TotalAttempts = stats.TotalAttempts,
                PerfectCount = stats.PerfectCount,
                NearMissCount = stats.NearMissCount,
                WrongCount = stats.WrongCount,
                DistinctWordsPracticed = stats.DistinctWordsPracticed,
                PerfectRate = stats.TotalAttempts > 0 
                    ? Math.Round((double)stats.PerfectCount / stats.TotalAttempts * 100, 1) 
                    : 0
            };
        }
    }
}
