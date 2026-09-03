namespace WordSoul.Application.DTOs.Battle;

public sealed class BattlePetEffectDto
{
    public string EffectCode { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public int ApplicationOrder { get; set; }
}
