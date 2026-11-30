using System.Globalization;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using WordSoul.Application.Exceptions;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services
{
    public class UserOwnedPetService : IUserOwnedPetService
    {
        private const string DuplicatePolicyVersion = "M06-PET-DUPLICATE-POLICY-1.0";
        private const string ActiveSelectionPolicyVersion = "M06-ACTIVE-PET-SELECTION-1.0";
        private const string CollectionPolicyVersion = "M06-PET-COLLECTION-PREFERENCES-1.0";
        private static readonly string[] DuplicateActions = ["STAR_PROGRESS", "KEEP_VARIANT", "GROWTH_MATERIAL"];
        private readonly IUnitOfWork _uow;
        private readonly IActivityLogService _activityLogService;
        private readonly ILogger<UserOwnedPetService> _logger;
        private readonly PetEffortCompensationPolicy _compensationPolicy;

        public UserOwnedPetService(
            IUnitOfWork uow,
            IActivityLogService activityLogService,
            ILogger<UserOwnedPetService> logger,
            PetEffortCompensationPolicy? compensationPolicy = null)
        {
            _uow = uow;
            _activityLogService = activityLogService;
            _logger = logger;
            _compensationPolicy = compensationPolicy ?? new PetEffortCompensationPolicy();
        }

        // ============================================================================
        // CREATE / GRANT
        // ============================================================================

        /// <summary>
        /// Gán trực tiếp một pet cho người dùng (dùng cho admin hoặc reward chắc chắn).
        /// </summary>
        public async Task<UserOwnedPetDto?> AssignPetToUserAsync(
            AssignPetDto assignDto,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Assigning pet {PetId} to user {UserId}", assignDto.PetId, assignDto.UserId);

            var pet = await _uow.Pet.GetPetByIdAsync(assignDto.PetId, cancellationToken);
            var user = await _uow.User.GetUserByIdAsync(assignDto.UserId, cancellationToken);

            if (pet == null || user == null)
            {
                _logger.LogWarning("Pet or User not found when assigning PetId={PetId}, UserId={UserId}", assignDto.PetId, assignDto.UserId);
                return null;
            }



            var alreadyOwned = await _uow.UserOwnedPet.CheckPetOwnedByUserAsync(assignDto.UserId, assignDto.PetId, cancellationToken);
            if (alreadyOwned)
                throw new ArgumentException("Pet đã được gán cho người dùng này rồi.");

            if (assignDto.IsActive &&
                await _uow.UserOwnedPet.GetActiveOwnedPetByUserIdAsync(assignDto.UserId, cancellationToken) is not null)
            {
                throw new PetActiveSelectionStateException(
                    "User already has an active pet. Grant the ownership as inactive, then use the selection endpoint.");
            }
            var collectionPosition = await GetNextCollectionPositionAsync(
                assignDto.UserId, cancellationToken);

            var userOwnedPet = new UserOwnedPet
            {
                UserId = assignDto.UserId,
                PetId = assignDto.PetId,
                Level = assignDto.InitialLevel,
                Experience = assignDto.InitialExperience,
                LifetimeExperience = assignDto.InitialExperience,
                InitialLevel = assignDto.InitialLevel,
                InitialExperience = assignDto.InitialExperience,
                IsFavorite = assignDto.IsFavorite,
                CollectionPosition = collectionPosition,
                IsActive = assignDto.IsActive,
                AcquiredAt = DateTime.UtcNow,
                AcquisitionSource = assignDto.AcquisitionSource.Trim().ToUpperInvariant(),
                AcquisitionReferenceId = assignDto.AcquisitionReferenceId.Trim()
            };

            await _uow.UserOwnedPet.CreateUserOwnedPetAsync(userOwnedPet, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            await _activityLogService.CreateActivityLogAsync(
                assignDto.UserId, "AssignPet", $"Admin granted pet {pet.Name}", cancellationToken);

            return new UserOwnedPetDto
            {
                UserId = assignDto.UserId,
                PetId = assignDto.PetId,
                Level = userOwnedPet.Level,
                Experience = userOwnedPet.Experience,
                IsFavorite = userOwnedPet.IsFavorite,
                IsActive = userOwnedPet.IsActive,
                AcquiredAt = userOwnedPet.AcquiredAt
            };
        }

        /// <summary>
        /// Thử bắt/cấp pet ngẫu nhiên với tỷ lệ thành công (catchRate).
        /// Nếu đã sở hữu → tặng bonus XP. Nếu chưa → thử bắt theo tỷ lệ.
        /// </summary>
        /// <returns>(alreadyOwned, isSuccess, bonusXp)</returns>
        public async Task<(bool alreadyOwned, bool isSuccess, int bonusXp)> GrantPetAsync(
            int userId,
            int petId,
            double catchRate,
            CancellationToken cancellationToken = default)
        {
            var result = await GrantPetAsync(
                userId, petId, catchRate, "LEGACY", Guid.NewGuid().ToString("N"), cancellationToken);
            return (result.AlreadyOwned, result.IsSuccess, 0);
        }

        public async Task<PetGrantResult> GrantPetAsync(
            int userId,
            int petId,
            double catchRate,
            string sourceModule,
            string referenceEventId,
            CancellationToken cancellationToken = default)
        {
            if (userId <= 0 || petId <= 0 || !double.IsFinite(catchRate) || catchRate < 0 || catchRate > 1)
                throw new ArgumentOutOfRangeException(nameof(catchRate));
            if (string.IsNullOrWhiteSpace(sourceModule))
                throw new ArgumentException("Source module is required.", nameof(sourceModule));
            if (string.IsNullOrWhiteSpace(referenceEventId))
                throw new ArgumentException("Reference event id is required.", nameof(referenceEventId));
            sourceModule = sourceModule.Trim().ToUpperInvariant();
            referenceEventId = referenceEventId.Trim();
            if (sourceModule.Length is < 1 or > 30 || referenceEventId.Length is < 1 or > 120)
                throw new ArgumentException("Acquisition source and reference are required.");
            var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                $"{userId}|{petId}|{catchRate.ToString("R", CultureInfo.InvariantCulture)}"))).ToLowerInvariant();
            var replay = await _uow.UserOwnedPet.GetAcquisitionOperationAsync(
                sourceModule, referenceEventId, cancellationToken);
            if (replay is not null)
            {
                if (replay.RequestFingerprint != fingerprint)
                    throw new PetAcquisitionIdempotencyException(
                        "The acquisition operation ID was reused with a different payload.");
                return await MapOutcomeAsync(replay, cancellationToken);
            }

            _logger.LogInformation("Attempting to grant pet {PetId} to user {UserId} with catch rate {Rate:P1}", petId, userId, catchRate);

            var existingOwnership = await _uow.UserOwnedPet.GetUserOwnedPetByUserAndPetIdAsync(
                userId, petId, cancellationToken);

            if (existingOwnership is not null)
            {
                var duplicatePet = existingOwnership.Pet
                    ?? await _uow.Pet.GetPetByIdAsync(petId, cancellationToken)
                    ?? throw new InvalidOperationException("Pet catalog entry was not found.");
                var duplicateOperation = CreateOperation(userId, petId, sourceModule, referenceEventId,
                    fingerprint, "ALREADY_OWNED", null, false);
                var claim = CreateDuplicateClaim(duplicateOperation.Id, existingOwnership, duplicatePet.Rarity);
                await _uow.UserOwnedPet.AddAcquisitionOperationAsync(duplicateOperation, cancellationToken);
                await _uow.UserOwnedPet.AddDuplicateClaimAsync(claim, cancellationToken);
                await _uow.SaveChangesAsync(cancellationToken);
                return DuplicatePending(claim);
            }

            // Chưa sở hữu → thử bắt
            bool success = RandomNumberGenerator.GetInt32(0, 1_000_000) < catchRate * 1_000_000;

            if (!success)
            {
                _logger.LogInformation("Pet catch failed for user {UserId}", userId);
                await PersistOperationAsync(userId, petId, sourceModule, referenceEventId,
                    fingerprint, "NOT_GRANTED", null, false, cancellationToken);
                return new PetGrantResult(false, false, "NOT_GRANTED", null, null, []);
            }

            // Thành công → tạo pet mới
            bool shouldBeActive = await _uow.UserOwnedPet.GetActivePetByUserIdAsync(userId, cancellationToken) == null;
            var collectionPosition = await GetNextCollectionPositionAsync(userId, cancellationToken);

            var newOwnedPet = new UserOwnedPet
            {
                UserId = userId,
                PetId = petId,
                Level = 1,
                Experience = 0,
                IsActive = shouldBeActive,
                IsFavorite = false,
                CollectionPosition = collectionPosition,
                AcquiredAt = DateTime.UtcNow,
                InitialLevel = 1,
                InitialExperience = 0,
                AcquisitionSource = sourceModule,
                AcquisitionReferenceId = referenceEventId
            };

            await _uow.UserOwnedPet.CreateUserOwnedPetAsync(newOwnedPet, cancellationToken);
            var operation = CreateOperation(userId, petId, sourceModule, referenceEventId,
                fingerprint, "GRANTED", newOwnedPet, shouldBeActive);
            newOwnedPet.AcquisitionOperationId = operation.Id;
            await _uow.UserOwnedPet.AddAcquisitionOperationAsync(operation, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            var pet = await _uow.Pet.GetPetByIdAsync(petId, cancellationToken);
            await _activityLogService.CreateActivityLogAsync(
                userId, "PetCaught", $"Caught pet {pet?.Name ?? petId.ToString()}", cancellationToken);

            return new PetGrantResult(false, true, "GRANTED", null, null, []);
        }

        public async Task<PetDuplicateResolutionResult> ResolveDuplicatePetAsync(
            int userId,
            Guid claimId,
            ResolvePetDuplicateDto request,
            CancellationToken cancellationToken = default)
        {
            if (userId <= 0 || claimId == Guid.Empty || request.ResolutionOperationId == Guid.Empty)
                throw new ArgumentException("User, claim and resolution operation are required.");
            var action = request.Action.Trim().ToUpperInvariant();
            if (!DuplicateActions.Contains(action, StringComparer.Ordinal))
                throw new ArgumentException("Unsupported duplicate resolution action.");

            var fingerprint = Hash($"{userId}|{claimId:D}|{action}|{DuplicatePolicyVersion}");
            var replay = await _uow.UserOwnedPet.GetDuplicateLedgerByOperationAsync(
                request.ResolutionOperationId, cancellationToken);
            if (replay is not null)
            {
                if (replay.RequestFingerprint != fingerprint)
                    throw new PetAcquisitionIdempotencyException("Resolution operation reused with different payload.");
                return MapResolution(replay);
            }

            var claim = await _uow.UserOwnedPet.GetDuplicateClaimAsync(claimId, cancellationToken)
                ?? throw new KeyNotFoundException("Duplicate pet claim was not found.");
            if (claim.UserId != userId)
                throw new UnauthorizedAccessException("Duplicate pet claim does not belong to this user.");
            if (claim.State != "PENDING")
                throw new PetAcquisitionIdempotencyException("Duplicate pet claim was already resolved.");

            var ownership = await _uow.UserOwnedPet.GetUserOwnedPetByUserAndPetIdAsync(
                userId, claim.PetId, cancellationToken)
                ?? throw new PetAcquisitionIdempotencyException("Pet ownership no longer exists.");
            int amount;
            int before;
            int after;
            string unitCode;
            int? starLevelBefore = null;
            int? starLevelAfter = null;

            if (action == "STAR_PROGRESS")
            {
                if (ownership.StarLevel >= 5)
                    throw new PetAcquisitionIdempotencyException("Pet has reached the maximum star level.");
                amount = claim.StarUnits;
                starLevelBefore = ownership.StarLevel;
                before = ownership.StarProgress;
                ownership.StarProgress += amount;
                var threshold = StarCostMultiplier(ownership.StarLevel) * claim.StarUnits;
                if (ownership.StarProgress >= threshold)
                {
                    ownership.StarProgress -= threshold;
                    ownership.StarLevel++;
                }
                after = ownership.StarProgress;
                starLevelAfter = ownership.StarLevel;
                unitCode = "PET_STAR_PROGRESS";
                ownership.AssetVersion = checked(ownership.AssetVersion + 1);
            }
            else if (action == "KEEP_VARIANT")
            {
                before = await _uow.UserOwnedPet.CountVariantsAsync(ownership.Id, cancellationToken);
                if (before >= 5)
                    throw new PetAcquisitionIdempotencyException("Pet variant limit reached.");
                amount = 1;
                after = before + 1;
                unitCode = "PET_VARIANT";
                await _uow.UserOwnedPet.AddVariantAsync(new OwnedPetVariant
                {
                    UserOwnedPetId = ownership.Id,
                    ClaimId = claim.Id,
                    VariantNumber = after
                }, cancellationToken);
            }
            else
            {
                var dayStart = DateTime.UtcNow.Date;
                var duplicateIssuedToday = await _uow.UserOwnedPet.GetDailyGrowthMaterialIssuedAsync(
                    userId, dayStart, cancellationToken);
                var ledgerIssuedToday = await _uow.UserOwnedPet.GetDailyPositiveGrowthMaterialLedgerAsync(
                    userId, dayStart, cancellationToken);
                amount = claim.GrowthMaterialAmount;
                if (duplicateIssuedToday + ledgerIssuedToday + amount > PetEffortCompensationPolicy.DailyGrowthMaterialCap)
                    throw new PetAcquisitionIdempotencyException("Daily growth material limit reached.");
                var balance = await _uow.UserOwnedPet.GetGrowthMaterialBalanceAsync(userId, cancellationToken);
                if (balance is null)
                {
                    balance = new PetGrowthMaterialBalance { UserId = userId };
                    await _uow.UserOwnedPet.AddGrowthMaterialBalanceAsync(balance, cancellationToken);
                }
                before = balance.Quantity;
                balance.Quantity += amount;
                balance.UpdatedAtUtc = DateTime.UtcNow;
                after = balance.Quantity;
                unitCode = "PET_GROWTH_MATERIAL";
            }

            var now = DateTime.UtcNow;
            var ledger = new PetDuplicateLedgerEntry
            {
                ClaimId = claim.Id,
                ResolutionOperationId = request.ResolutionOperationId,
                UserId = userId,
                PetId = claim.PetId,
                RequestFingerprint = fingerprint,
                Action = action,
                UnitCode = unitCode,
                Amount = amount,
                BeforeValue = before,
                AfterValue = after,
                StarLevelBefore = starLevelBefore,
                StarLevelAfter = starLevelAfter,
                PolicyVersion = claim.PolicyVersion,
                CreatedAtUtc = now
            };
            claim.State = "RESOLVED";
            claim.ResolutionOperationId = request.ResolutionOperationId;
            claim.ResolutionAction = action;
            claim.ResolvedAtUtc = now;
            await _uow.UserOwnedPet.AddDuplicateLedgerEntryAsync(ledger, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
            return MapResolution(ledger);
        }

        private async Task PersistOperationAsync(
            int userId, int petId, string sourceModule, string referenceEventId,
            string fingerprint, string outcomeCode, UserOwnedPet? ownedPet,
            bool initialActive, CancellationToken cancellationToken)
        {
            await _uow.UserOwnedPet.AddAcquisitionOperationAsync(
                CreateOperation(userId, petId, sourceModule, referenceEventId,
                    fingerprint, outcomeCode, ownedPet, initialActive), cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
        }

        private static PetAcquisitionOperation CreateOperation(
            int userId, int petId, string sourceModule, string referenceEventId,
            string fingerprint, string outcomeCode, UserOwnedPet? ownedPet, bool initialActive)
        {
            var now = DateTime.UtcNow;
            return new PetAcquisitionOperation
            {
                UserId = userId,
                PetId = petId,
                SourceModule = sourceModule,
                ReferenceEventId = referenceEventId,
                RequestFingerprint = fingerprint,
                OutcomeCode = outcomeCode,
                UserOwnedPet = ownedPet,
                InitialLevel = 1,
                InitialExperience = 0,
                InitialActive = initialActive,
                CreatedAtUtc = now,
                CompletedAtUtc = now
            };
        }

        private async Task<PetGrantResult> MapOutcomeAsync(
            PetAcquisitionOperation operation, CancellationToken cancellationToken)
        {
            if (operation.OutcomeCode == "GRANTED")
                return new PetGrantResult(false, true, "GRANTED", null, null, []);
            if (operation.OutcomeCode == "NOT_GRANTED")
                return new PetGrantResult(false, false, "NOT_GRANTED", null, null, []);
            if (operation.OutcomeCode == "ALREADY_OWNED")
            {
                var claim = await _uow.UserOwnedPet.GetDuplicateClaimByAcquisitionAsync(
                    operation.Id, cancellationToken)
                    ?? throw new InvalidOperationException("Duplicate claim is missing for acquisition replay.");
                return DuplicatePending(claim);
            }
            throw new InvalidOperationException("Unknown persisted pet acquisition outcome.");
        }

        private static PetDuplicateClaim CreateDuplicateClaim(
            Guid acquisitionOperationId, UserOwnedPet ownership, PetRarity rarity)
        {
            var (starUnits, material) = rarity switch
            {
                PetRarity.Common => (1, 10),
                PetRarity.Uncommon => (2, 20),
                PetRarity.Rare => (3, 35),
                PetRarity.Epic => (5, 60),
                PetRarity.Legendary => (8, 100),
                _ => throw new InvalidOperationException("Unsupported pet rarity.")
            };
            return new PetDuplicateClaim
            {
                AcquisitionOperationId = acquisitionOperationId,
                UserId = ownership.UserId,
                PetId = ownership.PetId,
                UserOwnedPetId = ownership.Id,
                PolicyVersion = DuplicatePolicyVersion,
                RaritySnapshot = rarity.ToString().ToUpperInvariant(),
                StarLevelSnapshot = ownership.StarLevel,
                StarUnits = starUnits,
                GrowthMaterialAmount = material
            };
        }

        private static PetGrantResult DuplicatePending(PetDuplicateClaim claim) =>
            new(true, false, claim.State == "RESOLVED" ? "DUPLICATE_RESOLVED" : "DUPLICATE_PENDING",
                claim.Id, claim.PolicyVersion, DuplicateActions);

        private static PetDuplicateResolutionResult MapResolution(PetDuplicateLedgerEntry entry) =>
            new(entry.ClaimId, entry.ResolutionOperationId, entry.Action, entry.UnitCode,
                entry.Amount, entry.BeforeValue, entry.AfterValue, entry.StarLevelBefore,
                entry.StarLevelAfter, entry.PolicyVersion, entry.CreatedAtUtc);

        private static int StarCostMultiplier(int currentStar) => currentStar switch
        {
            1 => 2,
            2 => 3,
            3 => 5,
            4 => 8,
            _ => throw new InvalidOperationException("Pet has reached the maximum star level.")
        };

        private static string Hash(string value) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

        /// <summary>Compatibility entry point for a one-off pet XP award.</summary>
        public async Task<UpgradePetDto?> UpgradePetForUserAsync(
            int userId,
            int petId,
            int experience = 10,
            CancellationToken cancellationToken = default)
        {
            var ownedPet = await _uow.UserOwnedPet.GetUserOwnedPetByUserAndPetIdAsync(userId, petId, cancellationToken)
                ?? throw new KeyNotFoundException($"User {userId} does not own pet {petId}");
            return await AwardPetExperienceAsync(
                userId, ownedPet.Id, experience, "M06-MANUAL",
                $"manual:{Guid.NewGuid():D}", cancellationToken);
        }

        public async Task<UpgradePetDto> AwardPetExperienceAsync(
            int userId,
            int userOwnedPetId,
            int experience,
            string sourceModule,
            string referenceEventId,
            CancellationToken cancellationToken = default)
        {
            if (experience <= 0 || experience > 1_000_000)
                throw new ArgumentOutOfRangeException(nameof(experience), "Pet experience must be between 1 and 1,000,000.");

            if (string.IsNullOrWhiteSpace(sourceModule))
                throw new ArgumentException("Source module is required.", nameof(sourceModule));
            if (string.IsNullOrWhiteSpace(referenceEventId))
                throw new ArgumentException("Reference event id is required.", nameof(referenceEventId));
            sourceModule = sourceModule.Trim().ToUpperInvariant();
            referenceEventId = referenceEventId.Trim();
            if (sourceModule.Length is < 1 or > 30)
                throw new ArgumentException("Source module must contain 1 to 30 characters.", nameof(sourceModule));
            if (referenceEventId.Length is < 1 or > 120)
                throw new ArgumentException("Reference event id must contain 1 to 120 characters.", nameof(referenceEventId));

            var fingerprint = Hash(string.Create(
                CultureInfo.InvariantCulture,
                $"{userId}|{userOwnedPetId}|{experience}|{PetLevelPolicy.Version}"));
            var replay = await _uow.UserOwnedPet.GetExperienceLedgerAsync(
                sourceModule, referenceEventId, cancellationToken);
            if (replay is not null)
            {
                if (!string.Equals(replay.RequestFingerprint, fingerprint, StringComparison.Ordinal))
                    throw new PetExperienceIdempotencyException(
                        $"Pet XP operation {sourceModule}/{referenceEventId} was reused with different input.");

                var replayUser = await _uow.User.GetUserByIdAsync(userId, cancellationToken);
                return ToUpgradeDto(replay, replayUser?.AP ?? 0);
            }

            var ownedPet = await _uow.UserOwnedPet.GetUserOwnedPetByIdAsync(
                userId, userOwnedPetId, cancellationToken)
                ?? throw new KeyNotFoundException($"User {userId} does not own pet ownership {userOwnedPetId}");
            var rarity = ownedPet.Pet?.Rarity
                ?? throw new InvalidOperationException("Pet catalog data is required to calculate experience.");

            var levelBefore = ownedPet.Level;
            var experienceBefore = ownedPet.Experience;
            var lifetimeBefore = ownedPet.LifetimeExperience;
            ownedPet.Experience = checked(ownedPet.Experience + experience);
            ownedPet.LifetimeExperience = checked(ownedPet.LifetimeExperience + experience);

            while (ownedPet.Level < PetLevelPolicy.MaximumLevel)
            {
                var required = PetLevelPolicy.ExperienceRequired(ownedPet.Level, rarity);
                if (ownedPet.Experience < required) break;
                ownedPet.Experience -= required;
                ownedPet.Level++;
            }

            ownedPet.LevelPolicyVersion = PetLevelPolicy.Version;
            ownedPet.AssetVersion = checked(ownedPet.AssetVersion + 1);
            var ledger = new PetExperienceLedgerEntry
            {
                UserId = userId,
                UserOwnedPetId = ownedPet.Id,
                PetIdSnapshot = ownedPet.PetId,
                SourceModule = sourceModule,
                ReferenceEventId = referenceEventId,
                RequestFingerprint = fingerprint,
                PolicyVersion = PetLevelPolicy.Version,
                ExperienceAwarded = experience,
                LevelBefore = levelBefore,
                LevelAfter = ownedPet.Level,
                ExperienceBefore = experienceBefore,
                ExperienceAfter = ownedPet.Experience,
                LifetimeExperienceBefore = lifetimeBefore,
                LifetimeExperienceAfter = ownedPet.LifetimeExperience,
                NextLevelExperienceRequired = ownedPet.Level < PetLevelPolicy.MaximumLevel
                    ? PetLevelPolicy.ExperienceRequired(ownedPet.Level, rarity)
                    : null
            };

            await _uow.UserOwnedPet.UpdateUserOwnedPetAsync(ownedPet, cancellationToken);
            await _uow.UserOwnedPet.AddExperienceLedgerAsync(ledger, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            var user = await _uow.User.GetUserByIdAsync(userId, cancellationToken);
            return ToUpgradeDto(ledger, user?.AP ?? 0);
        }

        private static UpgradePetDto ToUpgradeDto(PetExperienceLedgerEntry ledger, int ap) => new()
        {
            PetId = ledger.PetIdSnapshot,
            Level = ledger.LevelAfter,
            Experience = ledger.ExperienceAfter,
            LifetimeExperience = ledger.LifetimeExperienceAfter,
            IsLevelUp = ledger.LevelAfter > ledger.LevelBefore,
            LevelsGained = ledger.LevelAfter - ledger.LevelBefore,
            IsEvolved = false,
            NextLevelExperienceRequired = ledger.NextLevelExperienceRequired,
            PolicyVersion = ledger.PolicyVersion,
            LedgerEntryId = ledger.Id,
            AP = ap
        };

        public async Task<PetEvolutionPreviewDto> PreviewPetEvolutionAsync(
            int userId,
            int userOwnedPetId,
            CancellationToken cancellationToken = default)
        {
            var ownedPet = await _uow.UserOwnedPet.GetUserOwnedPetByIdAsync(
                userId, userOwnedPetId, cancellationToken)
                ?? throw new KeyNotFoundException(
                    $"Pet ownership {userOwnedPetId} was not found for user {userId}.");
            var currentPet = ownedPet.Pet
                ?? throw new InvalidOperationException("Current pet catalog data is unavailable.");
            var blockers = new List<string>();

            if (!currentPet.IsActive)
                blockers.Add("CURRENT_PET_INACTIVE");

            Pet? targetPet = null;
            if (currentPet.NextEvolutionId is not int targetPetId)
            {
                blockers.Add("NO_EVOLUTION_TARGET");
            }
            else
            {
                targetPet = await _uow.Pet.GetPetByIdAsync(targetPetId, cancellationToken);
                if (targetPet is null)
                {
                    blockers.Add("EVOLUTION_TARGET_NOT_FOUND");
                }
                else
                {
                    if (targetPet.Id == currentPet.Id)
                        blockers.Add("EVOLUTION_TARGET_SELF_REFERENCE");
                    if (!targetPet.IsActive)
                        blockers.Add("EVOLUTION_TARGET_INACTIVE");

                    var currentRootId = currentPet.BaseFormId ?? currentPet.Id;
                    var targetRootId = targetPet.BaseFormId ?? targetPet.Id;
                    if (currentRootId != targetRootId)
                        blockers.Add("EVOLUTION_FAMILY_MISMATCH");

                    if (await _uow.UserOwnedPet.CheckPetOwnedByUserAsync(
                            userId, targetPet.Id, cancellationToken))
                        blockers.Add("EVOLUTION_TARGET_ALREADY_OWNED");
                }
            }

            if (currentPet.RequiredLevel is not int requiredLevel)
                blockers.Add("EVOLUTION_REQUIRED_LEVEL_NOT_CONFIGURED");
            else if (ownedPet.Level < requiredLevel)
                blockers.Add("EVOLUTION_LEVEL_TOO_LOW");

            var evolutionItems = (await _uow.Item.GetItemAsync(cancellationToken))
                .Where(x => x.Type == ItemType.Evolution)
                .OrderBy(x => x.Id)
                .ToList();
            Item? costItem = null;
            if (evolutionItems.Count == 0)
                blockers.Add("EVOLUTION_ITEM_NOT_CONFIGURED");
            else if (evolutionItems.Count > 1)
                blockers.Add("EVOLUTION_ITEM_CONFIG_AMBIGUOUS");
            else
                costItem = evolutionItems[0];

            var requiredQuantity = targetPet is null
                ? 0
                : PetEvolutionPolicy.RequiredMaterial(targetPet.Rarity);
            var availableQuantity = 0;
            if (costItem is not null)
            {
                var userItem = await _uow.UserItem.GetUserItemAsync(
                    userId, costItem.Id, cancellationToken);
                availableQuantity = Math.Max(0, userItem?.Quantity ?? 0);
                if (requiredQuantity > 0 && availableQuantity < requiredQuantity)
                    blockers.Add("INSUFFICIENT_EVOLUTION_MATERIAL");
            }

            blockers = blockers.Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList();
            var digestInput = string.Create(
                CultureInfo.InvariantCulture,
                $"{userId}|{ownedPet.Id}|{currentPet.Id}|{targetPet?.Id}|{ownedPet.Level}|" +
                $"{ownedPet.Experience}|{ownedPet.LifetimeExperience}|{currentPet.RequiredLevel}|" +
                $"{currentPet.IsActive}|{targetPet?.IsActive}|{targetPet?.Rarity}|{costItem?.Id}|" +
                $"{requiredQuantity}|{availableQuantity}|{string.Join(',', blockers)}|{PetEvolutionPolicy.Version}");

            return new PetEvolutionPreviewDto
            {
                UserOwnedPetId = ownedPet.Id,
                CurrentPetId = currentPet.Id,
                CurrentPetName = currentPet.Name,
                TargetPetId = targetPet?.Id,
                TargetPetName = targetPet?.Name,
                CurrentLevel = ownedPet.Level,
                RequiredLevel = currentPet.RequiredLevel,
                ExperienceAfter = ownedPet.Experience,
                LifetimeExperienceAfter = ownedPet.LifetimeExperience,
                PreservesLevelAndExperience = true,
                Cost = new EvolutionCostPreviewDto
                {
                    ItemId = costItem?.Id,
                    ItemName = costItem?.Name,
                    RequiredQuantity = requiredQuantity,
                    AvailableQuantity = availableQuantity,
                    WillDebitOnCommit = false
                },
                CanEvolve = blockers.Count == 0,
                Blockers = blockers,
                PolicyVersion = PetEvolutionPolicy.Version,
                PreviewDigest = Hash(digestInput),
                PreviewedAtUtc = DateTime.UtcNow
            };
        }

        public async Task<PetEvolutionResultDto> EvolvePetAsync(
            int userId,
            int userOwnedPetId,
            EvolvePetRequestDto request,
            CancellationToken cancellationToken = default)
        {
            if (request.EvolutionOperationId == Guid.Empty)
                throw new ArgumentException("Evolution operation id must be a non-empty GUID.", nameof(request));
            var previewDigest = request.PreviewDigest.Trim().ToLowerInvariant();
            if (previewDigest.Length != 64 || previewDigest.Any(c => !Uri.IsHexDigit(c)))
                throw new ArgumentException("Preview digest must be a 64-character SHA-256 hex value.", nameof(request));

            var fingerprint = Hash(string.Create(
                CultureInfo.InvariantCulture,
                $"{userId}|{userOwnedPetId}|{request.EvolutionOperationId:D}|{previewDigest}|{PetEvolutionPolicy.Version}"));

            await using var transaction = await _uow.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
            try
            {
                var replay = await _uow.UserOwnedPet.GetEvolutionOperationAsync(
                    request.EvolutionOperationId, cancellationToken);
                if (replay is not null)
                {
                    if (!string.Equals(replay.RequestFingerprint, fingerprint, StringComparison.Ordinal))
                        throw new PetEvolutionIdempotencyException(
                            $"Evolution operation {request.EvolutionOperationId:D} was reused with different input.");

                    await transaction.CommitAsync(cancellationToken);
                    return ToEvolutionResult(replay);
                }

                var preview = await PreviewPetEvolutionAsync(
                    userId, userOwnedPetId, cancellationToken);
                if (!string.Equals(preview.PreviewDigest, previewDigest, StringComparison.Ordinal))
                    throw new PetEvolutionEligibilityException(
                        "The evolution preview is stale. Refresh the preview before confirming.");
                if (!preview.CanEvolve)
                    throw new PetEvolutionEligibilityException(
                        $"Pet evolution is not eligible: {string.Join(", ", preview.Blockers)}.");
                if (preview.TargetPetId is not int targetPetId ||
                    preview.Cost.ItemId is not int evolutionItemId ||
                    preview.Cost.RequiredQuantity <= 0)
                    throw new PetEvolutionEligibilityException(
                        "The evolution preview does not contain a valid target and cost.");

                var ownedPet = await _uow.UserOwnedPet.GetUserOwnedPetByIdAsync(
                    userId, userOwnedPetId, cancellationToken)
                    ?? throw new KeyNotFoundException(
                        $"Pet ownership {userOwnedPetId} was not found for user {userId}.");
                var userItem = await _uow.UserItem.GetUserItemAsync(
                    userId, evolutionItemId, cancellationToken)
                    ?? throw new PetEvolutionEligibilityException(
                        "The evolution material is no longer available.");
                if (userItem.Quantity < preview.Cost.RequiredQuantity)
                    throw new PetEvolutionEligibilityException(
                        "The evolution material balance changed. Refresh the preview before confirming.");

                var fromPetId = ownedPet.PetId;
                var materialBefore = userItem.Quantity;
                userItem.Quantity -= preview.Cost.RequiredQuantity;
                ownedPet.Pet = null;
                ownedPet.PetId = targetPetId;
                ownedPet.AssetVersion = checked(ownedPet.AssetVersion + 1);

                var operation = new PetEvolutionOperation
                {
                    Id = request.EvolutionOperationId,
                    UserId = userId,
                    UserOwnedPetId = ownedPet.Id,
                    FromPetId = fromPetId,
                    ToPetId = targetPetId,
                    EvolutionItemId = evolutionItemId,
                    MaterialQuantity = preview.Cost.RequiredQuantity,
                    MaterialBefore = materialBefore,
                    MaterialAfter = userItem.Quantity,
                    LevelSnapshot = ownedPet.Level,
                    ExperienceSnapshot = ownedPet.Experience,
                    LifetimeExperienceSnapshot = ownedPet.LifetimeExperience,
                    PreviewDigest = previewDigest,
                    RequestFingerprint = fingerprint,
                    PolicyVersion = PetEvolutionPolicy.Version
                };

                await _uow.UserItem.UpdateUserItemAsync(userItem, cancellationToken);
                await _uow.UserOwnedPet.UpdateUserOwnedPetAsync(ownedPet, cancellationToken);
                await _uow.UserOwnedPet.AddEvolutionOperationAsync(operation, cancellationToken);
                await _uow.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return ToEvolutionResult(operation);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                _uow.ClearTrackedChanges();
                throw;
            }
        }

        private static PetEvolutionResultDto ToEvolutionResult(PetEvolutionOperation operation) => new()
        {
            EvolutionOperationId = operation.Id,
            UserOwnedPetId = operation.UserOwnedPetId,
            FromPetId = operation.FromPetId,
            ToPetId = operation.ToPetId,
            EvolutionItemId = operation.EvolutionItemId,
            MaterialQuantity = operation.MaterialQuantity,
            MaterialBefore = operation.MaterialBefore,
            MaterialAfter = operation.MaterialAfter,
            Level = operation.LevelSnapshot,
            Experience = operation.ExperienceSnapshot,
            LifetimeExperience = operation.LifetimeExperienceSnapshot,
            PolicyVersion = operation.PolicyVersion,
            CompletedAtUtc = operation.CompletedAtUtc
        };

        // ============================================================================
        // UPDATE
        // ============================================================================

        /// <summary>
        /// Chọn một ownership làm pet active trong một transaction Serializable.
        /// </summary>
        public async Task<PetActiveSelectionResultDto> SelectActivePetAsync(
            int userId,
            int userOwnedPetId,
            SelectActivePetRequestDto request,
            CancellationToken cancellationToken = default)
        {
            if (request.SelectionOperationId == Guid.Empty)
                throw new ArgumentException("SelectionOperationId must be a non-empty GUID.");

            var fingerprint = ComputeActiveSelectionFingerprint(userId, userOwnedPetId);
            await using var transaction = await _uow.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            try
            {
                var existing = await _uow.UserOwnedPet.GetActiveSelectionOperationAsync(
                    request.SelectionOperationId, cancellationToken);
                if (existing is not null)
                {
                    if (existing.UserId != userId ||
                        !CryptographicOperations.FixedTimeEquals(
                            Convert.FromHexString(existing.RequestFingerprint),
                            Convert.FromHexString(fingerprint)))
                    {
                        throw new PetActiveSelectionIdempotencyException(
                            "Selection operation was reused for a different user or ownership.");
                    }

                    await transaction.CommitAsync(cancellationToken);
                    return ToActiveSelectionResult(existing);
                }

                var target = await _uow.UserOwnedPet.GetUserOwnedPetByIdAsync(
                    userId, userOwnedPetId, cancellationToken)
                    ?? throw new KeyNotFoundException("Pet ownership was not found.");
                if (target.Pet?.IsActive != true)
                    throw new PetActiveSelectionStateException(
                        "An inactive or missing catalog pet cannot be selected.");

                var ownedPets = (await _uow.UserOwnedPet
                    .GetAllUserOwnedPetByUserIdAsync(userId, cancellationToken)).ToList();
                var activePets = ownedPets.Where(x => x.IsActive).ToList();
                if (activePets.Count > 1)
                    throw new PetActiveSelectionStateException(
                        "Multiple active pets were detected; reconcile the legacy state before selecting another pet.");

                var previous = activePets.SingleOrDefault();
                var changed = previous?.Id != target.Id;
                if (changed)
                {
                    if (previous is not null)
                    {
                        previous.IsActive = false;
                        await _uow.UserOwnedPet.UpdateUserOwnedPetAsync(previous, cancellationToken);
                        // Flush the deactivation first so the filtered unique index cannot
                        // observe two active rows due to provider-dependent command ordering.
                        // The surrounding transaction still makes the whole swap atomic.
                        await _uow.SaveChangesAsync(cancellationToken);
                    }

                    target.IsActive = true;
                    await _uow.UserOwnedPet.UpdateUserOwnedPetAsync(target, cancellationToken);
                }

                var operation = new PetActiveSelectionOperation
                {
                    Id = request.SelectionOperationId,
                    UserId = userId,
                    UserOwnedPetId = target.Id,
                    PetIdSnapshot = target.PetId,
                    PreviousUserOwnedPetId = previous?.Id,
                    PreviousPetIdSnapshot = previous?.PetId,
                    Changed = changed,
                    RequestFingerprint = fingerprint,
                    PolicyVersion = ActiveSelectionPolicyVersion,
                    CompletedAtUtc = DateTime.UtcNow
                };
                await _uow.UserOwnedPet.AddActiveSelectionOperationAsync(operation, cancellationToken);
                await _uow.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return ToActiveSelectionResult(operation);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                _uow.ClearTrackedChanges();
                throw;
            }
        }

        private static string ComputeActiveSelectionFingerprint(int userId, int userOwnedPetId)
        {
            var canonical = FormattableString.Invariant(
                $"user={userId}|ownership={userOwnedPetId}|policy={ActiveSelectionPolicyVersion}");
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
        }

        private static PetActiveSelectionResultDto ToActiveSelectionResult(
            PetActiveSelectionOperation operation) => new()
        {
            SelectionOperationId = operation.Id,
            UserOwnedPetId = operation.UserOwnedPetId,
            PetId = operation.PetIdSnapshot,
            PreviousUserOwnedPetId = operation.PreviousUserOwnedPetId,
            PreviousPetId = operation.PreviousPetIdSnapshot,
            Changed = operation.Changed,
            PolicyVersion = operation.PolicyVersion,
            CompletedAtUtc = operation.CompletedAtUtc
        };

        public async Task<PetCollectionDto> GetCollectionAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
            var state = await _uow.UserOwnedPet.GetCollectionStateAsync(userId, cancellationToken);
            var pets = await _uow.UserOwnedPet.GetAllUserOwnedPetByUserIdAsync(userId, cancellationToken);
            return ToCollection(state?.Revision ?? 0, pets);
        }

        public async Task<PetCollectionDto> SetFavoriteAsync(
            int userId,
            int userOwnedPetId,
            SetPetFavoriteRequestDto request,
            CancellationToken cancellationToken = default)
        {
            if (userId <= 0 || userOwnedPetId <= 0)
                throw new ArgumentOutOfRangeException(nameof(userOwnedPetId));

            await using var transaction = await _uow.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
            try
            {
                var state = await _uow.UserOwnedPet.GetCollectionStateAsync(userId, cancellationToken);
                EnsureCollectionRevision(state, request.ExpectedRevision);
                var target = await _uow.UserOwnedPet.GetUserOwnedPetByIdAsync(
                    userId, userOwnedPetId, cancellationToken)
                    ?? throw new KeyNotFoundException("Pet ownership was not found.");
                var pets = (await _uow.UserOwnedPet.GetAllUserOwnedPetByUserIdAsync(
                    userId, cancellationToken)).ToList();

                if (target.IsFavorite == request.IsFavorite)
                {
                    await transaction.CommitAsync(cancellationToken);
                    return ToCollection(state?.Revision ?? 0, pets);
                }

                target.IsFavorite = request.IsFavorite;
                await _uow.UserOwnedPet.UpdateUserOwnedPetAsync(target, cancellationToken);
                state = await AdvanceCollectionRevisionAsync(userId, state, cancellationToken);
                await _uow.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return ToCollection(state.Revision, pets);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                _uow.ClearTrackedChanges();
                throw;
            }
        }

        public async Task<PetCollectionDto> ReorderCollectionAsync(
            int userId,
            ReorderPetCollectionRequestDto request,
            CancellationToken cancellationToken = default)
        {
            if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
            if (request.OrderedUserOwnedPetIds.Count > 500)
                throw new PetCollectionOrderException("A collection reorder is limited to 500 pets.");

            await using var transaction = await _uow.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
            try
            {
                var state = await _uow.UserOwnedPet.GetCollectionStateAsync(userId, cancellationToken);
                EnsureCollectionRevision(state, request.ExpectedRevision);
                var pets = (await _uow.UserOwnedPet.GetAllUserOwnedPetByUserIdAsync(
                    userId, cancellationToken)).ToList();
                var submitted = request.OrderedUserOwnedPetIds;
                var byId = pets.ToDictionary(x => x.Id);

                if (submitted.Count != pets.Count ||
                    submitted.Distinct().Count() != submitted.Count ||
                    submitted.Any(id => !byId.ContainsKey(id)))
                {
                    throw new PetCollectionOrderException(
                        "The order must contain every currently owned pet exactly once.");
                }

                var current = OrderCollection(pets).Select(x => x.Id).ToArray();
                if (current.SequenceEqual(submitted))
                {
                    await transaction.CommitAsync(cancellationToken);
                    return ToCollection(state?.Revision ?? 0, pets);
                }

                for (var position = 0; position < submitted.Count; position++)
                {
                    var pet = byId[submitted[position]];
                    if (pet.CollectionPosition == position) continue;
                    pet.CollectionPosition = position;
                    await _uow.UserOwnedPet.UpdateUserOwnedPetAsync(pet, cancellationToken);
                }

                state = await AdvanceCollectionRevisionAsync(userId, state, cancellationToken);
                await _uow.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return ToCollection(state.Revision, pets);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                _uow.ClearTrackedChanges();
                throw;
            }
        }

        private static void EnsureCollectionRevision(PetCollectionState? state, long expectedRevision)
        {
            var currentRevision = state?.Revision ?? 0;
            if (expectedRevision != currentRevision)
                throw new PetCollectionRevisionException(
                    $"Expected collection revision {expectedRevision}, but current revision is {currentRevision}.");
        }

        private async Task<PetCollectionState> AdvanceCollectionRevisionAsync(
            int userId,
            PetCollectionState? state,
            CancellationToken cancellationToken)
        {
            if (state is null)
            {
                state = new PetCollectionState { UserId = userId };
                await _uow.UserOwnedPet.AddCollectionStateAsync(state, cancellationToken);
            }

            state.Revision++;
            state.UpdatedAtUtc = DateTime.UtcNow;
            return state;
        }

        private static IOrderedEnumerable<UserOwnedPet> OrderCollection(IEnumerable<UserOwnedPet> pets) =>
            pets.OrderBy(x => x.CollectionPosition)
                .ThenBy(x => x.AcquiredAt)
                .ThenBy(x => x.Id);

        private async Task<int> GetNextCollectionPositionAsync(
            int userId,
            CancellationToken cancellationToken)
        {
            var owned = await _uow.UserOwnedPet.GetAllUserOwnedPetByUserIdAsync(userId, cancellationToken);
            return (owned ?? []).Select(x => x.CollectionPosition).DefaultIfEmpty(-1).Max() + 1;
        }

        private static PetCollectionDto ToCollection(long revision, IEnumerable<UserOwnedPet> pets) => new()
        {
            Revision = revision,
            PolicyVersion = CollectionPolicyVersion,
            Items = OrderCollection(pets).Select((owned, position) => new PetCollectionItemDto
            {
                UserOwnedPetId = owned.Id,
                PetId = owned.PetId,
                Name = owned.Pet?.Name ?? "Unknown",
                ImageUrl = owned.Pet?.ImageRightsCleared == true
                    ? owned.Pet.ImageUrl ?? PetService.DefaultPetImageUrl
                    : PetService.DefaultPetImageUrl,
                Rarity = owned.Pet?.Rarity.ToString() ?? string.Empty,
                Type = owned.Pet?.Type.ToString() ?? string.Empty,
                IsFavorite = owned.IsFavorite,
                IsActive = owned.IsActive,
                CollectionPosition = position,
                AcquiredAt = owned.AcquiredAt
            }).ToArray()
        };

        // ============================================================================
        // DELETE
        // ============================================================================

        /// <summary>
        /// Gỡ pet khỏi người dùng (dùng cho admin hoặc hệ thống).
        /// </summary>
        public async Task<double> GetPityCatchBonusAsync(
            int userId,
            int petId,
            CancellationToken cancellationToken = default)
        {
            if (userId <= 0 || petId <= 0)
                return 0.0;

            var missedCount = await _uow.UserOwnedPet.GetConsecutiveFailedCatchCountAsync(
                userId, petId, cancellationToken);
            return _compensationPolicy.CalculatePityBonus(missedCount);
        }

        public async Task<EffortCompensationResultDto> GrantEffortCompensationAsync(
            int userId,
            int petId,
            PetRarity rarity,
            string sourceModule,
            string referenceEventId,
            CancellationToken cancellationToken = default)
        {
            if (userId <= 0 || petId <= 0 || string.IsNullOrWhiteSpace(sourceModule) || string.IsNullOrWhiteSpace(referenceEventId))
                throw new ArgumentException("Valid user, pet, source module, and reference event id are required.");

            var normalizedModule = sourceModule.Trim().ToUpperInvariant();
            var normalizedRef = referenceEventId.Trim();

            var replay = await _uow.UserOwnedPet.GetGrowthMaterialLedgerAsync(
                normalizedModule, normalizedRef, cancellationToken);
            var existingBalance = await _uow.UserOwnedPet.GetGrowthMaterialBalanceAsync(userId, cancellationToken);
            var currentQty = existingBalance?.Quantity ?? 0;
            var nextPity = await GetPityCatchBonusAsync(userId, petId, cancellationToken);

            if (replay is not null)
            {
                return new EffortCompensationResultDto(
                    replay.DeltaAmount,
                    currentQty,
                    nextPity,
                    CappedByDailyLimit: replay.DeltaAmount == 0);
            }

            var utcNow = DateTime.UtcNow;
            var dayStart = utcNow.Date;
            var duplicateIssuedToday = await _uow.UserOwnedPet.GetDailyGrowthMaterialIssuedAsync(
                userId, dayStart, cancellationToken);
            var ledgerIssuedToday = await _uow.UserOwnedPet.GetDailyPositiveGrowthMaterialLedgerAsync(
                userId, dayStart, cancellationToken);

            var remainingCap = Math.Max(0, PetEffortCompensationPolicy.DailyGrowthMaterialCap - (duplicateIssuedToday + ledgerIssuedToday));
            var baseReward = _compensationPolicy.GetCompensationMaterialAmount(rarity);
            var grantedAmount = Math.Min(baseReward, remainingCap);
            var capped = grantedAmount < baseReward;

            if (grantedAmount > 0)
            {
                if (existingBalance is null)
                {
                    existingBalance = new PetGrowthMaterialBalance { UserId = userId, Quantity = 0, UpdatedAtUtc = utcNow };
                    await _uow.UserOwnedPet.AddGrowthMaterialBalanceAsync(existingBalance, cancellationToken);
                }

                var before = existingBalance.Quantity;
                existingBalance.Quantity += grantedAmount;
                existingBalance.UpdatedAtUtc = utcNow;
                currentQty = existingBalance.Quantity;

                await _uow.UserOwnedPet.AddGrowthMaterialLedgerAsync(new PetGrowthMaterialLedgerEntry
                {
                    UserId = userId,
                    SourceModule = normalizedModule,
                    ReferenceEventId = normalizedRef,
                    ReasonCode = "EFFORT_COMPENSATION",
                    DeltaAmount = grantedAmount,
                    BalanceBefore = before,
                    BalanceAfter = currentQty,
                    CreatedAtUtc = utcNow
                }, cancellationToken);

                await _uow.SaveChangesAsync(cancellationToken);
            }

            return new EffortCompensationResultDto(grantedAmount, currentQty, nextPity, capped);
        }

        public async Task<bool> RemovePetFromUserAsync(
            int userId,
            int petId,
            CancellationToken cancellationToken = default)
        {
            var ownedPet = await _uow.UserOwnedPet.GetUserOwnedPetByUserAndPetIdAsync(userId, petId, cancellationToken);
            if (ownedPet == null)
                return false;

            await _uow.UserOwnedPet.DeleteUserOwnedPetAsync(ownedPet, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Pet {PetId} removed from user {UserId}", petId, userId);
            return true;
        }
    }
}
