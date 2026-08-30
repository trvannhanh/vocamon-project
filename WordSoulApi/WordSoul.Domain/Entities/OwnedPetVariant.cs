namespace WordSoul.Domain.Entities;

public sealed class OwnedPetVariant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int UserOwnedPetId { get; set; }
    public Guid ClaimId { get; set; }
    public int VariantNumber { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
