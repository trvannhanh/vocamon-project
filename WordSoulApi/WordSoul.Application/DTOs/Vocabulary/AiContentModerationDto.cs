using System.ComponentModel.DataAnnotations;

namespace WordSoul.Application.DTOs.Vocabulary;

public sealed class AiContentModerationDto
{
    public Guid Id { get; init; }
    public int RequestedByUserId { get; init; }
    public string Headword { get; init; } = string.Empty;
    public AiGeneratedVocabularyDto Content { get; init; } = new();
    public string ContractVersion { get; init; } = string.Empty;
    public string ModelName { get; init; } = string.Empty;
    public string ModelVersion { get; init; } = string.Empty;
    public string PromptTemplateId { get; init; } = string.Empty;
    public string QualityPolicyVersion { get; init; } = string.Empty;
    public DateTime GeneratedAtUtc { get; init; }
    public int GenerationCostTokens { get; init; }
    public string ModerationStatus { get; init; } = string.Empty;
    public int CurrentRevision { get; init; }
    public bool RightsCleared { get; init; }
    public int? ApprovedByUserId { get; init; }
    public DateTime? ReviewedAtUtc { get; init; }
}

public sealed class EditAiContentRequestDto
{
    [Range(0, int.MaxValue)]
    public int ExpectedRevision { get; set; }

    [Required]
    public AiGeneratedVocabularyDto Content { get; set; } = new();
}

public sealed class ApproveAiContentRequestDto
{
    [Range(0, int.MaxValue)]
    public int ExpectedRevision { get; set; }
    public bool RightsCleared { get; set; }
}

public sealed class RejectAiContentRequestDto
{
    [Range(0, int.MaxValue)]
    public int ExpectedRevision { get; set; }
}
