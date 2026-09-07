namespace WordSoul.Application.DTOs.Battle;

public sealed class BattleQuestionSetDto
{
    public string ContractVersion { get; init; } = string.Empty;
    public string ContentVersion { get; init; } = string.Empty;
    public string GradingPolicyVersion { get; init; } = string.Empty;
    public PveQuestionScopeDto? PveScope { get; init; }
    public IReadOnlyList<BattleQuestionItemDto> Items { get; init; } = [];
}

public sealed class PveQuestionScopeDto
{
    public string PolicyVersion { get; init; } = string.Empty;
    public string ThemeCode { get; init; } = string.Empty;
    public string DifficultyCode { get; init; } = string.Empty;
    public string FallbackPolicyCode { get; init; } = string.Empty;
    public int LearnedItemCount { get; init; }
    public int UnlearnedItemCount { get; init; }
}

public sealed class BattleQuestionItemDto
{
    public int VocabularyId { get; init; }
    public string Word { get; init; } = string.Empty;
    public string CorrectAnswer { get; init; } = string.Empty;
    public string? Pronunciation { get; init; }
    public string DifficultyCode { get; init; } = string.Empty;
    public string QuestionType { get; init; } = string.Empty;
    public string ContentRevision { get; init; } = string.Empty;
    public bool IsPublished { get; init; }
    public string SelectionSource { get; init; } = string.Empty;
}
