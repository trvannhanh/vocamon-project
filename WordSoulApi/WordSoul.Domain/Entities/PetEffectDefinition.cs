namespace WordSoul.Domain.Entities;

/// <summary>
/// Consumer-neutral definition of a pet effect. Assignment, combination and
/// effective versions are intentionally owned by later M06 tasks.
/// </summary>
public sealed class PetEffectDefinition
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ConsumerModule { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal MinimumValue { get; set; }
    public decimal MaximumValue { get; set; }
    public int ApplicationOrder { get; set; }
    public string MissingBehavior { get; set; } = string.Empty;
    public decimal? MissingValue { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
