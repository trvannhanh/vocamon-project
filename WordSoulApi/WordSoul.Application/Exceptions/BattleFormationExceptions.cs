using WordSoul.Domain.Enums;

namespace WordSoul.Application.Exceptions;

public sealed class BattleFormationException(
    string code,
    string message,
    BattleType mode,
    IReadOnlyList<int>? invalidCatalogPetIds = null)
    : WordSoulException(message)
{
    public override string Code { get; } = code;
    public BattleType Mode { get; } = mode;
    public int RequiredPetCount { get; } = 3;
    public IReadOnlyList<int> InvalidCatalogPetIds { get; } = invalidCatalogPetIds ?? [];
}
