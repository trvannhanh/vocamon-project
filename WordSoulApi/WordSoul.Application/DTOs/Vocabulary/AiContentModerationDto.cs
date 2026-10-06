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
    public string VersionDigest { get; init; } = string.Empty;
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
    public string DecisionCategory { get; init; } = "OTHER";
}

public sealed class EditAiContentRequestDto
{
    [Required, Range(0, int.MaxValue)]
    public int? ExpectedRevision { get; set; }

    [Required, StringLength(64, MinimumLength = 64)]
    public string ExpectedVersionDigest { get; set; } = string.Empty;

    [StringLength(64)]
    public string? EditLeaseToken { get; set; }

    public Guid? RebaseConflictId { get; set; }

    [StringLength(64, MinimumLength = 64)]
    public string? RebaseFromVersionDigest { get; set; }

    [Required]
    public AiGeneratedVocabularyDto Content { get; set; } = new();
}

public sealed class ApproveAiContentRequestDto
{
    [Required, Range(0, int.MaxValue)]
    public int? ExpectedRevision { get; set; }
    [Required, StringLength(64, MinimumLength = 64)]
    public string ExpectedVersionDigest { get; set; } = string.Empty;
    [StringLength(64)]
    public string? EditLeaseToken { get; set; }
    public bool RightsCleared { get; set; }
    [MaxLength(500)]
    public string? ApprovalNotes { get; set; }
}

public sealed class RejectAiContentRequestDto
{
    [Required, Range(0, int.MaxValue)]
    public int? ExpectedRevision { get; set; }
    [Required, StringLength(64, MinimumLength = 64)]
    public string ExpectedVersionDigest { get; set; } = string.Empty;
    [StringLength(64)]
    public string? EditLeaseToken { get; set; }
    [Required, MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
    [Required, RegularExpression("^(OTHER|COPYRIGHT|PEDAGOGY|SAFETY)$")]
    public string DecisionCategory { get; set; } = "OTHER";
}

public sealed class RefreshAiContentRequestDto
{
    [Required, Range(0, int.MaxValue)]
    public int? ExpectedRevision { get; set; }
    [Required, StringLength(64, MinimumLength = 64)]
    public string ExpectedVersionDigest { get; set; } = string.Empty;
    [StringLength(64)]
    public string? EditLeaseToken { get; set; }
}

public sealed record AiContentMutationContext(
    int ExpectedRevision,
    string ExpectedVersionDigest,
    string? EditLeaseToken,
    Guid? RebaseConflictId = null,
    string? RebaseFromVersionDigest = null);

public sealed class AiContentStructuralDiffFieldDto
{
    public string Field { get; init; } = string.Empty;
    public string? BaseValue { get; init; }
    public string? CurrentValue { get; init; }
    public string? AttemptedValue { get; init; }
    public string Kind { get; init; } = string.Empty;
}

public sealed class AiContentConcurrencyConflictDto
{
    public Guid ConflictId { get; init; }
    public Guid RecordId { get; init; }
    public string AttemptedVersionDigest { get; init; } = string.Empty;
    public string CurrentVersionDigest { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public IReadOnlyList<AiContentStructuralDiffFieldDto> Fields { get; init; } = [];
    public AiContentModerationDto Current { get; init; } = new();
}

public sealed class AiContentCollaborationSnapshotDto
{
    public Guid RecordId { get; init; }
    public bool CollaborationAvailable { get; init; }
    public bool CanEdit { get; init; }
    public bool IsLeaseOwner { get; init; }
    public string? LeaseToken { get; init; }
    public int? EditorUserId { get; init; }
    public string? EditorDisplayName { get; init; }
    public DateTime? IssuedAtUtc { get; init; }
    public DateTime? ExpiresAtUtc { get; init; }
    public string? WarningCode { get; init; }
}

public sealed class AiContentLeaseRequestDto
{
    [StringLength(64)]
    public string? LeaseToken { get; set; }
}

public sealed class ForceReleaseAiContentLeaseRequestDto
{
    [Required, MinLength(10), MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}
