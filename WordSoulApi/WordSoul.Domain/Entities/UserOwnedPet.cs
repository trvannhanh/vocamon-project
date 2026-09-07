namespace WordSoul.Domain.Entities
{
    public class UserOwnedPet
    {
        public int Id { get; set; }
        public int UserId { get; set; } // Foreign key to User
        public User? User { get; set; } // Navigation property to User
        public int PetId { get; set; } // Foreign key to Pet
        public Pet? Pet { get; set; } // Navigation property to Pet
        public int Level { get; set; } = 1;
        public int Experience { get; set; } = 0;
        public long LifetimeExperience { get; set; }
        public string LevelPolicyVersion { get; set; } = "M06-PET-LEVEL-1.0";
        [System.ComponentModel.DataAnnotations.Timestamp]
        public byte[] RowVersion { get; set; } = [];
        public bool IsFavorite { get; set; } = false; // Indicates if the pet is marked as a favorite by the user
        public int CollectionPosition { get; set; }
        public bool IsActive { get; set; } = false; // At most one active ownership is enforced by the database.
        public DateTime AcquiredAt { get; set; } = DateTime.UtcNow;
        public int InitialLevel { get; set; } = 1;
        public int InitialExperience { get; set; }
        public string AcquisitionSource { get; set; } = "LEGACY";
        public string? AcquisitionReferenceId { get; set; }
        public Guid? AcquisitionOperationId { get; set; }
        public int StarLevel { get; set; } = 1;
        public int StarProgress { get; set; }
        public WordSoul.Domain.Enums.PetAssetStatus AssetStatus { get; set; } =
            WordSoul.Domain.Enums.PetAssetStatus.Available;
        public long AssetVersion { get; set; } = 1;
        public DateTime? CombatEligibleUntilUtc { get; set; }

    }
}
