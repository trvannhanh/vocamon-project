using System.ComponentModel.DataAnnotations;
using WordSoul.Domain.Entities;

namespace WordSoul.Application.DTOs.VocabularySet;

public sealed class SubmitContentDecisionAppealRequestDto
{
    [Required, MinLength(30), MaxLength(2000)]
    public string Reason { get; set; } = string.Empty;
    [MaxLength(200)]
    public string? RightsEvidenceId { get; set; }
}

public sealed class AssignContentDecisionAppealRequestDto
{
    [Range(1, int.MaxValue)]
    public int ReviewerUserId { get; set; }
    [Range(1, int.MaxValue)]
    public int ExpectedVersion { get; set; }
}

public enum ContentDecisionAppealResolution
{
    Unknown = 0,
    RequestEvidence,
    Approve,
    Reject
}

public sealed class DecideContentDecisionAppealRequestDto
{
    public ContentDecisionAppealResolution Resolution { get; set; }
    [Required, MinLength(20), MaxLength(2000)]
    public string ReviewerNotes { get; set; } = string.Empty;
    [Range(1, int.MaxValue)]
    public int ExpectedVersion { get; set; }
}

public sealed class ProvideContentDecisionAppealEvidenceRequestDto
{
    public Guid OperationId { get; set; }
    [Required, MaxLength(200)]
    public string EvidenceId { get; set; } = string.Empty;
    [Range(1, int.MaxValue)]
    public int ExpectedVersion { get; set; }
}

public sealed record ContentDecisionAppealDto(
    Guid Id,
    Guid AiVocabularyContentRecordId,
    int DecisionRevision,
    int OwnerUserId,
    int OriginalModeratorId,
    ContentAppealRecordState State,
    DateTime SubmittedAtUtc,
    int? AssignedReviewerId,
    DateTime? EvidenceDueAtUtc,
    DateTime? ResolvedAtUtc,
    string Reason,
    string? RightsEvidenceId,
    string? ReviewerNotes,
    int Version);
