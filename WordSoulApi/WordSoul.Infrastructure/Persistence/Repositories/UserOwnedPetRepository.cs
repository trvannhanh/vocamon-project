using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Domain.Entities;

namespace WordSoul.Infrastructure.Persistence.Repositories
{
    public class UserOwnedPetRepository : IUserOwnedPetRepository
    {
        private readonly WordSoulDbContext _context;

        public UserOwnedPetRepository(WordSoulDbContext context)
        {
            _context = context;
        }

        //-------------------------------------CREATE-----------------------------------------

        // Thêm pet vào danh sách sở hữu của người dùng
        public async Task CreateUserOwnedPetAsync(UserOwnedPet userOwnedPet, CancellationToken cancellationToken = default)
        {
            await _context.UserOwnedPets.AddAsync(userOwnedPet, cancellationToken);
        }

        public Task<PetAcquisitionOperation?> GetAcquisitionOperationAsync(
            string sourceModule,
            string referenceEventId,
            CancellationToken cancellationToken = default) =>
            _context.PetAcquisitionOperations
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.SourceModule == sourceModule && x.ReferenceEventId == referenceEventId,
                    cancellationToken);

        public async Task AddAcquisitionOperationAsync(
            PetAcquisitionOperation operation,
            CancellationToken cancellationToken = default) =>
            await _context.PetAcquisitionOperations.AddAsync(operation, cancellationToken);

        public Task<PetDuplicateClaim?> GetDuplicateClaimAsync(Guid claimId, CancellationToken cancellationToken = default) =>
            _context.PetDuplicateClaims.FirstOrDefaultAsync(x => x.Id == claimId, cancellationToken);

        public Task<PetDuplicateClaim?> GetDuplicateClaimByAcquisitionAsync(
            Guid acquisitionOperationId, CancellationToken cancellationToken = default) =>
            _context.PetDuplicateClaims.AsNoTracking()
                .FirstOrDefaultAsync(x => x.AcquisitionOperationId == acquisitionOperationId, cancellationToken);

        public Task<PetDuplicateLedgerEntry?> GetDuplicateLedgerByOperationAsync(
            Guid operationId, CancellationToken cancellationToken = default) =>
            _context.PetDuplicateLedgerEntries.AsNoTracking()
                .FirstOrDefaultAsync(x => x.ResolutionOperationId == operationId, cancellationToken);

        public async Task AddDuplicateClaimAsync(PetDuplicateClaim claim, CancellationToken cancellationToken = default) =>
            await _context.PetDuplicateClaims.AddAsync(claim, cancellationToken);

        public async Task AddDuplicateLedgerEntryAsync(
            PetDuplicateLedgerEntry entry, CancellationToken cancellationToken = default) =>
            await _context.PetDuplicateLedgerEntries.AddAsync(entry, cancellationToken);

        public Task<int> CountVariantsAsync(int userOwnedPetId, CancellationToken cancellationToken = default) =>
            _context.OwnedPetVariants.CountAsync(x => x.UserOwnedPetId == userOwnedPetId, cancellationToken);

        public async Task AddVariantAsync(OwnedPetVariant variant, CancellationToken cancellationToken = default) =>
            await _context.OwnedPetVariants.AddAsync(variant, cancellationToken);

        public async Task<int> GetDailyGrowthMaterialIssuedAsync(
            int userId, DateTime dayStartUtc, CancellationToken cancellationToken = default) =>
            await _context.PetDuplicateLedgerEntries
                .Where(x => x.UserId == userId && x.Action == "GROWTH_MATERIAL" && x.CreatedAtUtc >= dayStartUtc)
                .SumAsync(x => (int?)x.Amount, cancellationToken) ?? 0;

        public Task<PetGrowthMaterialBalance?> GetGrowthMaterialBalanceAsync(
            int userId, CancellationToken cancellationToken = default) =>
            _context.PetGrowthMaterialBalances.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        public async Task AddGrowthMaterialBalanceAsync(
            PetGrowthMaterialBalance balance, CancellationToken cancellationToken = default) =>
            await _context.PetGrowthMaterialBalances.AddAsync(balance, cancellationToken);

