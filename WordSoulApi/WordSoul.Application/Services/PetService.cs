using Microsoft.Extensions.Logging;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services
{
    public class PetService : IPetService
    {
        private readonly IUnitOfWork _uow;
        private readonly ILogger<PetService> _logger;
        private readonly IUploadAssetsService _uploadAssetsService;
        private readonly IActivityLogService _activityLogService;

        public PetService(
            IUnitOfWork uow,
            ILogger<PetService> logger,
            IUploadAssetsService uploadAssetsService,
            IActivityLogService activityLogService)
        {
            _uow = uow;
            _logger = logger;
            _uploadAssetsService = uploadAssetsService;
            _activityLogService = activityLogService;
        }

        // ============================================================================
        // CREATE
        // ============================================================================

        public async Task<PetDto> CreatePetAsync(CreatePetDto petDto, string? imageUrl)
        {
            _logger.LogInformation("Creating pet: {Name}", petDto.Name);

            if (string.IsNullOrWhiteSpace(petDto.Name))
                throw new ArgumentException("Name is required.", nameof(petDto.Name));

            var pet = new Pet
            {
                Name = petDto.Name,
                Description = petDto.Description,
                ImageUrl = imageUrl,
                Rarity = petDto.Rarity,
                Type = petDto.Type,
                SecondaryType = petDto.SecondaryType,
                BaseFormId = petDto.BaseFormId,
                NextEvolutionId = petDto.NextEvolutionId,
                RequiredLevel = petDto.RequiredLevel
            };

            var currentCatalog = await _uow.Pet.GetPetCatalogAsync();
            var candidate = Clone(pet);
            candidate.Id = NextTemporaryId(currentCatalog);
            var integrity = EnsureCatalogIntegrity(currentCatalog, [.. currentCatalog.Select(Clone), candidate]);

            await _uow.Pet.CreatePetAsync(pet);
            await _uow.SaveChangesAsync();

            return ToAdminDto(pet, ImpactCodes(integrity, candidate.Id));
        }

        public async Task<List<PetDto>> CreatePetsBulkAsync(BulkCreatePetDto bulkDto)
        {
            var currentCatalog = await _uow.Pet.GetPetCatalogAsync();
            var temporaryId = NextTemporaryId(currentCatalog);
            var candidates = bulkDto.Pets.Select(dto => new Pet
            {
                Id = temporaryId--,
                Name = dto.Name,
                Description = dto.Description,
                Rarity = dto.Rarity,
                Type = dto.Type,
                SecondaryType = dto.SecondaryType,
                BaseFormId = dto.BaseFormId,
                NextEvolutionId = dto.NextEvolutionId,
                RequiredLevel = dto.RequiredLevel,
                IsActive = true
            }).ToList();
            var integrity = EnsureCatalogIntegrity(
                currentCatalog,
                [.. currentCatalog.Select(Clone), .. candidates]);
            var createdPets = new List<(Pet Pet, int TemporaryId)>();

            for (var index = 0; index < bulkDto.Pets.Count; index++)
            {
                var dto = bulkDto.Pets[index];
                string? imageUrl = null;
                if (dto.ImageFile != null && dto.ImageFile.Length > 0)
                {
                    (imageUrl, _) = await _uploadAssetsService.UploadImageAsync(dto.ImageFile, "pets");
                }

                var pet = new Pet
                {
                    Name = dto.Name,
                    Description = dto.Description,
                    ImageUrl = imageUrl,
                    Rarity = dto.Rarity,
                    Type = dto.Type,
                    SecondaryType = dto.SecondaryType,
                    BaseFormId = dto.BaseFormId,
                    NextEvolutionId = dto.NextEvolutionId,
                    RequiredLevel = dto.RequiredLevel,
                    IsActive = true
                };

                await _uow.Pet.CreatePetAsync(pet);
                createdPets.Add((pet, candidates[index].Id));
            }

            await _uow.SaveChangesAsync();
            return createdPets
                .Select(x => (PetDto)ToAdminDto(x.Pet, ImpactCodes(integrity, x.TemporaryId)))
                .ToList();
        }

        // ============================================================================
        // READ
        // ============================================================================

        public async Task<IEnumerable<UserPetDto>> GetAllPetsAsync(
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
            var pets = await _uow.Pet.GetAllPetsAsync(
                userId,
                name,
                rarity,
                type,
                isOwned,
                vocabularySetId,
                pageNumber,
                pageSize,
                cancellationToken);

            var result = pets.Select(x => new UserPetDto
            {
                Id = x.Pet.Id,
                Name = x.Pet.Name,
                Description = x.Pet.Description ?? "",
                ImageUrl = x.Pet.ImageUrl ?? "",
                Rarity = x.Pet.Rarity.ToString(),
                Type = x.Pet.Type.ToString(),
                SecondaryType = x.Pet.SecondaryType?.ToString(),
                BaseFormId = x.Pet.BaseFormId,
                NextEvolutionId = x.Pet.NextEvolutionId,
                RequiredLevel = x.Pet.RequiredLevel,
                Order = x.Pet.Order,
                IsOwned = x.IsOwned
            });

            return result;
        }

        public async Task<UserPetDetailDto?> GetPetDetailAsync(int userId, int petId)
        {
            var pet = await _uow.Pet.GetPetByIdAsync(petId);
            if (pet == null) return null;

            var owned = await _uow.UserOwnedPet.GetUserOwnedPetByUserAndPetIdAsync(userId, petId);

            return new UserPetDetailDto
            {
                Id = pet.Id,
                Name = pet.Name,
                Description = pet.Description ?? "No description available",
                ImageUrl = pet.ImageUrl ?? "",
                Rarity = pet.Rarity.ToString(),
                Type = pet.Type.ToString(),
                SecondaryType = pet.SecondaryType?.ToString(),
                Level = owned?.Level,
                Experience = owned?.Experience,
                IsFavorite = owned?.IsFavorite,
                AcquiredAt = owned?.AcquiredAt
            };
        }

        public async Task<PetDto?> GetPetByIdAsync(int id)
        {
            var pet = await _uow.Pet.GetPetByIdAsync(id);
            if (pet == null) return null;

            return ToAdminDto(pet);
        }

        // ============================================================================
        // UPDATE
        // ============================================================================

        public async Task<AdminPetDto> UpdatePetAsync(int id, UpdatePetDto dto, string? imageUrl)
        {
            var pet = await _uow.Pet.GetPetByIdAsync(id);
            if (pet == null)
                throw new KeyNotFoundException($"Pet with ID {id} not found.");

            var currentCatalog = await _uow.Pet.GetPetCatalogAsync();
            var candidateCatalog = currentCatalog.Select(Clone).ToList();
            var candidate = candidateCatalog.SingleOrDefault(p => p.Id == id)
                ?? throw new KeyNotFoundException($"Pet with ID {id} not found in the catalog.");
            Apply(candidate, dto, imageUrl ?? candidate.ImageUrl);
            var integrity = EnsureCatalogIntegrity(currentCatalog, candidateCatalog);

            Apply(pet, dto, imageUrl ?? pet.ImageUrl);

            await _uow.Pet.UpdatePetAsync(pet);
            await _uow.SaveChangesAsync();

            return ToAdminDto(pet, ImpactCodes(integrity, id));
        }

        public async Task<List<PetDto>> UpdatePetsBulkAsync(List<UpdatePetDto> pets)
        {
            var duplicateIds = pets.GroupBy(p => p.Id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (duplicateIds.Count > 0)
                throw new PetCatalogConflictException(["DUPLICATE_UPDATE_ID"]);

            var currentCatalog = await _uow.Pet.GetPetCatalogAsync();
            var currentIds = currentCatalog.Select(p => p.Id).ToHashSet();
            if (pets.Any(dto => !currentIds.Contains(dto.Id)))
                throw new PetCatalogConflictException(["MISSING_CATALOG_ENTRY"]);

            var candidateCatalog = currentCatalog.Select(Clone).ToList();
            var candidates = candidateCatalog.ToDictionary(p => p.Id);
            foreach (var dto in pets)
                Apply(candidates[dto.Id], dto, candidates[dto.Id].ImageUrl);
            var integrity = EnsureCatalogIntegrity(currentCatalog, candidateCatalog);
            var updatedList = new List<PetDto>();

            foreach (var dto in pets)
            {
                var pet = await _uow.Pet.GetPetByIdAsync(dto.Id);
                if (pet == null)
                    throw new PetCatalogConflictException(["CATALOG_CHANGED_DURING_UPDATE"]);

                if (dto.ImageFile != null && dto.ImageFile.Length > 0)
                {
                    (var url, _) = await _uploadAssetsService.UploadImageAsync(dto.ImageFile, "pets");
                    pet.ImageUrl = url;
                }

                Apply(pet, dto, pet.ImageUrl);

                await _uow.Pet.UpdatePetAsync(pet);
                updatedList.Add(ToAdminDto(pet, ImpactCodes(integrity, pet.Id)));
            }

            await _uow.SaveChangesAsync();
            return updatedList;
        }

        // ============================================================================
        // DELETE
        // ============================================================================

        public async Task<bool> DeletePetAsync(int id)
        {
            await _uow.Pet.DeletePetAsync(id);
            await _uow.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeletePetsBulkAsync(List<int> petIds)
        {
            foreach (var id in petIds)
            {
                await _uow.Pet.DeletePetAsync(id);
            }

            await _uow.SaveChangesAsync();
            return true;
        }

        private static PetCatalogIntegrityResult EnsureCatalogIntegrity(
            IReadOnlyCollection<Pet> currentCatalog,
            IReadOnlyCollection<Pet> proposedCatalog)
        {
            var result = PetCatalogIntegrityPolicy.Evaluate(currentCatalog, proposedCatalog);
            if (!result.IsValid)
                throw new PetCatalogConflictException(result.Issues.Select(i => i.Code));
            return result;
        }

        private static IReadOnlyList<string> ImpactCodes(PetCatalogIntegrityResult result, int petId) =>
            result.Impacts.Where(i => i.PetId == petId).Select(i => i.Code).ToList();

        private static int NextTemporaryId(IReadOnlyCollection<Pet> catalog) =>
            Math.Min(-1, catalog.Select(p => p.Id).DefaultIfEmpty(0).Min() - 1);

        private static Pet Clone(Pet pet) => new()
        {
            Id = pet.Id,
            Name = pet.Name,
            Description = pet.Description,
            ImageUrl = pet.ImageUrl,
            Rarity = pet.Rarity,
            Type = pet.Type,
            SecondaryType = pet.SecondaryType,
            Order = pet.Order,
            BaseFormId = pet.BaseFormId,
            NextEvolutionId = pet.NextEvolutionId,
            RequiredLevel = pet.RequiredLevel,
            CreatedAt = pet.CreatedAt,
            IsActive = pet.IsActive
        };

        private static void Apply(Pet pet, UpdatePetDto dto, string? imageUrl)
        {
            pet.Name = dto.Name;
            pet.Description = dto.Description;
            pet.ImageUrl = imageUrl;
            pet.Rarity = dto.Rarity;
            pet.Type = dto.Type;
            pet.SecondaryType = dto.SecondaryType;
            pet.BaseFormId = dto.BaseFormId;
            pet.NextEvolutionId = dto.NextEvolutionId;
            pet.RequiredLevel = dto.RequiredLevel;
            pet.IsActive = dto.IsActive;
        }

        private static AdminPetDto ToAdminDto(Pet pet, IReadOnlyList<string>? impacts = null) => new()
        {
            Id = pet.Id,
            Name = pet.Name,
            Description = pet.Description ?? string.Empty,
            ImageUrl = pet.ImageUrl ?? string.Empty,
            Rarity = pet.Rarity.ToString(),
            Type = pet.Type.ToString(),
            SecondaryType = pet.SecondaryType?.ToString(),
            BaseFormId = pet.BaseFormId,
            NextEvolutionId = pet.NextEvolutionId,
            RequiredLevel = pet.RequiredLevel,
            Order = pet.Order,
            CreatedAt = pet.CreatedAt,
            IsActive = pet.IsActive,
            CatalogPolicyVersion = PetCatalogIntegrityPolicy.Version,
            CatalogImpacts = impacts ?? []
        };


    }
}
