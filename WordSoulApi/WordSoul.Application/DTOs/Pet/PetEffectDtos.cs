using System.ComponentModel.DataAnnotations;

namespace WordSoul.Application.DTOs.Pet;

public sealed class PetEffectDefinitionDto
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
}

public class UpsertPetEffectDefinitionDto
{
    [Required, MaxLength(50)] public string Code { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string DisplayName { get; set; } = string.Empty;
    [MaxLength(500)] public string Description { get; set; } = string.Empty;
    [Required, MaxLength(10)] public string ConsumerModule { get; set; } = string.Empty;
    [Required, MaxLength(30)] public string Unit { get; set; } = string.Empty;
    public decimal MinimumValue { get; set; }
    public decimal MaximumValue { get; set; }
    [Range(1, 10_000)] public int ApplicationOrder { get; set; }
    [Required, MaxLength(30)] public string MissingBehavior { get; set; } = string.Empty;
    public decimal? MissingValue { get; set; }
}
