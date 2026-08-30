using System.ComponentModel.DataAnnotations;

namespace WordSoul.Domain.Entities;

/// <summary>Per-user concurrency boundary for collection preferences.</summary>
public sealed class PetCollectionState
{
    public int UserId { get; set; }
    public long Revision { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    [Timestamp] public byte[] RowVersion { get; set; } = [];
}
