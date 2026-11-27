using System.ComponentModel.DataAnnotations;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.DTOs.Vocabulary;

public enum BulkVocabularyDuplicateStrategy
{
    Skip = 0,
    Update = 1,
    Fail = 2
}

public sealed class BulkVocabularyItemDto
{
    [Required]
    public string Word { get; set; } = string.Empty;

    [Required]
    public string Meaning { get; set; } = string.Empty;

    public string? Pronunciation { get; set; }
    public PartOfSpeech PartOfSpeech { get; set; } = PartOfSpeech.Noun;
    public CEFRLevel CEFRLevel { get; set; } = CEFRLevel.A1;
    public string? Description { get; set; }
    public string? ExampleSentence { get; set; }
    public string? ImageUrl { get; set; }
    public string? PronunciationUrl { get; set; }

    [Range(0, 100)]
    public decimal QualityScore { get; set; } = 80m;

    public bool RightsCleared { get; set; } = true;
    public bool MarkPublished { get; set; }
}

public sealed class BulkCreateVocabulariesRequestDto
{
    [Required]
    public List<BulkVocabularyItemDto> Items { get; set; } = [];

    public BulkVocabularyDuplicateStrategy DuplicateStrategy { get; set; } = BulkVocabularyDuplicateStrategy.Skip;
    public int? AttachToSetId { get; set; }
    public bool DryRun { get; set; }
}

public sealed class BatchSetVocabulariesDto
{
    [Required]
    public List<int> VocabularyIds { get; set; } = [];

    public string Action { get; set; } = "Add"; // Add | Remove
    public bool DryRun { get; set; }
}

public sealed class BatchSetVocabulariesResultDto
{
    public int SetId { get; set; }
    public bool DryRun { get; set; }
    public string Action { get; set; } = "Add";
    public int AppliedCount { get; set; }
    public int SkippedCount { get; set; }
    public List<int> NotFoundVocabularyIds { get; set; } = [];
    public List<int> RetiredVocabularyIds { get; set; } = [];
}
