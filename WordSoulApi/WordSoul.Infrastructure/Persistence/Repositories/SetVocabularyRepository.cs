using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Domain.Entities;

namespace WordSoul.Infrastructure.Persistence.Repositories
{
    public class SetVocabularyRepository : ISetVocabularyRepository
    {
        private readonly WordSoulDbContext _context;

        public SetVocabularyRepository(WordSoulDbContext context)
        {
            _context = context;
        }

        //-------------------------------------CREATE-------------------------------------------

        // Tạo liên kết từ vựng vào bộ từ vựng
        public async Task<SetVocabulary> CreateSetVocabularyAsync(SetVocabulary setVocabulary, CancellationToken cancellationToken = default)
        {
            await _context.SetVocabularies.AddAsync(setVocabulary, cancellationToken);
            return setVocabulary;
        }

        //-------------------------------------READ-------------------------------------------

        // Lấy liên kết từ vựng và bộ từ vựng
        public async Task<SetVocabulary?> GetSetVocabularyAsync(int vocabId, int setId, CancellationToken cancellationToken = default)
        {
            return await _context.SetVocabularies
                .Include(sv => sv.Vocabulary)
                .FirstOrDefaultAsync(sv => sv.VocabularySetId == setId && sv.VocabularyId == vocabId, cancellationToken);
        }

