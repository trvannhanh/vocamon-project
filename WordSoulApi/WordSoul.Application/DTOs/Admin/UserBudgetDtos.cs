using WordSoul.Domain.Enums;

namespace WordSoul.Application.DTOs.Admin;

public sealed record UserBudgetReservation(
    Guid LedgerId,
    long ReservedMicroUsd,
    bool WarningThresholdCrossed,
    bool IsDuplicateReplay);

public sealed record UserUsageCapabilitySnapshotDto(
    UserUsageCapability Capability,
    int DailyLimit,
    int DailyUsed,
    int DailyRemaining,
    int MonthlyRequests,
    int MonthlyCacheHits,
    long MonthlyUnits,
    long MonthlyUsedMicroUsd,
    int MonthlyBlockedCount);

public sealed record UserBudgetSnapshotDto(
    int UserId,
    string PeriodMonth,
    string TierCode,
    long EffectiveMonthlyBudgetMicroUsd,
    long MonthlyUsedMicroUsd,
    decimal UtilizationPercent,
    bool IsAiBlocked,
    string? BlockedReason,
    DateTime? BlockedUntilUtc,
    long? MonthlyBudgetMicroUsdOverride,
    int? DailyAiCoachLimitOverride,
    int? DailyPronunciationLimitOverride,
    int? DailyAiVocabLimitOverride,
    DateTime ResetAtUtc,
    IReadOnlyList<UserUsageCapabilitySnapshotDto> Capabilities);

public sealed class UpdateUserBudgetPolicyRequestDto
{
    public string TierCode { get; init; } = "Free";
    public long? MonthlyBudgetMicroUsdOverride { get; init; }
    public int? DailyAiCoachLimitOverride { get; init; }
    public int? DailyPronunciationLimitOverride { get; init; }
    public int? DailyAiVocabLimitOverride { get; init; }
    public bool IsAiBlocked { get; init; }
    public string? BlockedReason { get; init; }
    public DateTime? BlockedUntilUtc { get; init; }
}
