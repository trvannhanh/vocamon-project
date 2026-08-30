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
        public const string DefaultPetImageUrl = "/assets/pet-default.svg";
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

        public async Task<PetDto> CreatePetAsync(CreatePetDto petDto)
        {
            _logger.LogInformation("Creating pet: {Name}", petDto.Name);

            if (string.IsNullOrWhiteSpace(petDto.Name))
                throw new ArgumentException("Name is required.", nameof(petDto.Name));

            var pet = new Pet
            {
                Name = petDto.Name,
                Description = petDto.Description,
                ImageUrl = DefaultPetImageUrl,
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
            ValidateImageRights(petDto.ImageFile, petDto.ImageLicense, petDto.ImageAttribution, petDto.ImageRightsCleared);

            ManagedImageUploadResult? uploaded = null;
            try
            {
                if (petDto.ImageFile is { Length: > 0 })
                    uploaded = await _uploadAssetsService.UploadManagedImageAsync(petDto.ImageFile, "pets");
                ApplyInitialImage(pet, uploaded, petDto.ImageLicense, petDto.ImageAttribution);
                await _uow.Pet.CreatePetAsync(pet);
                await _uow.Pet.AddPetImageAsync(CreateImageRecord(pet, uploaded));
                await _uow.SaveChangesAsync();
            }
            catch
            {
                await CleanupUploadAsync(uploaded);
                throw;
            }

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
            foreach (var dto in bulkDto.Pets)
                ValidateImageRights(dto.ImageFile, dto.ImageLicense, dto.ImageAttribution, dto.ImageRightsCleared);

            var createdPets = new List<(Pet Pet, int TemporaryId)>();
            var uploads = new List<ManagedImageUploadResult?>();
            try
            {
                for (var index = 0; index < bulkDto.Pets.Count; index++)
                {
                    var dto = bulkDto.Pets[index];
                    ManagedImageUploadResult? uploaded = null;
                    if (dto.ImageFile is { Length: > 0 })
                        uploaded = await _uploadAssetsService.UploadManagedImageAsync(dto.ImageFile, "pets");
                    uploads.Add(uploaded);

                    var pet = new Pet
                    {
                        Name = dto.Name,
                        Description = dto.Description,
                        Rarity = dto.Rarity,
                        Type = dto.Type,
                        SecondaryType = dto.SecondaryType,
                        BaseFormId = dto.BaseFormId,
                        NextEvolutionId = dto.NextEvolutionId,
                        RequiredLevel = dto.RequiredLevel,
                        IsActive = true
                    };

                    ApplyInitialImage(pet, uploaded, dto.ImageLicense, dto.ImageAttribution);
                    await _uow.Pet.CreatePetAsync(pet);
                    await _uow.Pet.AddPetImageAsync(CreateImageRecord(pet, uploaded));
                    createdPets.Add((pet, candidates[index].Id));
                }

                await _uow.SaveChangesAsync();
            }
            catch
            {
                foreach (var upload in uploads)
                    await CleanupUploadAsync(upload);
                throw;
            }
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
                ImageUrl = x.Pet.ImageRightsCleared
                    ? x.Pet.ImageUrl ?? DefaultPetImageUrl
                    : DefaultPetImageUrl,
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
                UserOwnedPetId = owned?.Id,
                Name = pet.Name,
                Description = pet.Description ?? "No description available",
                ImageUrl = pet.ImageRightsCleared
                    ? pet.ImageUrl ?? DefaultPetImageUrl
                    : DefaultPetImageUrl,
                Rarity = pet.Rarity.ToString(),
                Type = pet.Type.ToString(),
                SecondaryType = pet.SecondaryType?.ToString(),
                Level = owned?.Level,
                Experience = owned?.Experience,
                IsFavorite = owned?.IsFavorite,
                IsActive = owned?.IsActive,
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

        public async Task<AdminPetDto> UpdatePetAsync(int id, UpdatePetDto dto)
        {
            var pet = await _uow.Pet.GetPetByIdAsync(id);
            if (pet == null)
                throw new KeyNotFoundException($"Pet with ID {id} not found.");

            var currentCatalog = await _uow.Pet.GetPetCatalogAsync();
            var candidateCatalog = currentCatalog.Select(Clone).ToList();
            var candidate = candidateCatalog.SingleOrDefault(p => p.Id == id)
                ?? throw new KeyNotFoundException($"Pet with ID {id} not found in the catalog.");
            Apply(candidate, dto);
            var integrity = EnsureCatalogIntegrity(currentCatalog, candidateCatalog);
            ValidateImageRights(dto.ImageFile, dto.ImageLicense, dto.ImageAttribution, dto.ImageRightsCleared);

            ManagedImageUploadResult? uploaded = null;
            try
            {
                if (dto.ImageFile is { Length: > 0 })
                    uploaded = await _uploadAssetsService.UploadManagedImageAsync(dto.ImageFile, "pets");
                Apply(pet, dto);
                if (uploaded is not null)
                    await RotateImageAsync(pet, uploaded, dto.ImageLicense!, dto.ImageAttribution!);
                await _uow.Pet.UpdatePetAsync(pet);
                await _uow.SaveChangesAsync();
            }
            catch
            {
                await CleanupUploadAsync(uploaded);
                throw;
            }

            var impacts = ImpactCodes(integrity, id).ToList();
            if (uploaded is not null && !impacts.Contains("CATALOG_PRESENTATION_CHANGED"))
                impacts.Add("CATALOG_PRESENTATION_CHANGED");
            return ToAdminDto(pet, impacts);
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
                Apply(candidates[dto.Id], dto);
            var integrity = EnsureCatalogIntegrity(currentCatalog, candidateCatalog);
            foreach (var dto in pets)
                ValidateImageRights(dto.ImageFile, dto.ImageLicense, dto.ImageAttribution, dto.ImageRightsCleared);
            var updatedList = new List<PetDto>();
            var uploads = new Dictionary<int, ManagedImageUploadResult>();
            try
            {
                foreach (var dto in pets.Where(x => x.ImageFile is { Length: > 0 }))
                    uploads[dto.Id] = await _uploadAssetsService.UploadManagedImageAsync(dto.ImageFile!, "pets");

                foreach (var dto in pets)
                {
                    var pet = await _uow.Pet.GetPetByIdAsync(dto.Id);
                    if (pet == null)
                        throw new PetCatalogConflictException(["CATALOG_CHANGED_DURING_UPDATE"]);

                    Apply(pet, dto);
                    if (uploads.TryGetValue(dto.Id, out var uploaded))
                        await RotateImageAsync(pet, uploaded, dto.ImageLicense!, dto.ImageAttribution!);

                    await _uow.Pet.UpdatePetAsync(pet);
                    var impacts = ImpactCodes(integrity, pet.Id).ToList();
                    if (uploads.ContainsKey(pet.Id) && !impacts.Contains("CATALOG_PRESENTATION_CHANGED"))
                        impacts.Add("CATALOG_PRESENTATION_CHANGED");
                    updatedList.Add(ToAdminDto(pet, impacts));
                }

                await _uow.SaveChangesAsync();
            }
            catch
            {
                foreach (var upload in uploads.Values)
                    await CleanupUploadAsync(upload);
                throw;
            }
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
            IsActive = pet.IsActive,
            ImageAssetVersion = pet.ImageAssetVersion,
            ImagePublicId = pet.ImagePublicId,
            ImageSource = pet.ImageSource,
            ImageLicense = pet.ImageLicense,
            ImageAttribution = pet.ImageAttribution,
            ImageRightsCleared = pet.ImageRightsCleared,
            ImageUpdatedAtUtc = pet.ImageUpdatedAtUtc
        };

        private static void Apply(Pet pet, UpdatePetDto dto)
        {
            pet.Name = dto.Name;
            pet.Description = dto.Description;
            pet.Rarity = dto.Rarity;
            pet.Type = dto.Type;
            pet.SecondaryType = dto.SecondaryType;
            pet.BaseFormId = dto.BaseFormId;
            pet.NextEvolutionId = dto.NextEvolutionId;
            pet.RequiredLevel = dto.RequiredLevel;
            pet.IsActive = dto.IsActive;
        }

        private static void ValidateImageRights(
            Microsoft.AspNetCore.Http.IFormFile? file,
            string? license,
            string? attribution,
            bool rightsCleared)
        {
            if (file is not { Length: > 0 })
                return;

            if (!rightsCleared || string.IsNullOrWhiteSpace(license) ||
                string.IsNullOrWhiteSpace(attribution) || license.Length > 100 || attribution.Length > 300)
                throw new PetImageException(
                    ErrorCodes.PetImageRightsRequired,
                    "A license, attribution, and explicit rights confirmation are required for a pet image.");
        }

        private static void ApplyInitialImage(
            Pet pet,
            ManagedImageUploadResult? uploaded,
            string? license,
            string? attribution)
        {
            pet.ImageAssetVersion = 1;
            pet.ImageUpdatedAtUtc = DateTime.UtcNow;
            if (uploaded is null)
            {
                pet.ImageUrl = DefaultPetImageUrl;
                pet.ImageSource = "SYSTEM_DEFAULT";
                pet.ImageLicense = "WORDSOUL_INTERNAL";
                pet.ImageAttribution = "WordSoul";
                pet.ImageRightsCleared = true;
                return;
            }

            pet.ImageUrl = uploaded.Url;
            pet.ImagePublicId = uploaded.PublicId;
            pet.ImageSource = "ADMIN_UPLOAD";
            pet.ImageLicense = license!.Trim();
            pet.ImageAttribution = attribution!.Trim();
            pet.ImageRightsCleared = true;
        }

        private async Task RotateImageAsync(
            Pet pet,
            ManagedImageUploadResult uploaded,
            string license,
            string attribution)
        {
            var now = DateTime.UtcNow;
            var current = await _uow.Pet.GetCurrentPetImageAsync(pet.Id);
            if (current is not null)
            {
                current.Status = "SUPERSEDED";
                current.SupersededAtUtc = now;
            }
            else if (!string.IsNullOrWhiteSpace(pet.ImageUrl))
            {
                var legacyVersion = Math.Max(1, pet.ImageAssetVersion);
                await _uow.Pet.AddPetImageAsync(new PetImageAsset
                {
                    PetId = pet.Id,
                    Version = legacyVersion,
                    Url = pet.ImageUrl,
                    StoragePublicId = pet.ImagePublicId,
                    Source = pet.ImageSource ?? "LEGACY_UNKNOWN",
                    License = pet.ImageLicense ?? "UNKNOWN",
                    Attribution = pet.ImageAttribution ?? "Unknown",
                    RightsCleared = pet.ImageRightsCleared,
                    Status = "SUPERSEDED",
                    CreatedAtUtc = pet.ImageUpdatedAtUtc ?? pet.CreatedAt,
                    SupersededAtUtc = now,
                    Pet = pet
                });
                pet.ImageAssetVersion = legacyVersion;
            }

            pet.ImageAssetVersion++;
            pet.ImageUrl = uploaded.Url;
            pet.ImagePublicId = uploaded.PublicId;
            pet.ImageSource = "ADMIN_UPLOAD";
            pet.ImageLicense = license.Trim();
            pet.ImageAttribution = attribution.Trim();
            pet.ImageRightsCleared = true;
            pet.ImageUpdatedAtUtc = now;
            await _uow.Pet.AddPetImageAsync(CreateImageRecord(pet, uploaded));
        }

        private static PetImageAsset CreateImageRecord(Pet pet, ManagedImageUploadResult? uploaded) => new()
        {
            PetId = pet.Id,
            Pet = pet,
            Version = pet.ImageAssetVersion,
            Url = pet.ImageUrl ?? DefaultPetImageUrl,
            StoragePublicId = pet.ImagePublicId,
            Source = pet.ImageSource ?? "SYSTEM_DEFAULT",
            License = pet.ImageLicense ?? "WORDSOUL_INTERNAL",
            Attribution = pet.ImageAttribution ?? "WordSoul",
            RightsCleared = pet.ImageRightsCleared,
            ContentType = uploaded?.ContentType,
            SizeBytes = uploaded?.SizeBytes,
            Sha256 = uploaded?.Sha256,
            Status = "ACTIVE",
            CreatedAtUtc = pet.ImageUpdatedAtUtc ?? DateTime.UtcNow
        };

        private async Task CleanupUploadAsync(ManagedImageUploadResult? uploaded)
        {
            if (uploaded is null)
                return;
            try
            {
                await _uploadAssetsService.DeleteImageAsync(uploaded.PublicId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    "Failed to compensate uncommitted pet image upload due to {ExceptionType}.",
                    ex.GetType().Name);
            }
        }

        private static AdminPetDto ToAdminDto(Pet pet, IReadOnlyList<string>? impacts = null) => new()
        {
            Id = pet.Id,
            Name = pet.Name,
            Description = pet.Description ?? string.Empty,
            ImageUrl = pet.ImageUrl ?? DefaultPetImageUrl,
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
            CatalogImpacts = impacts ?? [],
            ImageAssetVersion = pet.ImageAssetVersion,
            ImageSource = pet.ImageSource,
            ImageLicense = pet.ImageLicense,
            ImageAttribution = pet.ImageAttribution,
            ImageRightsCleared = pet.ImageRightsCleared,
            ImageUpdatedAtUtc = pet.ImageUpdatedAtUtc
        };


    }
}
