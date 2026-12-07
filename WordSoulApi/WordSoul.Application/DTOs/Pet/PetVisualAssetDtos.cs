using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace WordSoul.Application.DTOs.Pet;

public sealed class PetImageSlotAssetDto
{
    public required string Slot { get; set; }
    public required string Url { get; set; }
    public int Version { get; set; }
    public string? ContentType { get; set; }
    public int? FrameCount { get; set; }
    public int? FrameWidth { get; set; }
    public int? FrameHeight { get; set; }
    public double? Fps { get; set; }
    public string? Source { get; set; }
    public string? License { get; set; }
    public string? Attribution { get; set; }
    public bool RightsCleared { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}

public sealed class UpsertPetImageSlotDto
{
    public IFormFile? ImageFile { get; set; }
    [MaxLength(500)]
    public string? ImageUrl { get; set; }
    [MaxLength(100)]
    public string? ImageSource { get; set; }
    [MaxLength(100)]
    public string? ImageLicense { get; set; }
    [MaxLength(300)]
    public string? ImageAttribution { get; set; }
    public bool ImageRightsCleared { get; set; }
    public bool RemoveBackground { get; set; }
    [Range(1, 32)]
    public int? FrameCount { get; set; }
    [Range(8, 1024)]
    public int? FrameWidth { get; set; }
    [Range(8, 1024)]
    public int? FrameHeight { get; set; }
    [Range(0.5, 60)]
    public double? Fps { get; set; }
}
