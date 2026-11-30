namespace WordSoul.Application.DTOs.Pet;

public sealed record PetGrantResult(
    bool AlreadyOwned,
    bool IsSuccess,
    string OutcomeCode,
    Guid? DuplicateClaimId,
    string? DuplicatePolicyVersion,
    IReadOnlyList<string> DuplicateActions);

public sealed class ResolvePetDuplicateDto
{
    public Guid ResolutionOperationId { get; set; }
    public string Action { get; set; } = string.Empty;
}

public sealed record PetDuplicateResolutionResult(
    Guid ClaimId,
    Guid ResolutionOperationId,
    string Action,
    string UnitCode,
    int Amount,
    int BeforeValue,
    int AfterValue,
    int? StarLevelBefore,
    int? StarLevelAfter,
    string PolicyVersion,
    DateTime ResolvedAtUtc);

public sealed record EffortCompensationResultDto(
    int MaterialEarned,
    int CurrentMaterialBalance,
    double NextPityCatchBonus,
    bool CappedByDailyLimit);
