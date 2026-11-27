using System.ComponentModel.DataAnnotations;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.DTOs.Gym
{
    public class GymUpdateDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int XpThreshold { get; set; }
        public int AiReactionTimeMs { get; set; }
        /// <summary>Bot hit-rate (0.0 – 1.0). Applied to all pets in the gym.</summary>
        public double BotAccuracy { get; set; } = 0.6;

        // Extended optional fields for full Admin editing
        public string? Title { get; set; }
        public string? BadgeName { get; set; }
        public string? AvatarUrl { get; set; }
        public string? BadgeImageUrl { get; set; }
        public VocabularySetTheme? Theme { get; set; }
        public CEFRLevel? RequiredCefrLevel { get; set; }
        public int? GymOrder { get; set; }
        public int? VocabThreshold { get; set; }
        public int? RequiredLevel { get; set; }
        public int? RequiredSrsMasteredWords { get; set; }
        public string? RequiredMemoryState { get; set; }
        public int? XpReward { get; set; }
        public int? QuestionCount { get; set; }
        public int? CooldownHours { get; set; }
        public bool? IsActive { get; set; }
    }

    public sealed class RoomDependencyUpdateDto
    {
        public int? PrerequisiteRoomId { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class GymLeaderPetSlotDto
    {
        [Range(0, 2)]
        public int SlotIndex { get; set; }
        public int? PetId { get; set; }
        public string? PetName { get; set; }
        [MaxLength(100)]
        public string? Nickname { get; set; }
        [Range(0.1, 1.0)]
        public double BotAccuracy { get; set; } = 0.6;
        [Range(500, 30000)]
        public int BotAvgResponseMs { get; set; } = 5000;
        [Range(1, 100)]
        public int Level { get; set; } = 10;
    }

    public class AdminCreateGymDto
    {
        [Range(1, 1000)]
        public int GymOrder { get; set; }
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        [Required, MaxLength(200)]
        public string Title { get; set; } = string.Empty;
        [Required, MaxLength(500)]
        public string Description { get; set; } = string.Empty;
        [Required, MaxLength(100)]
        public string BadgeName { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public string? BadgeImageUrl { get; set; }
        public VocabularySetTheme Theme { get; set; } = VocabularySetTheme.DailyLife;
        public CEFRLevel RequiredCefrLevel { get; set; } = CEFRLevel.A1;
        public int XpThreshold { get; set; }
        public int VocabThreshold { get; set; }
        public int RequiredLevel { get; set; } = 1;
        public int RequiredSrsMasteredWords { get; set; }
        public int? PrerequisiteGymLeaderId { get; set; }
        public bool IsActive { get; set; }
        [MaxLength(20)]
        public string RequiredMemoryState { get; set; } = "Learning";
        public int XpReward { get; set; } = 200;
        [Range(1, 50)]
        public int QuestionCount { get; set; } = 15;
        [Range(0, 168)]
        public int CooldownHours { get; set; } = 12;
        public List<GymLeaderPetSlotDto> Pets { get; set; } = [];
    }

    public sealed class BulkGymItemDto : AdminCreateGymDto
    {
        public int? PrerequisiteGymOrder { get; set; }
        public string? PrerequisiteGymName { get; set; }
    }

    public sealed class BulkCreateGymsRequestDto
    {
        [Required]
        public List<BulkGymItemDto> Gyms { get; set; } = [];
        public bool DryRun { get; set; }
    }

    public sealed class UpdateGymPetsDto
    {
        [Required]
        public List<GymLeaderPetSlotDto> Pets { get; set; } = [];
        public bool? ActivateIfReady { get; set; }
    }
}
