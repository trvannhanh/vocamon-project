namespace WordSoul.Application.DTOs.AnswerRecord;

public sealed class AppliedLearningPetEffectDto
{
    public string EffectCode { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public int ApplicationOrder { get; set; }
}
