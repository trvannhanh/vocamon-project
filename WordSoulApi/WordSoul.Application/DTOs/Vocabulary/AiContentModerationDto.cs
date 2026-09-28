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
    public DateTime ExpiresAtUtc { get; init; }
    public DateTime? ArchivedAtUtc { get; init; }
    public string GovernancePolicyVersion { get; init; } = string.Empty;
    public int GenerationCostTokens { get; init; }
    public string ModerationStatus { get; init; } = string.Empty;
    public int CurrentRevision { get; init; }
    public bool RightsCleared { get; init; }
    public int? ApprovedByUserId { get; init; }
    public DateTime? ReviewedAtUtc { get; init; }
    public string Origin { get; init; } = "AI_GENERATED";
    public bool IsHumanEdited { get; init; }
    public int? EditedByUserId { get; init; }
    public DateTime? EditedAtUtc { get; init; }
    public string? RejectionReason { get; init; }
    public IReadOnlyList<AiContentRevisionDto> Revisions { get; init; } = [];
}

public sealed class AiContentRevisionDto
{
    public int RevisionNumber { get; init; }
    public string Action { get; init; } = string.Empty;
    public int ActorUserId { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public bool RightsCleared { get; init; }
    public string? Reason { get; init; }
}

public sealed class EditAiContentRequestDto
{
    [Required, Range(0, int.MaxValue)]
    public int? ExpectedRevision { get; set; }

    [Required]
    public AiGeneratedVocabularyDto Content { get; set; } = new();
}

public sealed class ApproveAiContentRequestDto
{
    [Required, Range(0, int.MaxValue)]
    public int? ExpectedRevision { get; set; }
    public bool RightsCleared { get; set; }
    [MaxLength(500)]
    public string? ApprovalNotes { get; set; }
}

public sealed class RejectAiContentRequestDto
{
    [Required, Range(0, int.MaxValue)]
    public int? ExpectedRevision { get; set; }
    [Required, MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

public sealed class RefreshAiContentRequestDto
{
    [Required, Range(0, int.MaxValue)]
    public int? ExpectedRevision { get; set; }
}
