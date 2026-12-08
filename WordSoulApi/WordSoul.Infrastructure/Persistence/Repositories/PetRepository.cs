using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Infrastructure.Persistence.Repositories
{
    public class PetRepository : IPetRepository
    {
        private readonly WordSoulDbContext _context;

        public PetRepository(WordSoulDbContext context)
        {
            _context = context;
        }

        //------------------------------- CREATE -----------------------------------
        // Tạo pet mới
        public async Task<Pet> CreatePetAsync(Pet pet, CancellationToken cancellationToken = default)
        {
            await _context.Pets.AddAsync(pet, cancellationToken);
            return pet;
        }

        //------------------------------- READ -----------------------------------
        // Lấy danh sách Pet với thông tin sở hữu của người dùng
        public async Task<IEnumerable<(Pet Pet, bool IsOwned)>> GetAllPetsAsync(
            int userId,
            string? name = null,
            PetRarity? rarity = null,
            PetType? type = null,
            bool? isOwned = null,
            int? vocabularySetId = null,
            int pageNumber = 1,
            int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            // Base query: left join Pets với UserOwnedPets
            var query = _context.Pets
                .GroupJoin(
                    _context.UserOwnedPets.Where(up => up.UserId == userId),
                    pet => pet.Id,
                    userPet => userPet.PetId,
                    (pet, userPetGroup) => new { Pet = pet, UserPetGroup = userPetGroup }
                )
                .SelectMany(
                    x => x.UserPetGroup.DefaultIfEmpty(),
                    (x, userPet) => new
                    {
                        x.Pet,
                        IsOwned = userPet != null
                    }
                );

            // Filter theo name
            if (!string.IsNullOrEmpty(name))
            {
                query = query.Where(x => x.Pet.Name.Contains(name));
            }

            // Filter theo rarity
            if (rarity.HasValue)
            {
                query = query.Where(x => x.Pet.Rarity == rarity.Value);
            }

            // Filter theo type
            if (type.HasValue)
            {
                query = query.Where(x => x.Pet.Type == type.Value || x.Pet.SecondaryType == type.Value);
            }

            // Filter theo isOwned
            if (isOwned.HasValue)
            {
                query = query.Where(x => x.IsOwned == isOwned.Value);
            }

            // Filter theo vocabularySetId và sắp xếp (NULL Order luôn nằm cuối để nhất quán giữa SQL Server và PostgreSQL)
            if (vocabularySetId.HasValue)
            {
                query = query.Where(x => x.Pet.SetRewardPets.Any(sp => sp.VocabularySetId == vocabularySetId.Value));
                query = query
                    .OrderBy(x => x.Pet.Rarity)
                    .ThenBy(x => x.Pet.Order == null)
                    .ThenBy(x => x.Pet.Order)
                    .ThenBy(x => x.Pet.Id);
            }
            else
            {
                query = query
                    .OrderBy(x => x.Pet.Order == null)
                    .ThenBy(x => x.Pet.Order)
                    .ThenBy(x => x.Pet.Id);
            }

            // Pagination
            query = query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize);

            var result = await query.ToListAsync(cancellationToken);

            return result.Select(x => (x.Pet, x.IsOwned));
        }

        // Lấy pet theo ID
        public async Task<Pet?> GetPetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Pets.FindAsync([id], cancellationToken);
        }

        public async Task<IReadOnlyList<Pet>> GetPetCatalogAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.Pets
                .AsNoTracking()
                .OrderBy(p => p.Id)
                .ToListAsync(cancellationToken);
        }

        public Task<PetImageAsset?> GetCurrentPetImageAsync(
            int petId,
            CancellationToken cancellationToken = default) =>
            GetCurrentPetImageBySlotAsync(petId, PetImageSlot.Base, cancellationToken);

        public Task<PetImageAsset?> GetCurrentPetImageBySlotAsync(
            int petId,
            PetImageSlot slot,
            CancellationToken cancellationToken = default) =>
            _context.PetImageAssets
                .SingleOrDefaultAsync(x => x.PetId == petId && x.Slot == slot && x.Status == "ACTIVE", cancellationToken);

        public async Task<int> GetMaxPetImageVersionAsync(
            int petId,
            PetImageSlot slot,
            CancellationToken cancellationToken = default)
        {
            return await _context.PetImageAssets
                .Where(x => x.PetId == petId && x.Slot == slot)
                .Select(x => (int?)x.Version)
                .MaxAsync(cancellationToken) ?? 0;
        }

        public async Task<IReadOnlyList<PetImageAsset>> GetActivePetImagesAsync(
            int petId,
            CancellationToken cancellationToken = default) =>
            await _context.PetImageAssets
                .AsNoTracking()
                .Where(x => x.PetId == petId && x.Status == "ACTIVE")
                .OrderBy(x => x.Slot)
                .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<PetImageAsset>> GetActivePetImagesByPetIdsAsync(
            IEnumerable<int> petIds,
            CancellationToken cancellationToken = default)
        {
            var ids = petIds.Distinct().ToList();
            if (ids.Count == 0)
                return [];

            return await _context.PetImageAssets
                .AsNoTracking()
                .Where(x => ids.Contains(x.PetId) && x.Status == "ACTIVE")
                .OrderBy(x => x.PetId)
                .ThenBy(x => x.Slot)
                .ToListAsync(cancellationToken);
        }

        public async Task AddPetImageAsync(
            PetImageAsset image,
            CancellationToken cancellationToken = default)
        {
            await _context.PetImageAssets.AddAsync(image, cancellationToken);
        }

        // Lấy ngẫu nhiên một số pet theo rarity, ưu tiên theo type của Theme (có fallback)
        public async Task<List<Pet>> GetRandomPetsByRarityAsync(
            PetRarity rarity,
            int count,
            IEnumerable<PetType>? preferredTypes = null,
            CancellationToken cancellationToken = default)
        {
            if (count <= 0)
                return [];

            var typeList = preferredTypes?.ToList();

            var activeInRarity = await _context.Pets
                .AsNoTracking()
                .Where(p => p.Rarity == rarity && p.IsActive)
                .ToListAsync(cancellationToken);

            if (activeInRarity.Count == 0)
                return [];

            if (typeList is { Count: > 0 })
            {
                var typeSet = typeList.ToHashSet();
                var preferred = activeInRarity
                    .Where(p => typeSet.Contains(p.Type) || (p.SecondaryType.HasValue && typeSet.Contains(p.SecondaryType.Value)))
                    .OrderBy(_ => Random.Shared.Next())
                    .Take(count)
                    .ToList();

                if (preferred.Count >= count)
                    return preferred;

                var takenIds = preferred.Select(p => p.Id).ToHashSet();
                var fallback = activeInRarity
                    .Where(p => !takenIds.Contains(p.Id))
                    .OrderBy(_ => Random.Shared.Next())
                    .Take(count - preferred.Count)
                    .ToList();

                preferred.AddRange(fallback);
                return preferred;
            }

            return activeInRarity
                .OrderBy(_ => Random.Shared.Next())
                .Take(count)
                .ToList();
        }


        //------------------------------- UPDATE -----------------------------------
        // Cập nhật pet
        public async Task<Pet> UpdatePetAsync(Pet pet, CancellationToken cancellationToken = default)
        {
            _context.Pets.Update(pet);
            return await Task.FromResult(pet);
        }

        //------------------------------- DELETE -----------------------------------
        // Xóa pet theo ID
        public async Task<bool> DeletePetAsync(int id, CancellationToken cancellationToken = default)
        {
            var pet = await _context.Pets.FindAsync([id], cancellationToken);
            if (pet == null) return false;

            _context.Pets.Remove(pet);
            return true;
        }
    }
}
