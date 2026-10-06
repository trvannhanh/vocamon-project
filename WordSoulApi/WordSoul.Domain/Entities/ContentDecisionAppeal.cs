namespace WordSoul.Domain.Entities;

public enum ContentAppealRecordState
{
    Submitted = 0,
    UnderReview = 1,
    EvidenceRequested = 2,
    AppealApproved = 3,
    AppealRejected = 4
}

public sealed class ContentDecisionAppeal
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AiVocabularyContentRecordId { get; set; }
    public int DecisionRevision { get; set; }
    public int OwnerUserId { get; set; }
    public int OriginalModeratorId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? RightsEvidenceId { get; set; }
    public ContentAppealRecordState State { get; set; }
    public DateTime SubmittedAtUtc { get; set; }
    public int? AssignedReviewerId { get; set; }
    public DateTime? EvidenceDueAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public string? ReviewerNotes { get; set; }
    public int Version { get; set; } = 1;
    public byte[] RowVersion { get; set; } = [];
}

public sealed class ContentDecisionAppealEvent
{
    public long Id { get; set; }
    public Guid AppealId { get; set; }
    public Guid? OperationId { get; set; }
    public string Action { get; set; } = string.Empty;
    public ContentAppealRecordState? PreviousState { get; set; }
    public ContentAppealRecordState ResultState { get; set; }
    public int ActorUserId { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public string? Detail { get; set; }
    public string PolicyVersion { get; set; } = string.Empty;
}
