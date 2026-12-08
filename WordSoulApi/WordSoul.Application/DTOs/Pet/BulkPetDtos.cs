using System.ComponentModel.DataAnnotations;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.DTOs.Pet;

public sealed class BulkPetCatalogItemDto
{
    public string? TempKey { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(300)]
    public string Description { get; set; } = string.Empty;

    public PetRarity Rarity { get; set; }
    public PetType Type { get; set; }
    public PetType? SecondaryType { get; set; }
    public int? RequiredLevel { get; set; }
    public int? Order { get; set; }
    public bool IsActive { get; set; } = true;

    public int? BaseFormId { get; set; }
    public string? BaseFormKey { get; set; }

    public int? NextEvolutionId { get; set; }
    public string? NextEvolutionKey { get; set; }

    public string? ImageUrl { get; set; }
    public string? ImageSource { get; set; }
    public string? ImageLicense { get; set; }
    public string? ImageAttribution { get; set; }
    public bool ImageRightsCleared { get; set; }

    [MaxLength(500)]
    public string? AvatarUrl { get; set; }

    [MaxLength(500)]
    public string? IdleSpriteUrl { get; set; }

    [Range(1, 32)]
    public int? IdleSpriteFrameCount { get; set; }

    [Range(8, 1024)]
    public int? IdleSpriteFrameWidth { get; set; }

    [Range(8, 1024)]
    public int? IdleSpriteFrameHeight { get; set; }

    [Range(0.5, 60)]
    public double? IdleSpriteFps { get; set; }
}

public sealed class BulkCreatePetsRequestDto
{
    [Required]
    public List<BulkPetCatalogItemDto> Pets { get; set; } = [];

    public bool DryRun { get; set; }
}

public sealed class PetCatalogOrderItemDto
{
    [Range(1, int.MaxValue)]
    public int PetId { get; set; }

    [Range(1, int.MaxValue)]
    public int? Order { get; set; }
}

public sealed class UpdatePetCatalogOrdersRequestDto
{
    [Required]
    public List<PetCatalogOrderItemDto> Items { get; set; } = [];
}

public sealed class UpdatePetCatalogOrdersResultDto
{
    public int UpdatedCount { get; set; }
    public List<PetCatalogOrderItemDto> UpdatedItems { get; set; } = [];
}
