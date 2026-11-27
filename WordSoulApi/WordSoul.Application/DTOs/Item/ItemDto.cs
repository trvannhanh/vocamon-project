using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;
using WordSoul.Domain.Enums;


namespace WordSoul.Application.DTOs.Item
{
    public class ItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string? Type { get; set; }
    }

    public class CreateItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public IFormFile? ImageFile { get; set; }
        [Required(ErrorMessage = "Theme is required")]
        public ItemType Type { get; set; }
    }

    public class UpdateItemDto
    {
        [Required][MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        [MaxLength(300)]
        public string Description { get; set; } = string.Empty;
        public ItemType Type { get; set; }
        public IFormFile? ImageFile { get; set; }  // null = keep existing image
    }

    public sealed class BulkItemEntryDto
    {
        public int? Id { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(300)]
        public string Description { get; set; } = string.Empty;

        public ItemType Type { get; set; }
        public string? ImageUrl { get; set; }
    }

    public sealed class BulkCreateItemsRequestDto
    {
        [Required]
        public List<BulkItemEntryDto> Items { get; set; } = [];
        public bool SkipExistingNames { get; set; } = true;
        public bool DryRun { get; set; }
    }

    public sealed class BulkUpdateItemsRequestDto
    {
        [Required]
        public List<BulkItemEntryDto> Items { get; set; } = [];
        public bool DryRun { get; set; }
    }
}

