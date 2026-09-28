namespace WordSoul.Domain.Entities;

public sealed class AiContentRejectionBlock
{
    public long Id { get; set; }
    public Guid SourceRecordId { get; set; }
    public string NormalizedHeadword { get; set; } = string.Empty;
    public string PartOfSpeech { get; set; } = string.Empty;
    public string ReasonCode { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public string PolicyVersion { get; set; } = string.Empty;
}
