using System.ComponentModel.DataAnnotations;

namespace WordSoul.Application.DTOs.Pet
{
    public class PetDto
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public required string Description { get; set; }
        public required string ImageUrl { get; set; }
        public string? AvatarUrl { get; set; }
        public Dictionary<string, PetImageSlotAssetDto> VisualAssets { get; set; } = new();
        public string? Rarity { get; set; }
        public string? Type { get; set; }
        public string? SecondaryType { get; set; }
        public int? BaseFormId { get; set; }
        public int? NextEvolutionId { get; set; }
        public int? RequiredLevel { get; set; }
        public int? Order { get; set; }


    }

    public class UserPetDto : PetDto
    {
        public bool? IsOwned { get; set; }
    }

    public class UserPetDetailDto : PetDto
    {
        public int? UserOwnedPetId { get; set; }
        public int? Level { get; set; }
        public int? Experience { get; set; }
        public bool? IsFavorite { get; set; } = false;
        public bool? IsActive { get; set; }
        public DateTime? AcquiredAt { get; set; }
    }


    public class AdminPetDto : PetDto
    {
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;
        public string CatalogPolicyVersion { get; set; } = string.Empty;
        public IReadOnlyList<string> CatalogImpacts { get; set; } = [];
        public int ImageAssetVersion { get; set; }
        public string? ImageSource { get; set; }
        public string? ImageLicense { get; set; }
        public string? ImageAttribution { get; set; }
        public bool ImageRightsCleared { get; set; }
        public DateTime? ImageUpdatedAtUtc { get; set; }
    }

    public class UpgradePetDto
    {
        public int PetId { get; set; }
        public int Experience { get; set; }
        public int Level { get; set; }
        public bool IsLevelUp { get; set; } 
        public bool IsEvolved { get; set; }
        public int AP { get; set; }
        public long LifetimeExperience { get; set; }
        public int? NextLevelExperienceRequired { get; set; }
        public int LevelsGained { get; set; }
        public string PolicyVersion { get; set; } = "M06-PET-LEVEL-1.0";
        public Guid? LedgerEntryId { get; set; }

    }

    public sealed class PetEvolutionPreviewDto
    {
        public int UserOwnedPetId { get; set; }
        public int CurrentPetId { get; set; }
        public string CurrentPetName { get; set; } = string.Empty;
        public int? TargetPetId { get; set; }
        public string? TargetPetName { get; set; }
        public int CurrentLevel { get; set; }
        public int? RequiredLevel { get; set; }
        public int ExperienceAfter { get; set; }
        public long LifetimeExperienceAfter { get; set; }
        public bool PreservesLevelAndExperience { get; set; } = true;
        public EvolutionCostPreviewDto Cost { get; set; } = new();
        public bool CanEvolve { get; set; }
        public IReadOnlyList<string> Blockers { get; set; } = [];
        public string PolicyVersion { get; set; } = string.Empty;
        public string PreviewDigest { get; set; } = string.Empty;
        public DateTime PreviewedAtUtc { get; set; }
    }

    public sealed class EvolutionCostPreviewDto
    {
        public int? ItemId { get; set; }
        public string? ItemName { get; set; }
        public int RequiredQuantity { get; set; }
        public int AvailableQuantity { get; set; }
        public bool WillDebitOnCommit { get; set; }
    }

    public sealed class EvolvePetRequestDto
    {
        public Guid EvolutionOperationId { get; set; }
        [Required, StringLength(64, MinimumLength = 64)]
        public string PreviewDigest { get; set; } = string.Empty;
    }

    public sealed class PetEvolutionResultDto
    {
        public Guid EvolutionOperationId { get; set; }
        public int UserOwnedPetId { get; set; }
        public int FromPetId { get; set; }
        public int ToPetId { get; set; }
        public int EvolutionItemId { get; set; }
        public int MaterialQuantity { get; set; }
        public int MaterialBefore { get; set; }
        public int MaterialAfter { get; set; }
        public int Level { get; set; }
        public int Experience { get; set; }
        public long LifetimeExperience { get; set; }
        public string PolicyVersion { get; set; } = string.Empty;
        public DateTime CompletedAtUtc { get; set; }
    }

    public sealed class SelectActivePetRequestDto
    {
        public Guid SelectionOperationId { get; set; }
    }

    public sealed class PetActiveSelectionResultDto
    {
        public Guid SelectionOperationId { get; set; }
        public int UserOwnedPetId { get; set; }
        public int PetId { get; set; }
        public int? PreviousUserOwnedPetId { get; set; }
        public int? PreviousPetId { get; set; }
        public bool Changed { get; set; }
        public string PolicyVersion { get; set; } = string.Empty;
        public DateTime CompletedAtUtc { get; set; }
    }
}
