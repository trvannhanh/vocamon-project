using System.ComponentModel.DataAnnotations;
using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities
{
    public class Pet
    {
        public int Id { get; set; }
        [MaxLength(100)]
        public required string Name { get; set; }
        [MaxLength(300)]
        public string? Description { get; set; }
        [MaxLength(200)]
        public string? ImageUrl { get; set; }
        public PetRarity Rarity { get; set; }
        public PetType Type { get; set; } 
        public PetType? SecondaryType { get; set; }
        public int? Order { get; set; }
        public int? BaseFormId { get; set; }
        public int? NextEvolutionId { get; set; }
        public int? RequiredLevel { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;
        public int ImageAssetVersion { get; set; }
        [MaxLength(200)] public string? ImagePublicId { get; set; }
        [MaxLength(100)] public string? ImageSource { get; set; }
        [MaxLength(100)] public string? ImageLicense { get; set; }
        [MaxLength(300)] public string? ImageAttribution { get; set; }
        public bool ImageRightsCleared { get; set; }
        public DateTime? ImageUpdatedAtUtc { get; set; }

        public List<UserOwnedPet> UserOwnedPets { get; set; } = []; // Collection of user pets associated with the pet
        public List<SetRewardPet> SetRewardPets { get; set; } = []; // Collection of pet sets associated with the pet
        public List<PetImageAsset> ImageAssets { get; set; } = [];
    }

}
