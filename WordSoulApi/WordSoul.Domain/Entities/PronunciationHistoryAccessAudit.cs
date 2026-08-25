namespace WordSoul.Domain.Entities;

public sealed class PronunciationHistoryAccessAudit
{
    public long Id { get; set; }
    public Guid EventId { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public int ActorUserId { get; set; }
    public int SubjectUserId { get; set; }
    public int VocabularyId { get; set; }
    public Guid GrantId { get; set; }
    public required string ActionId { get; set; }
    public required string PermissionId { get; set; }
    public required string CaseReference { get; set; }
    public required string Purpose { get; set; }
    public required string DataProfile { get; set; }
    public required string HistoryKind { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int ReturnedCount { get; set; }
    public required string Outcome { get; set; }
    public required string PreviousEventHash { get; set; }
    public required string EventHash { get; set; }
}
