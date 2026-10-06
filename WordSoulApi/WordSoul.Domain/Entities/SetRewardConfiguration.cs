namespace WordSoul.Domain.Entities;

public sealed class SetRewardConfiguration
{
    public int VocabularySetId { get; set; }
    public VocabularySet? VocabularySet { get; set; }
    public int Version { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class SetRewardConfigurationMutation
{
    public Guid OperationId { get; set; }
    public int VocabularySetId { get; set; }
    public string Action { get; set; } = string.Empty;
    public int PetId { get; set; }
    public string PayloadFingerprint { get; set; } = string.Empty;
    public int PreviousVersion { get; set; }
    public int ResultVersion { get; set; }
    public double? PreviousDropRate { get; set; }
    public double? ResultDropRate { get; set; }
    public bool ConfirmHighImpactChange { get; set; }
    public int ActorUserId { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public string PolicyVersion { get; set; } = string.Empty;
}
