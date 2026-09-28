using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities;

public class AiVocabularyContentRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int RequestedByUserId { get; set; }
    public string RequestItemId { get; set; } = string.Empty;
    public string Headword { get; set; } = string.Empty;
    public string PartOfSpeech { get; set; } = string.Empty;
    public string OriginalContentJson { get; set; } = string.Empty;
    public string CurrentContentJson { get; set; } = string.Empty;
    public string OriginalContentSha256 { get; set; } = string.Empty;
    public string CurrentContentSha256 { get; set; } = string.Empty;
    public string ContractVersion { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public string ModelVersion { get; set; } = string.Empty;
    public string PromptTemplateId { get; set; } = string.Empty;
    public string QualityPolicyVersion { get; set; } = string.Empty;
    public DateTime GeneratedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ArchivedAtUtc { get; set; }
    public int GenerationCostTokens { get; set; }
    public AiContentModerationStatus ModerationStatus { get; set; } = AiContentModerationStatus.PendingReview;
    public int CurrentRevision { get; set; }
    public bool RightsCleared { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public int? VocabularyId { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public List<AiVocabularyContentRevision> Revisions { get; set; } = [];
}