        // Lấy danh sách từ vựng của bộ từ vựng
        public async Task<(IEnumerable<Vocabulary> Vocabularies, int TotalCount)> GetVocabulariesFromSetAsync(int vocabularySetId, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
        {
            var query = _context.SetVocabularies
                .Include(sv => sv.Vocabulary)
                .Where(sv => sv.VocabularySetId == vocabularySetId)
                .OrderBy(sv => sv.Order);

            var totalCount = await query.CountAsync(cancellationToken);

            var vocabularies = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(sv => sv.Vocabulary)
                .ToListAsync(cancellationToken);

            return (vocabularies, totalCount);
        }

        // Lấy bộ từ vựng theo ID kèm chi tiết các từ vựng bên trong với phân trang
        public async Task<VocabularySet?> GetVocabularySetFullDetailsAsync(int id, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            return await _context.VocabularySets
                .AsNoTracking()
                .Include(vs => vs.CreatedBy)
                .Include(vs => vs.SetVocabularies)
                .ThenInclude(sv => sv.Vocabulary)
                .Where(vs => vs.Id == id)
                .Select(vs => new VocabularySet
                {
                    Id = vs.Id,
                    Title = vs.Title,
                    Theme = vs.Theme,
                    ImageUrl = vs.ImageUrl,
                    Description = vs.Description,
                    DifficultyLevel = vs.DifficultyLevel,
                    IsActive = vs.IsActive,
                    IsPublic = vs.IsPublic,
                    CreatedById = vs.CreatedById,
                    CreatedBy = vs.CreatedBy,
                    CreatedAt = vs.CreatedAt,
                    SetVocabularies = vs.SetVocabularies
                        .OrderBy(sv => sv.Order)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        // Return effective set content in display order, ready for immutable session pinning.
        public async Task<IEnumerable<Vocabulary>> GetUnlearnedVocabulariesFromSetAsync(
            int userId,
            int setId,
            int take = 5,
            CancellationToken cancellationToken = default)
        {
            return await GetUnlearnedVocabulariesExcludingAsync(userId, setId, [], take, cancellationToken);
        }

        public async Task<IEnumerable<Vocabulary>> GetUnlearnedVocabulariesExcludingAsync(
            int userId,
            int setId,
            IReadOnlyCollection<int> excludeVocabularyIds,
            int take = 1,
            CancellationToken cancellationToken = default)
        {
            if (take <= 0) return [];

            return await ProjectEffectiveVocabularies(
                    BuildUnlearnedSetQuery(userId, setId, excludeVocabularyIds)
                        .OrderBy(sv => sv.Order)
                        .ThenBy(sv => sv.VocabularyId)
                        .Take(take))
                .ToListAsync(cancellationToken);
        }

        public async Task<List<Vocabulary>> GetUnlearnedVocabulariesByIdsFromSetAsync(
            int userId,
            int setId,
            IReadOnlyCollection<int> vocabularyIds,
            CancellationToken cancellationToken = default)
        {
            if (vocabularyIds.Count == 0) return [];

            return await ProjectEffectiveVocabularies(
                    BuildUnlearnedSetQuery(userId, setId)
                        .Where(sv => vocabularyIds.Contains(sv.VocabularyId))
                        .OrderBy(sv => sv.Order)
                        .ThenBy(sv => sv.VocabularyId))
                .ToListAsync(cancellationToken);
        }

        public async Task<int> CountUnlearnedVocabulariesExcludingAsync(
            int userId,
            int setId,
            IReadOnlyCollection<int> excludeVocabularyIds,
            CancellationToken cancellationToken = default)
        {
            return await BuildUnlearnedSetQuery(userId, setId, excludeVocabularyIds)
                .CountAsync(cancellationToken);
        }

        private IQueryable<SetVocabulary> BuildUnlearnedSetQuery(
            int userId,
            int setId,
            IReadOnlyCollection<int>? excludeVocabularyIds = null)
        {
            // Lấy các từ vựng trong bộ mà người dùng chưa học (chưa có UserVocabularyProgress).
            var query = _context.SetVocabularies
                .AsNoTracking()
                .Where(sv => sv.VocabularySetId == setId && !_context.UserVocabularyProgresses
                    .Any(uvp => uvp.UserId == userId && uvp.VocabularyId == sv.VocabularyId));

            if (excludeVocabularyIds is { Count: > 0 })
            {
                query = query.Where(sv => !excludeVocabularyIds.Contains(sv.VocabularyId));
            }

            return query;
        }

        private static IQueryable<Vocabulary> ProjectEffectiveVocabularies(IQueryable<SetVocabulary> query)
        {
            return query.Select(sv => new Vocabulary
            {
                Id = sv.VocabularyId,
                Word = sv.Vocabulary!.Word,
                Meaning = sv.OverrideMeaning ?? sv.Vocabulary.Meaning,
                Pronunciation = sv.OverridePronunciation ?? sv.Vocabulary.Pronunciation,
                Description = sv.OverrideDescription ?? sv.Vocabulary.Description,
                ExampleSentence = sv.OverrideExampleSentence ?? sv.Vocabulary.ExampleSentence,
                PartOfSpeech = sv.Vocabulary.PartOfSpeech,
                CEFRLevel = sv.Vocabulary.CEFRLevel,
                ImageUrl = sv.Vocabulary.ImageUrl,
                PronunciationUrl = sv.Vocabulary.PronunciationUrl,
                ExampleSentenceAudioUrl = sv.Vocabulary.ExampleSentenceAudioUrl,
                ImageAssetId = sv.Vocabulary.ImageAssetId,
                PronunciationAssetId = sv.Vocabulary.PronunciationAssetId
            });
        }

        // Lấy các từ vựng cần ôn tập của user
        public async Task<IEnumerable<Vocabulary>> GetUnreviewdVocabulariesFromSetAsync(int userId, int take = 5, CancellationToken cancellationToken = default)
        {
            return await _context.UserVocabularyProgresses
                .AsNoTracking()
                .Where(uvp => uvp.UserId == userId && uvp.NextReviewTime <= DateTime.UtcNow)
                .Select(uvp => uvp.Vocabulary)
                .OrderBy(v => v.Id)
                .Take(take)
                .ToListAsync(cancellationToken);
        }

        // Lấy giá trị Order lớn nhất trong bảng SetVocabularies
        public async Task<int> GetVocabularyOrderMaxAsync(int setId, CancellationToken cancellationToken = default)
        {
            var max = await _context.SetVocabularies
                .Where(sv => sv.VocabularySetId == setId)
                .Select(sv => (int?)sv.Order)
                .MaxAsync(cancellationToken);
            return max ?? 0;
        }

        //-------------------------------------DELETE-------------------------------------------

        // Xóa liên kết từ vựng và bộ từ vựng
        public async Task<bool> DeleteSetVocabularyAsync(SetVocabulary setVocabulary, CancellationToken cancellationToken = default)
        {
            var existingSetVocabulary = await _context.SetVocabularies.FindAsync(
                [setVocabulary.VocabularySetId, setVocabulary.VocabularyId],
                cancellationToken);

            if (existingSetVocabulary == null) return false;

            _context.SetVocabularies.Remove(existingSetVocabulary);
            return true;
        }

        //-------------------------------------UPDATE-------------------------------------------

        // Cập nhật SetVocabulary (bao gồm Override fields)
        public Task<SetVocabulary> UpdateSetVocabularyAsync(SetVocabulary setVocabulary, CancellationToken cancellationToken = default)
        {
            _context.SetVocabularies.Update(setVocabulary);
            return Task.FromResult(setVocabulary);
        }

        //-------------------------------------OTHER------------------------------------------

        // Kiểm tra từ vựng đã tồn tại trong bộ chưa
        public async Task<bool> CheckVocabularyExistFromSetAsync(string word, int setId, CancellationToken cancellationToken = default)
        {
            return await _context.SetVocabularies
                .AnyAsync(sv => sv.VocabularySetId == setId && sv.Vocabulary.Word == word, cancellationToken);
        }

        // Đếm tổng từ vựng trong bộ
        public async Task<int> CountVocabulariesInSetAsync(int vocabularySetId, CancellationToken cancellationToken = default)
        {
            return await _context.SetVocabularies
                .AsNoTracking()
                .CountAsync(sv => sv.VocabularySetId == vocabularySetId, cancellationToken);
        }

        // Lấy danh sách VocabularyId của tất cả từ trong bộ (dùng cho progress query)
        public async Task<List<int>> GetVocabularyIdsInSetAsync(int setId, CancellationToken cancellationToken = default)
        {
            return await _context.SetVocabularies
                .AsNoTracking()
                .Where(sv => sv.VocabularySetId == setId)
                .Select(sv => sv.VocabularyId)
                .ToListAsync(cancellationToken);
        }
    }
}
