using Microsoft.Extensions.Logging;
using WordSoul.Application.DTOs.Common;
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
                Order = petDto.Order,
                BaseFormId = petDto.BaseFormId,
                NextEvolutionId = petDto.NextEvolutionId,
                RequiredLevel = petDto.RequiredLevel,
                IsActive = petDto.IsActive
            };

            var currentCatalog = await _uow.Pet.GetPetCatalogAsync();
            pet.Order ??= NextCatalogOrder(currentCatalog);
            var candidate = Clone(pet);
            candidate.Id = NextTemporaryId(currentCatalog);
            var integrity = EnsureCatalogIntegrity(currentCatalog, [.. currentCatalog.Select(Clone), candidate], [candidate.Id]);
            ValidateImageRights(petDto.ImageFile, petDto.ImageUrl, petDto.ImageLicense, petDto.ImageAttribution, petDto.ImageRightsCleared);

            ManagedImageUploadResult? uploaded = null;
            try
            {
                if (petDto.ImageFile is { Length: > 0 })
                    uploaded = await UploadPetImageAsync(petDto.ImageFile, "pets", petDto.RemoveBackground);
                ApplyInitialImage(pet, uploaded, petDto.ImageUrl, petDto.ImageSource, petDto.ImageLicense, petDto.ImageAttribution);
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
                [.. currentCatalog.Select(Clone), .. candidates],
                candidates.Select(c => c.Id).ToArray());
            foreach (var dto in bulkDto.Pets)
                ValidateImageRights(dto.ImageFile, dto.ImageLicense, dto.ImageAttribution, dto.ImageRightsCleared);

            var createdPets = new List<(Pet Pet, int TemporaryId)>();
            var uploads = new List<ManagedImageUploadResult?>();
            var nextOrder = NextCatalogOrder(currentCatalog);
            try
            {
                for (var index = 0; index < bulkDto.Pets.Count; index++)
                {
                    var dto = bulkDto.Pets[index];
                    ManagedImageUploadResult? uploaded = null;
                    if (dto.ImageFile is { Length: > 0 })
                        uploaded = await UploadPetImageAsync(dto.ImageFile, "pets", dto.RemoveBackground);
                    uploads.Add(uploaded);

                    var assignedOrder = dto.Order ?? nextOrder++;
                    if (assignedOrder >= nextOrder)
                        nextOrder = assignedOrder + 1;

                    var pet = new Pet
                    {
                        Name = dto.Name,
                        Description = dto.Description,
                        Rarity = dto.Rarity,
                        Type = dto.Type,
                        SecondaryType = dto.SecondaryType,
                        Order = assignedOrder,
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

        public async Task<BulkOperationResultDto<AdminPetDto>> CreatePetsCatalogBulkAsync(
            BulkCreatePetsRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var result = new BulkOperationResultDto<AdminPetDto>
            {
                DryRun = request.DryRun,
                TotalSubmitted = request.Pets.Count
            };

            if (request.Pets.Count == 0)
                return result;

            var currentCatalog = await _uow.Pet.GetPetCatalogAsync(cancellationToken);
            var existingByNormalizedName = currentCatalog
                .Where(p => !string.IsNullOrWhiteSpace(p.Name))
                .GroupBy(p => NormalizePetKey(p.Name), StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

            // Gán temporary negative ID và lập bảng ánh xạ TempKey / Name -> tempId
            var nextTempId = NextTemporaryId(currentCatalog);
            var batchKeyToTempId = new Dictionary<string, int>(StringComparer.Ordinal);
            var rowTempIds = new int[request.Pets.Count];

            for (var i = 0; i < request.Pets.Count; i++)
            {
                var item = request.Pets[i];
                var tempId = nextTempId--;
                rowTempIds[i] = tempId;

                var primaryKey = !string.IsNullOrWhiteSpace(item.TempKey)
                    ? NormalizePetKey(item.TempKey)
                    : NormalizePetKey(item.Name);

                if (!string.IsNullOrEmpty(primaryKey))
                    batchKeyToTempId.TryAdd(primaryKey, tempId);

                var nameKey = NormalizePetKey(item.Name);
                if (!string.IsNullOrEmpty(nameKey))
                    batchKeyToTempId.TryAdd(nameKey, tempId);
            }

            // Build synthetic candidates để chạy PetCatalogIntegrityPolicy và ImageRights validation
            var candidates = new List<Pet>(request.Pets.Count);
            var nextCatalogOrder = NextCatalogOrder(currentCatalog);
            for (var i = 0; i < request.Pets.Count; i++)
            {
                var item = request.Pets[i];
                var tempId = rowTempIds[i];

                if (string.IsNullOrWhiteSpace(item.Name))
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = i,
                        Key = item.TempKey,
                        ErrorCode = "CATALOG_NAME_REQUIRED",
                        Message = "Pet name is required."
                    });
                }
                else if (item.Name.Trim().Length > 100)
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = i,
                        Key = item.Name,
                        ErrorCode = "CATALOG_NAME_TOO_LONG",
                        Message = $"Pet name length ({item.Name.Trim().Length}) exceeds max 100 characters."
                    });
                }

                if (!string.IsNullOrWhiteSpace(item.Description) && item.Description.Trim().Length > 300)
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = i,
                        Key = item.Name,
                        ErrorCode = "CATALOG_DESCRIPTION_TOO_LONG",
                        Message = $"Pet description length ({item.Description.Trim().Length}) exceeds max 300 characters."
                    });
                }

                if (!string.IsNullOrWhiteSpace(item.ImageUrl) && item.ImageUrl.Trim().Length > 200)
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = i,
                        Key = item.Name,
                        ErrorCode = "CATALOG_IMAGE_URL_TOO_LONG",
                        Message = $"ImageUrl length ({item.ImageUrl.Trim().Length}) exceeds max 200 characters."
                    });
                }

                if (!string.IsNullOrWhiteSpace(item.AvatarUrl) && item.AvatarUrl.Trim().Length > 500)
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = i,
                        Key = item.Name,
                        ErrorCode = "CATALOG_AVATAR_URL_TOO_LONG",
                        Message = $"AvatarUrl length ({item.AvatarUrl.Trim().Length}) exceeds max 500 characters."
                    });
                }

                if (!string.IsNullOrWhiteSpace(item.IdleSpriteUrl))
                {
                    if (item.IdleSpriteUrl.Trim().Length > 500)
                    {
                        result.Errors.Add(new BulkOperationRowErrorDto
                        {
                            RowIndex = i,
                            Key = item.Name,
                            ErrorCode = "CATALOG_IDLE_URL_TOO_LONG",
                            Message = $"IdleSpriteUrl length ({item.IdleSpriteUrl.Trim().Length}) exceeds max 500 characters."
                        });
                    }
                    if (item.IdleSpriteFrameCount is < 1 or > 32)
                    {
                        result.Errors.Add(new BulkOperationRowErrorDto
                        {
                            RowIndex = i,
                            Key = item.Name,
                            ErrorCode = "CATALOG_IDLE_FRAME_COUNT_INVALID",
                            Message = "IdleSpriteFrameCount must be between 1 and 32."
                        });
                    }
                    if (item.IdleSpriteFps is < 0.5 or > 60)
                    {
                        result.Errors.Add(new BulkOperationRowErrorDto
                        {
                            RowIndex = i,
                            Key = item.Name,
                            ErrorCode = "CATALOG_IDLE_FPS_INVALID",
                            Message = "IdleSpriteFps must be between 0.5 and 60."
                        });
                    }
                }

                try
                {
                    var anyCustomUrl = !string.IsNullOrWhiteSpace(item.ImageUrl)
                        ? item.ImageUrl
                        : !string.IsNullOrWhiteSpace(item.AvatarUrl)
                            ? item.AvatarUrl
                            : item.IdleSpriteUrl;
                    ValidateImageRights(null, anyCustomUrl, item.ImageLicense, item.ImageAttribution, item.ImageRightsCleared);
                }
                catch (PetImageException ex)
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = i,
                        Key = item.Name,
                        ErrorCode = ex.Code,
                        Message = ex.Message
                    });
                }

                int? resolvedBaseId = item.BaseFormId;
                if (resolvedBaseId is null && !string.IsNullOrWhiteSpace(item.BaseFormKey))
                {
                    resolvedBaseId = ResolvePetReferenceId(item.BaseFormKey, existingByNormalizedName, batchKeyToTempId);
                    if (resolvedBaseId is null)
                    {
                        result.Errors.Add(new BulkOperationRowErrorDto
                        {
                            RowIndex = i,
                            Key = item.Name,
                            ErrorCode = "UNRESOLVED_BASE_FORM_KEY",
                            Message = $"BaseFormKey '{item.BaseFormKey}' could not be resolved to an existing or batch pet."
                        });
                    }
                }

                int? resolvedNextId = item.NextEvolutionId;
                if (resolvedNextId is null && !string.IsNullOrWhiteSpace(item.NextEvolutionKey))
                {
                    resolvedNextId = ResolvePetReferenceId(item.NextEvolutionKey, existingByNormalizedName, batchKeyToTempId);
                    if (resolvedNextId is null)
                    {
                        result.Errors.Add(new BulkOperationRowErrorDto
                        {
                            RowIndex = i,
                            Key = item.Name,
                            ErrorCode = "UNRESOLVED_NEXT_EVOLUTION_KEY",
                            Message = $"NextEvolutionKey '{item.NextEvolutionKey}' could not be resolved to an existing or batch pet."
                        });
                    }
                }

                var assignedOrder = item.Order ?? nextCatalogOrder++;
                if (assignedOrder >= nextCatalogOrder)
                    nextCatalogOrder = assignedOrder + 1;

                candidates.Add(new Pet
                {
                    Id = tempId,
                    Name = item.Name?.Trim() ?? string.Empty,
                    Description = item.Description?.Trim(),
                    Rarity = item.Rarity,
                    Type = item.Type,
                    SecondaryType = item.SecondaryType,
                    RequiredLevel = item.RequiredLevel,
                    Order = assignedOrder,
                    IsActive = item.IsActive,
                    BaseFormId = resolvedBaseId,
                    NextEvolutionId = resolvedNextId
                });
            }

            var integrity = PetCatalogIntegrityPolicy.EvaluateMutation(
                currentCatalog,
                [.. currentCatalog.Select(Clone), .. candidates],
                rowTempIds);

            if (!integrity.IsValid)
            {
                var tempIdToRow = rowTempIds
                    .Select((id, idx) => (id, idx))
                    .ToDictionary(x => x.id, x => x.idx);

                foreach (var issue in integrity.Issues)
                {
                    var rowIdx = tempIdToRow.TryGetValue(issue.PetId, out var rIdx) ? rIdx : -1;
                    // Tránh sinh thêm lỗi DB# với rowIndex = -1 khi bản ghi trong batch đã báo lỗi trùng tên.
                    if (rowIdx < 0 &&
                        issue.Code == "DUPLICATE_CATALOG_NAME" &&
                        integrity.Issues.Any(other =>
                            other.Code == "DUPLICATE_CATALOG_NAME" &&
                            tempIdToRow.ContainsKey(other.PetId)))
                    {
                        continue;
                    }

                    if (rowIdx >= 0 && result.Errors.Any(e => e.RowIndex == rowIdx && e.ErrorCode == issue.Code))
                        continue;

                    var key = rowIdx >= 0 ? request.Pets[rowIdx].Name : $"DB#{issue.PetId}";
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = rowIdx,
                        Key = key,
                        ErrorCode = issue.Code,
                        Message = $"{issue.Code} on field '{issue.Field}'."
                    });
                }
            }

            result.FailedCount = result.Errors
                .Select(e => e.RowIndex >= 0 ? $"row:{e.RowIndex}" : $"global:{e.Key ?? e.ErrorCode}")
                .Distinct(StringComparer.Ordinal)
                .Count();
            if (request.DryRun || result.Errors.Count > 0)
            {
                if (request.DryRun && result.Errors.Count == 0)
                {
                    result.CreatedItems = candidates.Select((c, idx) =>
                    {
                        var item = request.Pets[idx];
                        ApplyInitialImage(c, null,
                            item.ImageUrl,
                            item.ImageSource,
                            item.ImageLicense,
                            item.ImageAttribution);
                        var previewAssets = BuildBulkSlotAssets(c, item);
                        return ToAdminDto(c, activeAssets: previewAssets);
                    }).ToList();
                    result.SucceededCount = result.CreatedItems.Count;
                }
                return result;
            }

            await using var transaction = _uow.HasActiveTransaction
                ? null
                : await _uow.BeginTransactionAsync(cancellationToken);

            // Pass 1: Insert toàn bộ Pet mới (chưa gắn FK tiến hóa trỏ tới tempId âm)
            var persistedEntities = new List<Pet>(candidates.Count);
            var persistedAssets = new List<List<PetImageAsset>>(candidates.Count);
            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                var item = request.Pets[i];
                var entity = new Pet
                {
                    Name = candidate.Name,
                    Description = candidate.Description,
                    Rarity = candidate.Rarity,
                    Type = candidate.Type,
                    SecondaryType = candidate.SecondaryType,
                    RequiredLevel = candidate.RequiredLevel,
                    Order = candidate.Order,
                    IsActive = candidate.IsActive,
                    BaseFormId = candidate.BaseFormId is > 0 ? candidate.BaseFormId : null,
                    NextEvolutionId = candidate.NextEvolutionId is > 0 ? candidate.NextEvolutionId : null
                };
                ApplyInitialImage(entity, null, item.ImageUrl, item.ImageSource, item.ImageLicense, item.ImageAttribution);
                await _uow.Pet.CreatePetAsync(entity, cancellationToken);
                var slotAssets = BuildBulkSlotAssets(entity, item);
                foreach (var asset in slotAssets)
                    await _uow.Pet.AddPetImageAsync(asset, cancellationToken);
                persistedEntities.Add(entity);
                persistedAssets.Add(slotAssets);
            }

            await _uow.SaveChangesAsync(cancellationToken);

            // Pass 2: Ánh xạ tempId âm -> Pet.Id thực vừa sinh từ DB
            var tempToRealId = new Dictionary<int, int>();
            for (var i = 0; i < candidates.Count; i++)
                tempToRealId[candidates[i].Id] = persistedEntities[i].Id;

            bool needsEvolutionUpdate = false;
            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                var entity = persistedEntities[i];

                if (candidate.BaseFormId is < 0 && tempToRealId.TryGetValue(candidate.BaseFormId.Value, out var realBaseId))
                {
                    entity.BaseFormId = realBaseId;
                    needsEvolutionUpdate = true;
                }
                if (candidate.NextEvolutionId is < 0 && tempToRealId.TryGetValue(candidate.NextEvolutionId.Value, out var realNextId))
                {
                    entity.NextEvolutionId = realNextId;
                    needsEvolutionUpdate = true;
                }
            }

            if (needsEvolutionUpdate)
                await _uow.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
                await transaction.CommitAsync(cancellationToken);

            result.CreatedItems = persistedEntities
                .Select((p, idx) => ToAdminDto(p, activeAssets: persistedAssets[idx]))
                .ToList();
            result.SucceededCount = result.CreatedItems.Count;
            return result;
        }

        private static List<PetImageAsset> BuildBulkSlotAssets(Pet entity, BulkPetCatalogItemDto item)
        {
            var assets = new List<PetImageAsset> { CreateImageRecord(entity, null) };
            var now = entity.ImageUpdatedAtUtc ?? DateTime.UtcNow;
            var source = string.IsNullOrWhiteSpace(item.ImageSource) ? "ADMIN_URL" : item.ImageSource.Trim();
            var license = string.IsNullOrWhiteSpace(item.ImageLicense) ? "WORDSOUL_INTERNAL" : item.ImageLicense.Trim();
            var attribution = string.IsNullOrWhiteSpace(item.ImageAttribution) ? "WordSoul" : item.ImageAttribution.Trim();

            if (!string.IsNullOrWhiteSpace(item.AvatarUrl))
            {
                assets.Add(new PetImageAsset
                {
                    PetId = entity.Id,
                    Pet = entity,
                    Slot = PetImageSlot.Avatar,
                    Version = 1,
                    Url = item.AvatarUrl.Trim(),
                    Source = source,
                    License = license,
                    Attribution = attribution,
                    RightsCleared = item.ImageRightsCleared,
                    ContentType = "image/png",
                    Status = "ACTIVE",
                    CreatedAtUtc = now
                });
            }

            if (!string.IsNullOrWhiteSpace(item.IdleSpriteUrl))
            {
                assets.Add(new PetImageAsset
                {
                    PetId = entity.Id,
                    Pet = entity,
                    Slot = PetImageSlot.IdleSprite,
                    Version = 1,
                    Url = item.IdleSpriteUrl.Trim(),
                    Source = source,
                    License = license,
                    Attribution = attribution,
                    RightsCleared = item.ImageRightsCleared,
                    ContentType = "image/png",
                    FrameCount = item.IdleSpriteFrameCount ?? 1,
                    FrameWidth = item.IdleSpriteFrameWidth,
                    FrameHeight = item.IdleSpriteFrameHeight,
                    Fps = item.IdleSpriteFps ?? 6,
                    Status = "ACTIVE",
                    CreatedAtUtc = now
                });
            }

            return assets;
        }

        private static int? ResolvePetReferenceId(
            string key,
            IReadOnlyDictionary<string, Pet> existingByName,
            IReadOnlyDictionary<string, int> batchKeyToTempId)
        {
            var normalized = NormalizePetKey(key);
            if (batchKeyToTempId.TryGetValue(normalized, out var tempId))
                return tempId;
            if (existingByName.TryGetValue(normalized, out var existing))
                return existing.Id;
            return null;
        }

        private static string NormalizePetKey(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            return string.Join(' ', value.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                .ToLowerInvariant();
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

            var petRows = pets.ToList();
            var activeAssetsByPet = await LoadActiveVisualAssetsByPetIdsAsync(
                petRows.Select(x => x.Pet.Id),
                cancellationToken);

            var result = petRows.Select(x =>
            {
                var visualAssets = BuildVisualAssetMap(x.Pet, activeAssetsByPet.GetValueOrDefault(x.Pet.Id), publicOnly: true);
                return new UserPetDto
                {
                    Id = x.Pet.Id,
                    Name = x.Pet.Name,
                    Description = x.Pet.Description ?? "",
                    ImageUrl = x.Pet.ImageRightsCleared
                        ? x.Pet.ImageUrl ?? DefaultPetImageUrl
                        : DefaultPetImageUrl,
                    AvatarUrl = visualAssets.TryGetValue(nameof(PetImageSlot.Avatar), out var avatar) ? avatar.Url : null,
                    VisualAssets = visualAssets,
                    Rarity = x.Pet.Rarity.ToString(),
                    Type = x.Pet.Type.ToString(),
                    SecondaryType = x.Pet.SecondaryType?.ToString(),
                    BaseFormId = x.Pet.BaseFormId,
                    NextEvolutionId = x.Pet.NextEvolutionId,
                    RequiredLevel = x.Pet.RequiredLevel,
                    Order = x.Pet.Order,
                    IsOwned = x.IsOwned
                };
            });

            return result;
        }

        public async Task<UserPetDetailDto?> GetPetDetailAsync(int userId, int petId)
        {
            var pet = await _uow.Pet.GetPetByIdAsync(petId);
            if (pet == null) return null;

            var owned = await _uow.UserOwnedPet.GetUserOwnedPetByUserAndPetIdAsync(userId, petId);
            var activeAssets = (await _uow.Pet.GetActivePetImagesAsync(petId)) ?? [];
            var visualAssets = BuildVisualAssetMap(pet, activeAssets, publicOnly: true);

            return new UserPetDetailDto
            {
                Id = pet.Id,
                UserOwnedPetId = owned?.Id,
                Name = pet.Name,
                Description = pet.Description ?? "No description available",
                ImageUrl = pet.ImageRightsCleared
                    ? pet.ImageUrl ?? DefaultPetImageUrl
                    : DefaultPetImageUrl,
                AvatarUrl = visualAssets.TryGetValue(nameof(PetImageSlot.Avatar), out var avatar) ? avatar.Url : null,
                VisualAssets = visualAssets,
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

        public async Task<IReadOnlyList<AdminPetDto>> AdminGetAllPetsAsync(
            string? name = null,
            PetRarity? rarity = null,
            PetType? type = null,
            bool? isActive = null,
            int pageNumber = 1,
            int pageSize = 200,
            string? sortBy = null,
            CancellationToken cancellationToken = default)
        {
            var catalog = await _uow.Pet.GetPetCatalogAsync(cancellationToken);
            IEnumerable<Pet> query = catalog;

            if (!string.IsNullOrWhiteSpace(name))
            {
                var term = name.Trim();
                query = query.Where(p => p.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            if (rarity.HasValue)
                query = query.Where(p => p.Rarity == rarity.Value);

            if (type.HasValue)
                query = query.Where(p => p.Type == type.Value || p.SecondaryType == type.Value);

            if (isActive.HasValue)
                query = query.Where(p => p.IsActive == isActive.Value);

            IOrderedEnumerable<Pet> ordered = (sortBy ?? string.Empty).Trim().ToLowerInvariant() switch
            {
                "order_desc" => query
                    .OrderBy(p => p.Order == null)
                    .ThenByDescending(p => p.Order ?? int.MinValue)
                    .ThenByDescending(p => p.Id),
                "name_asc" => query
                    .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(p => p.Order ?? int.MaxValue)
                    .ThenBy(p => p.Id),
                "id_desc" => query
                    .OrderByDescending(p => p.Id),
                _ => query
                    .OrderBy(p => p.Order ?? int.MaxValue)
                    .ThenBy(p => p.Id)
            };

            var pageItems = ordered
                .Skip((Math.Max(1, pageNumber) - 1) * Math.Max(1, pageSize))
                .Take(Math.Max(1, pageSize))
                .ToList();

            var activeAssetsByPet = await LoadActiveVisualAssetsByPetIdsAsync(
                pageItems.Select(p => p.Id),
                cancellationToken);

            return pageItems
                .Select(p => ToAdminDto(p, activeAssets: activeAssetsByPet.GetValueOrDefault(p.Id)))
                .ToList();
        }

        public async Task<PetDto?> GetPetByIdAsync(int id)
        {
            var pet = await _uow.Pet.GetPetByIdAsync(id);
            if (pet == null) return null;

            var activeAssets = (await _uow.Pet.GetActivePetImagesAsync(id)) ?? [];
            return ToAdminDto(pet, activeAssets: activeAssets);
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
            var integrity = EnsureCatalogIntegrity(currentCatalog, candidateCatalog, [id]);
            ValidateImageRights(dto.ImageFile, dto.ImageLicense, dto.ImageAttribution, dto.ImageRightsCleared);

            ManagedImageUploadResult? uploaded = null;
            try
            {
                if (dto.ImageFile is { Length: > 0 })
                    uploaded = await UploadPetImageAsync(dto.ImageFile, "pets", dto.RemoveBackground);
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
            var integrity = EnsureCatalogIntegrity(currentCatalog, candidateCatalog, pets.Select(p => p.Id).ToArray());
            foreach (var dto in pets)
                ValidateImageRights(dto.ImageFile, dto.ImageLicense, dto.ImageAttribution, dto.ImageRightsCleared);
            var updatedList = new List<PetDto>();
            var uploads = new Dictionary<int, ManagedImageUploadResult>();
            try
            {
                foreach (var dto in pets.Where(x => x.ImageFile is { Length: > 0 }))
                    uploads[dto.Id] = await UploadPetImageAsync(dto.ImageFile!, "pets", dto.RemoveBackground);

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

        public async Task<UpdatePetCatalogOrdersResultDto> UpdatePetCatalogOrdersAsync(
            UpdatePetCatalogOrdersRequestDto request,
            CancellationToken cancellationToken = default)
        {
            if (request is null || request.Items.Count == 0)
                throw new ArgumentException("At least one pet order item is required.", nameof(request));

            var duplicatePetIds = request.Items
                .GroupBy(i => i.PetId)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();
            if (duplicatePetIds.Count > 0)
                throw new ArgumentException($"Duplicate PetId(s) in order update: {string.Join(", ", duplicatePetIds)}.", nameof(request));

            foreach (var item in request.Items)
            {
                if (item.PetId <= 0)
                    throw new ArgumentException("PetId must be positive.", nameof(request));
                if (item.Order is <= 0)
                    throw new ArgumentException($"Order for Pet #{item.PetId} must be greater than 0 or null.", nameof(request));
            }

            var updatedItems = new List<PetCatalogOrderItemDto>(request.Items.Count);
            foreach (var item in request.Items)
            {
                var pet = await _uow.Pet.GetPetByIdAsync(item.PetId, cancellationToken);
                if (pet is null)
                    throw new KeyNotFoundException($"Pet with ID {item.PetId} not found.");

                pet.Order = item.Order;
                await _uow.Pet.UpdatePetAsync(pet, cancellationToken);
                updatedItems.Add(new PetCatalogOrderItemDto
                {
                    PetId = pet.Id,
                    Order = pet.Order
                });
            }

            await _uow.SaveChangesAsync(cancellationToken);
            return new UpdatePetCatalogOrdersResultDto
            {
                UpdatedCount = updatedItems.Count,
                UpdatedItems = updatedItems
            };
        }

        // ============================================================================
        // VISUAL ASSET SLOTS (Base, Avatar, IdleSprite)
        // ============================================================================

        public async Task<IReadOnlyDictionary<string, PetImageSlotAssetDto>> GetPetVisualAssetsAsync(
            int petId,
            CancellationToken cancellationToken = default)
        {
            var pet = await _uow.Pet.GetPetByIdAsync(petId, cancellationToken);
            if (pet == null)
                throw new KeyNotFoundException($"Pet with ID {petId} not found.");

            var activeAssets = (await _uow.Pet.GetActivePetImagesAsync(petId, cancellationToken)) ?? [];
            return BuildVisualAssetMap(pet, activeAssets, publicOnly: false);
        }

        public async Task<PetImageSlotAssetDto> UpsertPetImageSlotAsync(
            int petId,
            PetImageSlot slot,
            UpsertPetImageSlotDto dto,
            CancellationToken cancellationToken = default)
        {
            var pet = await _uow.Pet.GetPetByIdAsync(petId, cancellationToken);
            if (pet == null)
                throw new KeyNotFoundException($"Pet with ID {petId} not found.");

            var hasFile = dto.ImageFile is { Length: > 0 };
            var hasUrl = !string.IsNullOrWhiteSpace(dto.ImageUrl);
            if (!hasFile && !hasUrl)
                throw new ArgumentException("Either ImageFile or ImageUrl must be provided.");

            ValidateImageRights(dto.ImageFile, dto.ImageUrl, dto.ImageLicense, dto.ImageAttribution, dto.ImageRightsCleared);

            if (slot == PetImageSlot.IdleSprite)
            {
                if (dto.FrameCount is < 1 or > 32)
                    throw new ArgumentException("FrameCount must be between 1 and 32.");
                if (dto.Fps is < 0.5 or > 60)
                    throw new ArgumentException("Fps must be between 0.5 and 60.");
            }

            ManagedImageUploadResult? uploaded = null;
            var folder = slot switch
            {
                PetImageSlot.Avatar => "pets/avatars",
                PetImageSlot.IdleSprite => "pets/sprites",
                _ => "pets"
            };

            try
            {
                if (hasFile)
                    uploaded = await UploadPetImageAsync(dto.ImageFile!, folder, dto.RemoveBackground, cancellationToken);

                var now = DateTime.UtcNow;
                var current = await _uow.Pet.GetCurrentPetImageBySlotAsync(petId, slot, cancellationToken);
                var maxVersion = await _uow.Pet.GetMaxPetImageVersionAsync(petId, slot, cancellationToken);

                if (current is not null)
                {
                    current.Status = "SUPERSEDED";
                    current.SupersededAtUtc = now;
                    maxVersion = Math.Max(maxVersion, current.Version);
                }
                else if (slot == PetImageSlot.Base && !string.IsNullOrWhiteSpace(pet.ImageUrl))
                {
                    var legacyVersion = Math.Max(1, Math.Max(pet.ImageAssetVersion, maxVersion));
                    await _uow.Pet.AddPetImageAsync(new PetImageAsset
                    {
                        PetId = pet.Id,
                        Slot = PetImageSlot.Base,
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
                    }, cancellationToken);
                    maxVersion = legacyVersion;
                }

                var nextVersion = maxVersion + 1;
                var url = uploaded?.Url ?? dto.ImageUrl!.Trim();
                var source = uploaded is not null
                    ? "ADMIN_UPLOAD"
                    : string.IsNullOrWhiteSpace(dto.ImageSource) ? "ADMIN_URL" : dto.ImageSource.Trim();
                var license = string.IsNullOrWhiteSpace(dto.ImageLicense) ? "WORDSOUL_INTERNAL" : dto.ImageLicense.Trim();
                var attribution = string.IsNullOrWhiteSpace(dto.ImageAttribution) ? "WordSoul" : dto.ImageAttribution.Trim();

                var newAsset = new PetImageAsset
                {
                    PetId = pet.Id,
                    Slot = slot,
                    Version = nextVersion,
                    Url = url,
                    StoragePublicId = uploaded?.PublicId,
                    Source = source,
                    License = license,
                    Attribution = attribution,
                    RightsCleared = dto.ImageRightsCleared || string.Equals(url, DefaultPetImageUrl, StringComparison.OrdinalIgnoreCase),
                    ContentType = uploaded?.ContentType,
                    SizeBytes = uploaded?.SizeBytes,
                    Sha256 = uploaded?.Sha256,
                    FrameCount = slot == PetImageSlot.IdleSprite ? dto.FrameCount : null,
                    FrameWidth = slot == PetImageSlot.IdleSprite ? dto.FrameWidth : null,
                    FrameHeight = slot == PetImageSlot.IdleSprite ? dto.FrameHeight : null,
                    Fps = slot == PetImageSlot.IdleSprite ? dto.Fps : null,
                    Status = "ACTIVE",
                    CreatedAtUtc = now,
                    Pet = pet
                };

                await _uow.Pet.AddPetImageAsync(newAsset, cancellationToken);

                if (slot == PetImageSlot.Base)
                {
                    pet.ImageAssetVersion = nextVersion;
                    pet.ImageUrl = newAsset.Url;
                    pet.ImagePublicId = newAsset.StoragePublicId;
                    pet.ImageSource = newAsset.Source;
                    pet.ImageLicense = newAsset.License;
                    pet.ImageAttribution = newAsset.Attribution;
                    pet.ImageRightsCleared = newAsset.RightsCleared;
                    pet.ImageUpdatedAtUtc = now;
                    await _uow.Pet.UpdatePetAsync(pet, cancellationToken);
                }

                await _uow.SaveChangesAsync(cancellationToken);
                return ToSlotDto(newAsset);
            }
            catch
            {
                await CleanupUploadAsync(uploaded);
                throw;
            }
        }

        public async Task<bool> DeletePetImageSlotAsync(
            int petId,
            PetImageSlot slot,
            CancellationToken cancellationToken = default)
        {
            if (slot == PetImageSlot.Base)
                throw new ArgumentException("The Base visual slot cannot be deleted; upload a replacement instead.");

            var pet = await _uow.Pet.GetPetByIdAsync(petId, cancellationToken);
            if (pet == null)
                throw new KeyNotFoundException($"Pet with ID {petId} not found.");

            var current = await _uow.Pet.GetCurrentPetImageBySlotAsync(petId, slot, cancellationToken);
            if (current is null)
                return false;

            current.Status = "SUPERSEDED";
            current.SupersededAtUtc = DateTime.UtcNow;
            await _uow.SaveChangesAsync(cancellationToken);
            return true;
        }

        private async Task<Dictionary<int, List<PetImageAsset>>> LoadActiveVisualAssetsByPetIdsAsync(
            IEnumerable<int> petIds,
            CancellationToken cancellationToken)
        {
            var list = (await _uow.Pet.GetActivePetImagesByPetIdsAsync(petIds, cancellationToken)) ?? [];
            return list
                .GroupBy(a => a.PetId)
                .ToDictionary(g => g.Key, g => g.ToList());
        }

        private static Dictionary<string, PetImageSlotAssetDto> BuildVisualAssetMap(
            Pet pet,
            IReadOnlyList<PetImageAsset>? activeAssets,
            bool publicOnly)
        {
            var map = new Dictionary<string, PetImageSlotAssetDto>(StringComparer.Ordinal);
            if (activeAssets is not null)
            {
                foreach (var asset in activeAssets)
                {
                    if (publicOnly && !asset.RightsCleared)
                        continue;
                    map[asset.Slot.ToString()] = ToSlotDto(asset);
                }
            }

            if (!map.ContainsKey(nameof(PetImageSlot.Base)))
            {
                var baseUrl = (!publicOnly || pet.ImageRightsCleared)
                    ? pet.ImageUrl ?? DefaultPetImageUrl
                    : DefaultPetImageUrl;
                map[nameof(PetImageSlot.Base)] = new PetImageSlotAssetDto
                {
                    Slot = nameof(PetImageSlot.Base),
                    Url = baseUrl,
                    Version = Math.Max(1, pet.ImageAssetVersion),
                    Source = pet.ImageSource,
                    License = pet.ImageLicense,
                    Attribution = pet.ImageAttribution,
                    RightsCleared = pet.ImageRightsCleared,
                    UpdatedAtUtc = pet.ImageUpdatedAtUtc ?? pet.CreatedAt
                };
            }

            return map;
        }

        private static PetImageSlotAssetDto ToSlotDto(PetImageAsset asset) => new()
        {
            Slot = asset.Slot.ToString(),
            Url = asset.Url,
            Version = asset.Version,
            ContentType = asset.ContentType,
            FrameCount = asset.FrameCount,
            FrameWidth = asset.FrameWidth,
            FrameHeight = asset.FrameHeight,
            Fps = asset.Fps,
            Source = asset.Source,
            License = asset.License,
            Attribution = asset.Attribution,
            RightsCleared = asset.RightsCleared,
            UpdatedAtUtc = asset.CreatedAtUtc
        };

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
            IReadOnlyCollection<Pet> proposedCatalog,
            IReadOnlyCollection<int>? mutatedPetIds = null)
        {
            var result = PetCatalogIntegrityPolicy.EvaluateMutation(currentCatalog, proposedCatalog, mutatedPetIds);
            if (!result.IsValid)
                throw new PetCatalogConflictException(result.Issues.Select(i => i.Code));
            return result;
        }

        private static IReadOnlyList<string> ImpactCodes(PetCatalogIntegrityResult result, int petId) =>
            result.Impacts.Where(i => i.PetId == petId).Select(i => i.Code).ToList();

        private static int NextTemporaryId(IReadOnlyCollection<Pet> catalog) =>
            Math.Min(-1, catalog.Select(p => p.Id).DefaultIfEmpty(0).Min() - 1);

        private static int NextCatalogOrder(IReadOnlyCollection<Pet> catalog) =>
            catalog.Where(p => p.Order.HasValue).Select(p => p.Order!.Value).DefaultIfEmpty(0).Max() + 1;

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
            pet.Order = dto.Order;
            pet.IsActive = dto.IsActive;
        }

        private static void ValidateImageRights(
            Microsoft.AspNetCore.Http.IFormFile? file,
            string? license,
            string? attribution,
            bool rightsCleared) =>
            ValidateImageRights(file, null, license, attribution, rightsCleared);

        private static void ValidateImageRights(
            Microsoft.AspNetCore.Http.IFormFile? file,
            string? explicitImageUrl,
            string? license,
            string? attribution,
            bool rightsCleared)
        {
            var hasFile = file is { Length: > 0 };
            var hasCustomUrl = !string.IsNullOrWhiteSpace(explicitImageUrl) &&
                               !string.Equals(explicitImageUrl.Trim(), DefaultPetImageUrl, StringComparison.OrdinalIgnoreCase);
            if (!hasFile && !hasCustomUrl)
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
            string? attribution) =>
            ApplyInitialImage(pet, uploaded, null, null, license, attribution);

        private static void ApplyInitialImage(
            Pet pet,
            ManagedImageUploadResult? uploaded,
            string? explicitImageUrl,
            string? explicitImageSource,
            string? license,
            string? attribution)
        {
            pet.ImageAssetVersion = 1;
            pet.ImageUpdatedAtUtc = DateTime.UtcNow;
            if (uploaded is not null)
            {
                pet.ImageUrl = uploaded.Url;
                pet.ImagePublicId = uploaded.PublicId;
                pet.ImageSource = "ADMIN_UPLOAD";
                pet.ImageLicense = license!.Trim();
                pet.ImageAttribution = attribution!.Trim();
                pet.ImageRightsCleared = true;
                return;
            }

            if (!string.IsNullOrWhiteSpace(explicitImageUrl) &&
                !string.Equals(explicitImageUrl.Trim(), DefaultPetImageUrl, StringComparison.OrdinalIgnoreCase))
            {
                pet.ImageUrl = explicitImageUrl.Trim();
                pet.ImageSource = string.IsNullOrWhiteSpace(explicitImageSource) ? "ADMIN_URL" : explicitImageSource.Trim();
                pet.ImageLicense = license!.Trim();
                pet.ImageAttribution = attribution!.Trim();
                pet.ImageRightsCleared = true;
                return;
            }

            pet.ImageUrl = DefaultPetImageUrl;
            pet.ImageSource = "SYSTEM_DEFAULT";
            pet.ImageLicense = "WORDSOUL_INTERNAL";
            pet.ImageAttribution = "WordSoul";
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

        private Task<ManagedImageUploadResult> UploadPetImageAsync(
            Microsoft.AspNetCore.Http.IFormFile file,
            string folder,
            bool removeBackground,
            CancellationToken cancellationToken = default)
        {
            if (!removeBackground)
                return _uploadAssetsService.UploadManagedImageAsync(file, folder, cancellationToken);

            return _uploadAssetsService.UploadManagedImageAsync(
                file,
                folder,
                new ManagedImageUploadOptions(RemoveBackground: true),
                cancellationToken);
        }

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

        private static AdminPetDto ToAdminDto(
            Pet pet,
            IReadOnlyList<string>? impacts = null,
            IReadOnlyList<PetImageAsset>? activeAssets = null)
        {
            var visualAssets = BuildVisualAssetMap(pet, activeAssets, publicOnly: false);
            return new()
            {
                Id = pet.Id,
                Name = pet.Name,
                Description = pet.Description ?? string.Empty,
                ImageUrl = pet.ImageUrl ?? DefaultPetImageUrl,
                AvatarUrl = visualAssets.TryGetValue(nameof(PetImageSlot.Avatar), out var avatar) ? avatar.Url : null,
                VisualAssets = visualAssets,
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
}
