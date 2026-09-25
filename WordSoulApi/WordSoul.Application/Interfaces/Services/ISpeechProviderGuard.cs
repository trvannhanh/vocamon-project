namespace WordSoul.Application.Interfaces.Services;

public enum SpeechCapability
{
    Tts,
    Pronunciation
}

public sealed record SpeechAdmission(bool Allowed, string? FailureCode = null);

public enum SpeechBudgetReservationStatus
{
    Allowed,
    WarningThresholdReached,
    Exhausted
}

public sealed record SpeechBudgetReservation(
    SpeechBudgetReservationStatus Status,
    long UsedMicroUsd,
    long MonthlyBudgetMicroUsd);

public interface ISpeechMonthlyBudgetStore
{
    Task<SpeechBudgetReservation> TryReserveAsync(
        SpeechCapability capability,
        long estimatedCostMicroUsd,
        long monthlyBudgetMicroUsd,
        int warningThresholdPercent,
        DateTime utcNow,
        CancellationToken cancellationToken = default);
}

public interface ISpeechProviderGuard
{
    Task<SpeechAdmission> TryAcquireAsync(
        SpeechCapability capability,
        long billableUnits,
        CancellationToken cancellationToken = default);

    void ReportSuccess(SpeechCapability capability);
    void ReportFailure(SpeechCapability capability);
}
