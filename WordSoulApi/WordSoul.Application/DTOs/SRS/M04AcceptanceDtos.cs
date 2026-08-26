using WordSoul.Application.Services.SRS;

namespace WordSoul.Application.DTOs.SRS;

public sealed record ReviewQueueHandoffSnapshot(
    Guid HandoffToken,
    int UserId,
    DateTime CreatedAtUtc,
    DateTime ReservationExpiresAtUtc,
    IReadOnlyList<VocabularyDueDto> Items);

public sealed record ReviewScheduleChangedSignal(
    Guid EventId,
    int UserId,
    DateTime SnapshotCreatedAtUtc,
    int CurrentDueCount,
    int OverdueCount,
    DateTime? NextDueAtUtc);

public sealed record ReviewScheduleSignalDecision(
    string Disposition,
    string DeduplicationKey,
    bool ActivateSnapshot,
    bool CancelPendingReminders);

public sealed record SrsPolicyRecoveryDecision(
    string Disposition,
    string ReasonCode,
    string? AlertCode,
    bool PreserveHistory,
    SrsAlgorithmSettings? EffectiveSettings);
