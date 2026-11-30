using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Infrastructure.Persistence.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly WordSoulDbContext _context;

        public UserRepository(WordSoulDbContext context)
        {
            _context = context;
        }

        //------------------------------- READ -----------------------------------

        // Lấy tất cả người dùng với filter và pagination
        public async Task<IEnumerable<User>> GetAllUsersAsync(
            string? name,
            string? email,
            UserRole? role,
            bool? topXP,
            bool? topAP,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var query = _context.Users
                .Include(u => u.UserOwnedPets)
                .AsQueryable();

            // Bộ lọc tên & email
            if (!string.IsNullOrWhiteSpace(name))
                query = query.Where(u => u.Username.Contains(name));

            if (!string.IsNullOrWhiteSpace(email))
                query = query.Where(u => u.Email.Contains(email));

            // Bộ lọc theo Role
            if (role.HasValue)
                query = query.Where(u => u.Role == role.Value);

            // Sắp xếp theo XP
            if (topXP.HasValue)
            {
                query = topXP.Value
                    ? query.OrderByDescending(u => u.XP)
                    : query.OrderBy(u => u.XP);
            }

            // Sắp xếp theo AP
            if (topAP.HasValue)
            {
                query = query.Expression.Type == typeof(IOrderedQueryable<User>)
                    ? topAP.Value
                        ? ((IOrderedQueryable<User>)query).ThenByDescending(u => u.AP)
                        : ((IOrderedQueryable<User>)query).ThenBy(u => u.AP)
                    : topAP.Value
                        ? query.OrderByDescending(u => u.AP)
                        : query.OrderBy(u => u.AP);
            }

            if (!topXP.HasValue && !topAP.HasValue)
            {
                query = query.OrderBy(u => u.Id);
            }

            // Phân trang
            return await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);
        }

        // Lấy người dùng theo ID
        public async Task<User?> GetUserByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        }

        public async Task<User?> GetTrackedUserByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Users
                .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        }

        public Task<List<UserStreakFreezeHistory>> GetStreakFreezeHistoriesAsync(
            int userId, CancellationToken cancellationToken = default) =>
            _context.UserStreakFreezeHistories
                .AsNoTracking()
                .Where(h => h.UserId == userId)
                .OrderByDescending(h => h.FrozenVietnamDate)
                .ToListAsync(cancellationToken);

        public async Task AddStreakFreezeHistoryAsync(
            UserStreakFreezeHistory history, CancellationToken cancellationToken = default) =>
            await _context.UserStreakFreezeHistories.AddAsync(history, cancellationToken);

        // Lấy người dùng theo ID kèm các quan hệ
        public async Task<User?> GetUserWithRelationsAsync(int userId, CancellationToken cancellationToken = default)
        {
            return await _context.Users
                .Include(u => u.UserOwnedPets).ThenInclude(up => up.Pet)
                .Include(u => u.UserVocabularyProgresses).ThenInclude(p => p.Vocabulary)
                .AsSplitQuery() // Chia truy vấn thành nhiều truy vấn
                .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        }

        // Lấy danh sách timestamp hoàn thành phiên học của người dùng (chỉ tính phiên IsCompleted)
        public async Task<List<DateTime>> GetLearningSessionDatesAsync(int userId, CancellationToken cancellationToken = default)
        {
            return await _context.LearningSessions
                .Where(s => s.UserId == userId && s.IsCompleted)
                .Select(s => s.EndTime)
                .OrderByDescending(d => d)
                .ToListAsync(cancellationToken);
        }

        //------------------------------- UPDATE -----------------------------------

        // Cập nhật thông tin người dùng
        public async Task<User> UpdateUserAsync(User user, CancellationToken cancellationToken = default)
        {
            _context.Users.Update(user);
            return await Task.FromResult(user);
        }

        // Cập nhật XP và AP của người dùng
        public async Task<(int XP, int AP)> UpdateUserXPAndAPAsync(int userId, int xp, int ap, CancellationToken cancellationToken = default)
        {
            var user = await _context.Users.FindAsync(new object[] { userId }, cancellationToken);
            if (user == null)
                throw new InvalidOperationException("User not found");

            user.XP += xp;
            user.AP += ap;

            _context.Users.Update(user);
            return (user.XP, user.AP);
        }

        // Cập nhật cooldown tạm tắt câu hỏi Listening
        public Task UpdateListeningMutedUntilAsync(
            int userId,
            DateTime? mutedUntilUtc,
            CancellationToken cancellationToken = default) =>
            UpdateUserMuteCooldownAsync(
                userId,
                user => user.ListeningMutedUntilUtc = mutedUntilUtc,
                cancellationToken);

        // Cập nhật cooldown tạm tắt câu hỏi Speaking
        public Task UpdateSpeakingMutedUntilAsync(
            int userId,
            DateTime? mutedUntilUtc,
            CancellationToken cancellationToken = default) =>
            UpdateUserMuteCooldownAsync(
                userId,
                user => user.SpeakingMutedUntilUtc = mutedUntilUtc,
                cancellationToken);

        private async Task UpdateUserMuteCooldownAsync(
            int userId,
            Action<User> applyMute,
            CancellationToken cancellationToken)
        {
            var user = await _context.Users.FindAsync(new object[] { userId }, cancellationToken);
            if (user == null)
                throw new KeyNotFoundException($"User with ID {userId} not found.");

            applyMute(user);
        }

        //------------------------------- DELETE -----------------------------------

        // Xóa người dùng theo ID
        public async Task<bool> DeleteUserAsync(int id, CancellationToken cancellationToken = default)
        {
            var user = await GetUserByIdAsync(id, cancellationToken);
            if (user == null) return false;

            _context.Users.Remove(user);
            return true;
        }
    }
}