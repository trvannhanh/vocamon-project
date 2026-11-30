using WordSoul.Application.DTOs.Vocabulary;

namespace WordSoul.Application.Interfaces.Services;

public interface IAiMetricsService
{
    Task<AiQualityCostMetricsDto> GetAsync(
        DateTime periodStartUtc,
        DateTime periodEndUtc,
        CancellationToken cancellationToken = default);
}

public interface IAiUsageBudgetService
{
    Task<AiBudgetReservation> ReserveAsync(
        AiVocabularyGenerationProfile profile,
        int requestedItemCount,
        CancellationToken cancellationToken = default);

    Task<AiBudgetReservation> ReserveFixedCostAsync(
        AiVocabularyGenerationProfile profile,
        int requestedItemCount,
        long estimatedMicroUsd,
        int reservedTokens = 0,
        CancellationToken cancellationToken = default);

    Task CompleteAsync(
        AiBudgetReservation reservation,
        int actualTokens,
        string status,
        CancellationToken cancellationToken = default);

    Task CompleteFixedCostAsync(
        AiBudgetReservation reservation,
        long actualMicroUsd,
        int actualTokens,
        string status,
        CancellationToken cancellationToken = default);

    Task FailAsync(
        AiBudgetReservation reservation,
        CancellationToken cancellationToken = default);
}
