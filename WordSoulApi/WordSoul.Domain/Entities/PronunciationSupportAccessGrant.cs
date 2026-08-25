namespace WordSoul.Domain.Entities;

public sealed class PronunciationSupportAccessGrant
{
    public Guid Id { get; set; }
    public int SubjectUserId { get; set; }
    public int VocabularyId { get; set; }
    public required string CaseReference { get; set; }
    public required string Purpose { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}
