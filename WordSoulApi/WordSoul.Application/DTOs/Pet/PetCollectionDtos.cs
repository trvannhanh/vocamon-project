using System.ComponentModel.DataAnnotations;

namespace WordSoul.Application.DTOs.Pet;

public sealed class PetCollectionDto
{
    public long Revision { get; set; }
    public string PolicyVersion { get; set; } = string.Empty;
    public IReadOnlyList<PetCollectionItemDto> Items { get; set; } = [];
}

public sealed class PetCollectionItemDto
{
    public int UserOwnedPetId { get; set; }
    public int PetId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string Rarity { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool IsFavorite { get; set; }
    public bool IsActive { get; set; }
    public int CollectionPosition { get; set; }
    public DateTime AcquiredAt { get; set; }
}

public sealed class SetPetFavoriteRequestDto
{
    [Range(0, long.MaxValue)] public long ExpectedRevision { get; set; }
    public bool IsFavorite { get; set; }
}

public sealed class ReorderPetCollectionRequestDto
{
    [Range(0, long.MaxValue)] public long ExpectedRevision { get; set; }
    [Required, MaxLength(500)]
    public IReadOnlyList<int> OrderedUserOwnedPetIds { get; set; } = [];
}
