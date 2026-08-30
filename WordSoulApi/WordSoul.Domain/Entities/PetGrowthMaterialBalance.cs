namespace WordSoul.Domain.Entities;

public sealed class PetGrowthMaterialBalance
{
    public int UserId { get; set; }
    public int Quantity { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
