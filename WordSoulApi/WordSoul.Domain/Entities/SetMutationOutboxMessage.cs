using System.ComponentModel.DataAnnotations;

namespace WordSoul.Domain.Entities;

/// <summary>Consumer-neutral invalidation; contains no lesson content or learner identity.</summary>
public sealed class SetMutationOutboxMessage
{
    public Guid EventId { get; set; } = Guid.NewGuid();
    public int VocabularySetId { get; set; }
    public long ContentVersion { get; set; }
    public string ContractVersion { get; set; } = "SetMutatedIntegrationEventV1";
    public string MutationType { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CacheInvalidatedAtUtc { get; set; }
    public DateTime? M03DispatchedAtUtc { get; set; }
    public DateTime? M04DispatchedAtUtc { get; set; }
    public int DeliveryFailureCount { get; set; }
    public DateTime? RetryAtUtc { get; set; }
    [ConcurrencyCheck]
    public Guid DeliveryConcurrencyToken { get; set; } = Guid.NewGuid();
}

public sealed class SetMutationInboxClaim
{
    public Guid EventId { get; set; }
    public required string Consumer { get; set; }
    public DateTime ProcessedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Monotonic invalidation cursor; never edits pinned M03 items or M04 SRS evidence.</summary>
public sealed class SetMutationConsumerCursor
{
    public int VocabularySetId { get; set; }
    public required string Consumer { get; set; }
    public long ContentVersion { get; set; }
    public Guid LastEventId { get; set; }
    public DateTime OccurredAtUtc { get; set; }
}
