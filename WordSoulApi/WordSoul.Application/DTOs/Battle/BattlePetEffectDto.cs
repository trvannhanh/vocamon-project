namespace WordSoul.Application.DTOs.Battle;

public sealed class BattlePetEffectDto
{
    public string EffectCode { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public int ApplicationOrder { get; set; }
}

public sealed class BattleEffectBalanceDto
{
    public string PolicyVersion { get; set; } = string.Empty;
    public string MatchMode { get; set; } = string.Empty;
    public string PowerIndexFormula { get; set; } = string.Empty;
    public decimal PowerIndex { get; set; }
    public decimal MaximumPowerIndex { get; set; }
    public bool IsWithinLimit { get; set; }
    public IReadOnlyList<BattleEffectLimitDto> EffectLimits { get; set; } = [];
}

public sealed class BattleEffectLimitDto
{
    public string EffectCode { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal AppliedValue { get; set; }
    public decimal ModeMaximum { get; set; }
    public int ApplicationOrder { get; set; }
}
