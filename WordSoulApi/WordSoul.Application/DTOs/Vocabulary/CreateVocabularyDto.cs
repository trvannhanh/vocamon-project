using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.DTOs.Vocabulary
{
    public class CreateVocabularyDto
    {
        [Required(ErrorMessage = "Word is required")]
        public required string Word { get; set; }

        [Required(ErrorMessage = "Meaning is required")]
        public required string Meaning { get; set; }
        public string? Pronunciation { get; set; } // e.g., "/wɜːrd/"

        [Required(ErrorMessage = "Part of speech is required")]
        public PartOfSpeech PartOfSpeech { get; set; }
        public CEFRLevel CEFRLevel { get; set; } // Common European Framework of Reference for Languages level
        public string? Description { get; set; } // e.g., "A word used to describe something", "An action or state of being"
        public string? ExampleSentence { get; set; }
        public IFormFile? ImageFile { get; set; }
        public string? PronunciationUrl { get; set; }
        [Range(0, 100)]
        public decimal QualityScore { get; set; }
        public bool RightsCleared { get; set; }
    }

    public class CreateVocabularyInSetDto
    {
        [Required(ErrorMessage = "Word is required")]
        public required string Word { get; set; }

        [Required(ErrorMessage = "Meaning is required")]
        public required string Meaning { get; set; }
        public string? Pronunciation { get; set; } // e.g., "/wɜːrd/"

        [Required(ErrorMessage = "Part of speech is required")]
        public PartOfSpeech PartOfSpeech { get; set; }
        public CEFRLevel CEFRLevel { get; set; } // Common European Framework of Reference for Languages level
        public string? Description { get; set; } // e.g., "A word used to describe something", "An action or state of being"
        public string? ExampleSentence { get; set; }
        public IFormFile? ImageFile { get; set; }
        public string? PronunciationUrl { get; set; }
    }

    /// <summary>
    /// DTO dùng cho Admin cập nhật toàn bộ thông tin một từ vựng trong bộ (Admin full update).
    /// Khác với UpdateVocabularyInSetDto trong namespace VocabularySet (User override fields).
    /// </summary>
    public class AdminUpdateVocabularyInSetDto
    {
        [Required(ErrorMessage = "Word is required")]
        public required string Word { get; set; }

        [Required(ErrorMessage = "Meaning is required")]
        public required string Meaning { get; set; }
        public string? Pronunciation { get; set; } // e.g., "/wɜːrd/"

        [Required(ErrorMessage = "Part of speech is required")]
        public PartOfSpeech PartOfSpeech { get; set; }
        public CEFRLevel CEFRLevel { get; set; } // Common European Framework of Reference for Languages level
        public string? Description { get; set; } // e.g., "A word used to describe something", "An action or state of being"
        public string? ExampleSentence { get; set; }
        public IFormFile? ImageFile { get; set; }
        public string? PronunciationUrl { get; set; }
    }

}
