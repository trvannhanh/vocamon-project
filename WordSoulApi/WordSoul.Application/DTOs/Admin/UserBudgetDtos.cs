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

public sealed record UserBudgetCapabilityAggregateDto(
    UserUsageCapability Capability,
    int RequestCount,
    int CacheHitCount,
    long TotalUnits,
    long UsedMicroUsd,
    int BlockedCount);

public sealed record UserBudgetTierAggregateDto(
    string TierCode,
    int UserCount,
    long UsedMicroUsd);

public sealed record TopUserBudgetUsageDto(
    int UserId,
    string? Username,
    string Email,
    string TierCode,
    long EffectiveMonthlyBudgetMicroUsd,
    long MonthlyUsedMicroUsd,
    decimal UtilizationPercent,
    bool IsAiBlocked);

public sealed record UserBudgetOverviewDto(
    string PeriodMonth,
    long SystemMonthlyBudgetMicroUsd,
    long TotalUsersMonthlyUsedMicroUsd,
    int TotalRequests,
    int TotalCacheHits,
    int TotalBlockedRequests,
    int WarningUsersCount,
    int BlockedUsersCount,
    IReadOnlyList<UserBudgetCapabilityAggregateDto> ByCapability,
    IReadOnlyList<UserBudgetTierAggregateDto> ByTier,
    IReadOnlyList<TopUserBudgetUsageDto> TopUsers);

public sealed record UserBudgetListItemDto(
    int UserId,
    string? Username,
    string Email,
    string Role,
    string TierCode,
    long EffectiveMonthlyBudgetMicroUsd,
    long MonthlyUsedMicroUsd,
    decimal UtilizationPercent,
    int TotalRequests,
    int BlockedCount,
    bool IsAiBlocked,
    DateTime? BlockedUntilUtc);

public sealed record PagedUserBudgetListDto(
    int TotalCount,
    int Page,
    int PageSize,
    IReadOnlyList<UserBudgetListItemDto> Items);

public sealed record UserUsageLedgerItemDto(
    Guid Id,
    string PeriodMonth,
    DateTime UsageDateUtc,
    UserUsageCapability Capability,
    string OperationId,
    string ProviderCode,
    string ModelVersion,
    int Units,
    long ReservedMicroUsd,
    long FinalMicroUsd,
    bool CacheHit,
    UserUsageEntryStatus Status,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc);

public sealed record UserBudgetDetailDto(
    UserBudgetSnapshotDto Snapshot,
    string? Username,
    string Email,
    int TotalLedgerCount,
    int Page,
    int PageSize,
    IReadOnlyList<UserUsageLedgerItemDto> LedgerEntries);

public sealed class GrantUserBudgetBonusRequestDto
{
    public long BonusMicroUsd { get; init; }
    public string? Reason { get; init; }
}

public sealed record UserBudgetTierConfigDto(
    string TierCode,
    long MonthlyBudgetMicroUsd,
    int DailyAiCoachLimit,
    int DailyPronunciationLimit,
    int DailyAiVocabLimit,
    int DailyAiMediaLimit);

public sealed class UpdateUserBudgetTiersRequestDto
{
    public List<UserBudgetTierConfigDto> Tiers { get; init; } = [];
}
