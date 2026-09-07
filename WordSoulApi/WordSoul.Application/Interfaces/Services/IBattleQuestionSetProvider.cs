using WordSoul.Application.DTOs.Battle;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Interfaces.Services;

public interface IBattleQuestionSetProvider
{
    Task<BattleQuestionSetDto> CreatePveSetAsync(
        int userId,
        VocabularySetTheme theme,
        CEFRLevel difficulty,
        int requiredCount,
        CancellationToken ct = default);

    Task<BattleQuestionSetDto> CreatePvpSetAsync(
        int challengerUserId,
        int opponentUserId,
        int requiredCount,
        CancellationToken ct = default);
}
