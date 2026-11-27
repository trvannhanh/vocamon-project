using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.DTOs.VocabularySet
{
    public sealed class ManualSetRewardPetInputDto
    {
        public int PetId { get; set; }
        public double DropRate { get; set; } = 0.25;
    }

    public class CreateVocabularySetDto
    {
        [Required(ErrorMessage = "Title is required")]
        public required string Title { get; set; }
        public IFormFile? ImageFile { get; set; }
        [Required(ErrorMessage = "Theme is required")]
        public VocabularySetTheme Theme { get; set; }
        public string? Description { get; set; }
        public VocabularyDifficultyLevel DifficultyLevel { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsPublic { get; set; } = true; // Mới: Cho phép người dùng chọn public/private
        public List<int> VocabularyIds { get; set; } = [];
        public VocabularySetRewardAssignmentMode? RewardAssignmentMode { get; set; }
        public List<ManualSetRewardPetInputDto> RewardPets { get; set; } = [];
    }
}
