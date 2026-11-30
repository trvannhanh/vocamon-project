using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using WordSoul.Application.Common;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class AiUsageBudgetService(
    WordSoulDbContext dbContext,
    ITimeProvider timeProvider,
    IOptions<AiMetricsOptions> options,
    IDbTransactionLockProvider? lockProvider = null) : IAiUsageBudgetService
{
    private readonly AiMetricsOptions _options = Validate(options.Value);
    private readonly IDbTransactionLockProvider _lockProvider = lockProvider ?? new DbTransactionLockProvider();

    public Task<AiBudgetReservation> ReserveAsync(
        AiVocabularyGenerationProfile profile,
        int requestedItemCount,
        CancellationToken cancellationToken = default)
    {
        if (requestedItemCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(requestedItemCount));

        var reservedTokens = checked(requestedItemCount * _options.ReservedTokensPerItemUpperBound);
        var reservedCost = checked((long)reservedTokens * _options.MicroUsdPerToken);
        return ReserveCoreAsync(profile, requestedItemCount, reservedTokens, reservedCost, cancellationToken);
    }

    public Task<AiBudgetReservation> ReserveFixedCostAsync(
        AiVocabularyGenerationProfile profile,
        int requestedItemCount,
        long estimatedMicroUsd,
        int reservedTokens = 0,
        CancellationToken cancellationToken = default)
    {
        if (requestedItemCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(requestedItemCount));
        if (estimatedMicroUsd <= 0)
            throw new ArgumentOutOfRangeException(nameof(estimatedMicroUsd));
        if (reservedTokens < 0)
            throw new ArgumentOutOfRangeException(nameof(reservedTokens));

        return ReserveCoreAsync(profile, requestedItemCount, reservedTokens, estimatedMicroUsd, cancellationToken);
    }

    private async Task<AiBudgetReservation> ReserveCoreAsync(
        AiVocabularyGenerationProfile profile,
        int requestedItemCount,
        int reservedTokens,
        long reservedCost,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.UtcNow;
        var periodMonth = now.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        if (transaction is not null)
            await AcquireMonthlyBudgetLockAsync(periodMonth, transaction, cancellationToken);

        var currentCost = await dbContext.AiProviderUsageRecords
            .Where(record => record.PeriodMonth == periodMonth &&
                             record.Status != "BLOCKED")
            .SumAsync(record => record.Status == "RESERVED" || record.Status == "FAILED_EXCEPTION"
                ? record.ReservedMicroUsd
                : record.FinalMicroUsd, cancellationToken);
        var warningAt = _options.MonthlyBudgetMicroUsd * _options.WarningThresholdPercent / 100;
        var projectedCost = checked(currentCost + reservedCost);
        var warningAlreadyRecorded = await dbContext.AiProviderUsageRecords.AnyAsync(
            record => record.PeriodMonth == periodMonth &&
                      record.ThresholdCode == AiMetricsPolicy.BudgetWarningCode,
            cancellationToken);
        var warningCrossed = !warningAlreadyRecorded && currentCost < warningAt && projectedCost >= warningAt;

        var record = NewRecord(profile, periodMonth, requestedItemCount, reservedTokens, reservedCost, now);
        if (currentCost >= _options.MonthlyBudgetMicroUsd || projectedCost > _options.MonthlyBudgetMicroUsd)
        {
            record.Status = "BLOCKED";
            record.ThresholdCode = AiMetricsPolicy.BudgetExhaustedCode;
            record.CompletedAtUtc = now;
            dbContext.AiProviderUsageRecords.Add(record);
            await dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            throw new AiMonthlyBudgetExceededException(FirstDayOfNextMonth(now), _options.MonthlyBudgetMicroUsd);
        }

        if (warningCrossed)
            record.ThresholdCode = AiMetricsPolicy.BudgetWarningCode;
        dbContext.AiProviderUsageRecords.Add(record);
        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return new AiBudgetReservation(record.Id, reservedCost, warningCrossed);
    }

    public Task CompleteAsync(
        AiBudgetReservation reservation,
        int actualTokens,
        string status,
        CancellationToken cancellationToken = default)
    {
        var normalizedTokens = Math.Max(0, actualTokens);
        var actualCost = normalizedTokens == 0
            ? reservation.ReservedMicroUsd
            : checked((long)normalizedTokens * _options.MicroUsdPerToken);
        return CompleteCoreAsync(reservation, actualCost, normalizedTokens, status, cancellationToken);
    }

    public Task CompleteFixedCostAsync(
        AiBudgetReservation reservation,
        long actualMicroUsd,
        int actualTokens,
        string status,
        CancellationToken cancellationToken = default)
    {
        if (actualMicroUsd < 0)
            throw new ArgumentOutOfRangeException(nameof(actualMicroUsd));

        var normalizedTokens = Math.Max(0, actualTokens);
        var resolvedCost = actualMicroUsd == 0 ? reservation.ReservedMicroUsd : actualMicroUsd;
        return CompleteCoreAsync(reservation, resolvedCost, normalizedTokens, status, cancellationToken);
    }

    private async Task CompleteCoreAsync(
        AiBudgetReservation reservation,
        long resolvedMicroUsd,
        int actualTokens,
        string status,
        CancellationToken cancellationToken)
    {
        var record = await GetReservedAsync(reservation.Id, cancellationToken);
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        if (transaction is not null)
            await AcquireMonthlyBudgetLockAsync(record.PeriodMonth, transaction, cancellationToken);

        record.ActualTokens = actualTokens;
        record.FinalMicroUsd = resolvedMicroUsd;
        record.Status = status;
        record.CompletedAtUtc = timeProvider.UtcNow;
        var warningAt = _options.MonthlyBudgetMicroUsd * _options.WarningThresholdPercent / 100;
        var otherCost = await dbContext.AiProviderUsageRecords
            .Where(item => item.Id != record.Id && item.PeriodMonth == record.PeriodMonth && item.Status != "BLOCKED")
            .SumAsync(item => item.Status == "RESERVED" || item.Status == "FAILED_EXCEPTION"
                ? item.ReservedMicroUsd
                : item.FinalMicroUsd, cancellationToken);
        var warningAlreadyRecorded = await dbContext.AiProviderUsageRecords.AnyAsync(
            item => item.PeriodMonth == record.PeriodMonth &&
                    item.ThresholdCode == AiMetricsPolicy.BudgetWarningCode,
            cancellationToken);
        if (!warningAlreadyRecorded && otherCost < warningAt &&
            checked(otherCost + record.FinalMicroUsd) >= warningAt)
            record.ThresholdCode = AiMetricsPolicy.BudgetWarningCode;

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
    }

    public async Task FailAsync(
        AiBudgetReservation reservation,
        CancellationToken cancellationToken = default)
    {
        var record = await GetReservedAsync(reservation.Id, cancellationToken);
        record.FinalMicroUsd = record.ReservedMicroUsd;
        record.Status = "FAILED_EXCEPTION";
        record.CompletedAtUtc = timeProvider.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<AiProviderUsageRecord> GetReservedAsync(Guid id, CancellationToken cancellationToken) =>
        await dbContext.AiProviderUsageRecords.SingleAsync(record => record.Id == id, cancellationToken);

    private async Task AcquireMonthlyBudgetLockAsync(
        string periodMonth,
        IDbContextTransaction transaction,
        CancellationToken cancellationToken)
    {
        var acquired = await _lockProvider.AcquireLockAsync(
            dbContext,
            transaction,
            $"wordsoul:ai-monthly-budget:{periodMonth}",
            DbLockMode.Exclusive,
            timeoutSeconds: 10,
            cancellationToken);

        if (!acquired)
            throw new InvalidOperationException("Unable to acquire the monthly AI budget lock.");
    }

    private AiProviderUsageRecord NewRecord(
        AiVocabularyGenerationProfile profile,
        string periodMonth,
        int requestedItemCount,
        int reservedTokens,
        long reservedCost,
        DateTime now) => new()
    {
        PeriodMonth = periodMonth,
        ProviderCode = profile.ProviderCode,
        ModelVersion = profile.ModelVersion,
        PromptVersion = profile.PromptVersion,
        QualityPolicyVersion = profile.QualityPolicyVersion,
        PricingVersion = _options.PricingVersion,
        RequestedItemCount = requestedItemCount,
        ReservedTokens = reservedTokens,
        ReservedMicroUsd = reservedCost,
        Status = "RESERVED",
        StartedAtUtc = now
    };

    private static DateTime FirstDayOfNextMonth(DateTime now) =>
        new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);

    private static AiMetricsOptions Validate(AiMetricsOptions options)
    {
        if (options.MonthlyBudgetMicroUsd <= 0 ||
            options.WarningThresholdPercent is <= 0 or >= 100 ||
            options.ReservedTokensPerItemUpperBound < AiMetricsPolicy.MinimumReservedTokensPerItemUpperBound ||
            options.MicroUsdPerToken <= 0 ||
            options.ReasoningMicroUsdPerToken <= 0 ||
            options.ReasoningReservedTokensUpperBound <= 0 ||
            options.ImageGenerationMicroUsd <= 0 ||
            options.MusicGenerationMicroUsd <= 0 ||
            string.IsNullOrWhiteSpace(options.PricingVersion))
            throw new InvalidOperationException("AiMetrics configuration is invalid.");
        return options;
    }
}
