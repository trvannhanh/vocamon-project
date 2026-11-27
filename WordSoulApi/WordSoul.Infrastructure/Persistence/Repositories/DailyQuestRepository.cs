using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Domain.Entities;

namespace WordSoul.Infrastructure.Persistence.Repositories
{
    public class DailyQuestRepository : IDailyQuestRepository
    {
        private readonly WordSoulDbContext _context;

        public DailyQuestRepository(WordSoulDbContext context)
        {
            _context = context;
        }

        public async Task<List<DailyQuest>> GetActiveQuestsAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.DailyQuests
                .AsNoTracking()
                .Where(q => q.IsActive)
                .OrderBy(q => q.Id)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<DailyQuest>> GetAllQuestsAsync(
            bool? isActive = null,
            CancellationToken cancellationToken = default)
        {
            var query = _context.DailyQuests.AsNoTracking().AsQueryable();
            if (isActive.HasValue)
            {
                query = query.Where(q => q.IsActive == isActive.Value);
            }

            return await query
                .OrderBy(q => q.Id)
                .ToListAsync(cancellationToken);
        }

        public async Task<DailyQuest?> GetByIdAsync(
            int questId,
            CancellationToken cancellationToken = default)
        {
            return await _context.DailyQuests.FindAsync(questId,
                cancellationToken);
        }

        public Task CreateQuestAsync(DailyQuest quest, CancellationToken ct = default)
        {
            _context.DailyQuests.Add(quest);
            return Task.CompletedTask;
        }

        public Task UpdateQuestAsync(DailyQuest quest, CancellationToken ct = default)
        {
            _context.DailyQuests.Update(quest);
            return Task.CompletedTask;
        }

        public async Task<bool> DeleteQuestAsync(int questId, CancellationToken ct = default)
        {
            var quest = await _context.DailyQuests.FindAsync(questId, ct);
            if (quest == null) return false;
            _context.DailyQuests.Remove(quest);
            return true;
        }
    }
}