        public Task<PetGrowthMaterialLedgerEntry?> GetGrowthMaterialLedgerAsync(
            string sourceModule, string referenceEventId, CancellationToken cancellationToken = default) =>
            _context.PetGrowthMaterialLedgerEntries
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.SourceModule == sourceModule && x.ReferenceEventId == referenceEventId,
                    cancellationToken);

        public async Task AddGrowthMaterialLedgerAsync(
            PetGrowthMaterialLedgerEntry entry, CancellationToken cancellationToken = default) =>
            await _context.PetGrowthMaterialLedgerEntries.AddAsync(entry, cancellationToken);

        public async Task<int> GetDailyPositiveGrowthMaterialLedgerAsync(
            int userId, DateTime dayStartUtc, CancellationToken cancellationToken = default) =>
            await _context.PetGrowthMaterialLedgerEntries
                .Where(x => x.UserId == userId && x.DeltaAmount > 0 && x.CreatedAtUtc >= dayStartUtc)
                .SumAsync(x => (int?)x.DeltaAmount, cancellationToken) ?? 0;

        public async Task<int> GetConsecutiveFailedCatchCountAsync(
            int userId, int petId, CancellationToken cancellationToken = default)
        {
            var recentOutcomes = await _context.PetAcquisitionOperations
                .AsNoTracking()
                .Where(x => x.UserId == userId && x.PetId == petId)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => x.OutcomeCode)
                .Take(10)
                .ToListAsync(cancellationToken);

            var count = 0;
            foreach (var outcome in recentOutcomes)
            {
                if (!string.Equals(outcome, "NOT_GRANTED", StringComparison.Ordinal))
                    break;
                count++;
            }

            return count;
        }

        public Task<PetExperienceLedgerEntry?> GetExperienceLedgerAsync(
            string sourceModule, string referenceEventId, CancellationToken cancellationToken = default) =>
            _context.PetExperienceLedgerEntries.AsNoTracking().FirstOrDefaultAsync(
                x => x.SourceModule == sourceModule && x.ReferenceEventId == referenceEventId,
                cancellationToken);

        public async Task AddExperienceLedgerAsync(
            PetExperienceLedgerEntry entry, CancellationToken cancellationToken = default) =>
            await _context.PetExperienceLedgerEntries.AddAsync(entry, cancellationToken);

        public Task<PetEvolutionOperation?> GetEvolutionOperationAsync(
            Guid operationId, CancellationToken cancellationToken = default) =>
            _context.PetEvolutionOperations.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == operationId, cancellationToken);

        public async Task AddEvolutionOperationAsync(
            PetEvolutionOperation operation, CancellationToken cancellationToken = default) =>
            await _context.PetEvolutionOperations.AddAsync(operation, cancellationToken);

        public Task<PetActiveSelectionOperation?> GetActiveSelectionOperationAsync(
            Guid operationId, CancellationToken cancellationToken = default) =>
            _context.PetActiveSelectionOperations.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == operationId, cancellationToken);

        public async Task AddActiveSelectionOperationAsync(
            PetActiveSelectionOperation operation, CancellationToken cancellationToken = default) =>
            await _context.PetActiveSelectionOperations.AddAsync(operation, cancellationToken);

        public Task<PetCollectionState?> GetCollectionStateAsync(
            int userId, CancellationToken cancellationToken = default) =>
            _context.PetCollectionStates.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        public async Task AddCollectionStateAsync(
            PetCollectionState state, CancellationToken cancellationToken = default) =>
            await _context.PetCollectionStates.AddAsync(state, cancellationToken);

        //-------------------------------------READ-------------------------------------------

        // Lấy sự sở hữu pet của người dùng
        public async Task<UserOwnedPet?> GetUserOwnedPetByUserAndPetIdAsync(int userId, int petId, CancellationToken cancellationToken = default)
        {
            return await _context.UserOwnedPets
                .Include(uop => uop.Pet)
                .FirstOrDefaultAsync(uop => uop.UserId == userId && uop.PetId == petId, cancellationToken);
        }

        // Lấy tất cả pet sở hữu của người dùng
        public async Task<IEnumerable<UserOwnedPet>> GetAllUserOwnedPetByUserIdAsync(int userId, CancellationToken cancellationToken = default)
        {
            return await _context.UserOwnedPets
                .Include(uop => uop.Pet)
                .Where(uop => uop.UserId == userId)
                .ToListAsync(cancellationToken);
        }

        // Lấy pet đang active của người dùng
        public async Task<Pet?> GetActivePetByUserIdAsync(int userId, CancellationToken cancellationToken = default)
        {
            var userOwnedPets = await _context.UserOwnedPets
                .Include(p => p.Pet)
                .Where(p => p.UserId == userId && p.IsActive)
                .FirstOrDefaultAsync(cancellationToken);

            var activePet = userOwnedPets?.Pet;
            return activePet;
        }

        public Task<UserOwnedPet?> GetUserOwnedPetByIdAsync(
            int userId, int userOwnedPetId, CancellationToken cancellationToken = default) =>
            _context.UserOwnedPets.Include(x => x.Pet)
                .FirstOrDefaultAsync(x => x.UserId == userId && x.Id == userOwnedPetId, cancellationToken);

        public Task<UserOwnedPet?> GetActiveOwnedPetByUserIdAsync(
            int userId, CancellationToken cancellationToken = default) =>
            _context.UserOwnedPets.Include(x => x.Pet)
                .FirstOrDefaultAsync(x => x.UserId == userId && x.IsActive, cancellationToken);

        // Lấy pet ngẫu nhiên theo SetId dựa trên DropRate
        public async Task<Pet?> GetRandomPetBySetIdAsync(int vocabularySetId, CancellationToken cancellationToken = default)
        {
            var setPets = await _context.SetRewardPets
                .Include(sp => sp.Pet)
                .Where(sp => sp.VocabularySetId == vocabularySetId)
                .ToListAsync(cancellationToken);

            if (!setPets.Any()) return null;

            var random = new Random(Guid.NewGuid().GetHashCode());
            var eligiblePets = new List<Pet>();

            foreach (var sp in setPets)
            {
                double roll = random.NextDouble(); // 0.0 -> 1.0
                if (roll <= sp.DropRate) // Kiểm tra nếu pet được chọn dựa trên DropRate
                {
                    eligiblePets.Add(sp.Pet);
                }
            }

            if (!eligiblePets.Any()) return null;

            var chosenPet = eligiblePets[random.Next(eligiblePets.Count)];

            return chosenPet;
        }

        //-------------------------------------UPDATE-----------------------------------------

        // Cập nhật sự sở hữu pet của người dùng
        public async Task UpdateUserOwnedPetAsync(UserOwnedPet userOwnedPet, CancellationToken cancellationToken = default)
        {
            _context.UserOwnedPets.Update(userOwnedPet);
            await Task.CompletedTask;
        }

        //-------------------------------------DELETE-----------------------------------------

        // Xóa sự sở hữu pet
        public async Task DeleteUserOwnedPetAsync(UserOwnedPet userOwnedPet, CancellationToken cancellationToken = default)
        {
            _context.UserOwnedPets.Remove(userOwnedPet);
            await Task.CompletedTask;
        }

        //-------------------------------------OTHER------------------------------------------

        // Kiểm tra người dùng có sở hữu pet này chưa
        public async Task<bool> CheckPetOwnedByUserAsync(int userId, int petId, CancellationToken cancellationToken = default)
        {
            return await _context.UserOwnedPets.AnyAsync(up => up.UserId == userId && up.PetId == petId, cancellationToken);
        }
    }
}
