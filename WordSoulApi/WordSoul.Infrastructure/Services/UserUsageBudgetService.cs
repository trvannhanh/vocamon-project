using System.Data;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using WordSoul.Application.Common;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.Admin;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class UserUsageBudgetService(
    WordSoulDbContext dbContext,
    ITimeProvider timeProvider,
    IOptions<UserBudgetOptions> options,
    IDbTransactionLockProvider? lockProvider = null) : IUserUsageBudgetService
{
    private readonly UserBudgetOptions _options = Validate(options.Value);
    private readonly IDbTransactionLockProvider _lockProvider = lockProvider ?? new DbTransactionLockProvider();

    public async Task<UserBudgetReservation> ReserveAsync(
        int userId,
        UserUsageCapability capability,
        string operationId,
        string providerCode,
        string modelVersion,
        int estimatedUnits,
        long estimatedMicroUsd,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
        if (string.IsNullOrWhiteSpace(operationId)) throw new ArgumentException("OperationId is required.", nameof(operationId));
        if (estimatedUnits < 0) throw new ArgumentOutOfRangeException(nameof(estimatedUnits));
        if (estimatedMicroUsd < 0) throw new ArgumentOutOfRangeException(nameof(estimatedMicroUsd));

        var normalizedOpId = operationId.Trim();
        var now = timeProvider.UtcNow;
        var periodMonth = now.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var todayUtc = now.Date;

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        if (transaction is not null)
            await AcquireUserBudgetLockAsync(userId, periodMonth, transaction, cancellationToken);

        var existing = await dbContext.UserUsageLedgerEntries
            .FirstOrDefaultAsync(e =>
                e.UserId == userId &&
                e.Capability == capability &&
                e.OperationId == normalizedOpId,
                cancellationToken);
        if (existing is not null)
        {
            if (existing.Status == UserUsageEntryStatus.Blocked)
            {
                if (transaction is not null) await transaction.CommitAsync(cancellationToken);
                throw new UserBudgetExceededException(
                    ErrorCodes.UserBudgetExceeded,
                    "User AI/Speech budget limit exceeded.",
                    FirstDayOfNextMonthUtc(now));
            }

            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return new UserBudgetReservation(
                existing.Id,
                existing.ReservedMicroUsd,
                WarningThresholdCrossed: false,
                IsDuplicateReplay: true);
        }

        await ReleaseExpiredForUserInternalAsync(userId, periodMonth, now, cancellationToken);

        var tiers = await UserBudgetTierResolver.LoadTiersAsync(dbContext, _options, cancellationToken);
        var profile = await dbContext.UserBudgetProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var tierCode = profile?.TierCode ?? "Free";
        var tier = UserBudgetTierResolver.ResolveTier(tiers, tierCode);
        var summaries = await dbContext.UserMonthlyUsageSummaries
            .Where(s => s.UserId == userId && s.PeriodMonth == periodMonth)
            .ToListAsync(cancellationToken);
        var summary = summaries.FirstOrDefault(s => s.Capability == capability);

        if (profile is not null && profile.IsAiBlocked &&
            (profile.BlockedUntilUtc is null || profile.BlockedUntilUtc > now))
        {
            await PersistBlockedAsync(
                userId, periodMonth, todayUtc, capability, normalizedOpId, providerCode, modelVersion,
                summary, now, cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            throw new UserBudgetExceededException(
                ErrorCodes.UserAiBlocked,
                profile.BlockedReason ?? "AI and speech capabilities are temporarily blocked for this account.",
                profile.BlockedUntilUtc ?? FirstDayOfNextMonthUtc(now));
        }

        var dailyLimit = ResolveDailyLimit(capability, profile, tier);
        var dailyUsed = await dbContext.UserUsageLedgerEntries
            .CountAsync(e =>
                e.UserId == userId &&
                e.UsageDateUtc == todayUtc &&
                e.Capability == capability &&
                (e.Status == UserUsageEntryStatus.Reserved || e.Status == UserUsageEntryStatus.Succeeded),
                cancellationToken);

        if (dailyUsed >= dailyLimit)
        {
            await PersistBlockedAsync(
                userId, periodMonth, todayUtc, capability, normalizedOpId, providerCode, modelVersion,
                summary, now, cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            throw new UserBudgetExceededException(
                ErrorCodes.UserDailyQuotaExceeded,
                $"Daily quota ({dailyLimit}) reached for {capability}.",
                todayUtc.AddDays(1),
                dailyLimit: dailyLimit);
        }

        var effectiveMonthlyBudget = profile?.MonthlyBudgetMicroUsdOverride ?? tier.MonthlyBudgetMicroUsd;
        var currentMonthlyUsed = summaries.Sum(s => s.UsedMicroUsd);
        var projectedMonthlyUsed = checked(currentMonthlyUsed + estimatedMicroUsd);

        if (effectiveMonthlyBudget == 0 ||
            (estimatedMicroUsd > 0 && projectedMonthlyUsed > effectiveMonthlyBudget))
        {
            await PersistBlockedAsync(
                userId, periodMonth, todayUtc, capability, normalizedOpId, providerCode, modelVersion,
                summary, now, cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            throw new UserBudgetExceededException(
                ErrorCodes.UserBudgetExceeded,
                "Monthly user AI/Speech budget limit reached.",
                FirstDayOfNextMonthUtc(now),
                limitMicroUsd: effectiveMonthlyBudget);
        }

        var warningAt = effectiveMonthlyBudget * _options.WarningThresholdPercent / 100;
        var warningCrossed = effectiveMonthlyBudget > 0 &&
            currentMonthlyUsed < warningAt &&
            projectedMonthlyUsed >= warningAt;

        var entry = new UserUsageLedgerEntry
        {
            UserId = userId,
            PeriodMonth = periodMonth,
            UsageDateUtc = todayUtc,
            Capability = capability,
            OperationId = normalizedOpId,
            ProviderCode = TrimTo(providerCode, 40),
            ModelVersion = TrimTo(modelVersion, 100),
            Units = estimatedUnits,
            ReservedMicroUsd = estimatedMicroUsd,
            FinalMicroUsd = 0,
            Status = UserUsageEntryStatus.Reserved,
            CreatedAtUtc = now
        };
        dbContext.UserUsageLedgerEntries.Add(entry);

        if (summary is null)
        {
            summary = new UserMonthlyUsageSummary
            {
                UserId = userId,
                PeriodMonth = periodMonth,
                Capability = capability,
                RequestCount = 1,
                UsedMicroUsd = estimatedMicroUsd,
                LastUsedAtUtc = now
            };
            dbContext.UserMonthlyUsageSummaries.Add(summary);
        }
        else
        {
            summary.RequestCount += 1;
            summary.UsedMicroUsd = checked(summary.UsedMicroUsd + estimatedMicroUsd);
            summary.LastUsedAtUtc = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);

        return new UserBudgetReservation(
            entry.Id,
            estimatedMicroUsd,
            warningCrossed,
            IsDuplicateReplay: false);
    }

    public async Task CompleteAsync(
        Guid ledgerId,
        int actualUnits,
        long actualMicroUsd,
        bool cacheHit = false,
        CancellationToken cancellationToken = default)
    {
        if (actualUnits < 0) throw new ArgumentOutOfRangeException(nameof(actualUnits));
        if (actualMicroUsd < 0) throw new ArgumentOutOfRangeException(nameof(actualMicroUsd));

        var lookup = await dbContext.UserUsageLedgerEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == ledgerId, cancellationToken)
            ?? throw new KeyNotFoundException($"Usage ledger entry {ledgerId} not found.");

        var now = timeProvider.UtcNow;
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        if (transaction is not null)
            await AcquireUserBudgetLockAsync(lookup.UserId, lookup.PeriodMonth, transaction, cancellationToken);

        var entry = await dbContext.UserUsageLedgerEntries
            .SingleAsync(e => e.Id == ledgerId, cancellationToken);
        if (entry.Status != UserUsageEntryStatus.Reserved)
        {
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return;
        }

        var resolvedMicroUsd = cacheHit ? 0 : actualMicroUsd;
        var summary = await dbContext.UserMonthlyUsageSummaries.SingleOrDefaultAsync(s =>
            s.UserId == entry.UserId &&
            s.PeriodMonth == entry.PeriodMonth &&
            s.Capability == entry.Capability,
            cancellationToken);

        if (summary is not null)
        {
            var nextUsed = summary.UsedMicroUsd - entry.ReservedMicroUsd + resolvedMicroUsd;
            summary.UsedMicroUsd = Math.Max(0, nextUsed);
            summary.TotalUnits = checked(summary.TotalUnits + actualUnits);
            if (cacheHit) summary.CacheHitCount += 1;
            summary.LastUsedAtUtc = now;
        }

        entry.Units = actualUnits;
        entry.FinalMicroUsd = resolvedMicroUsd;
        entry.CacheHit = cacheHit;
        entry.Status = UserUsageEntryStatus.Succeeded;
        entry.CompletedAtUtc = now;

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
    }

    public async Task ReleaseAsync(Guid ledgerId, CancellationToken cancellationToken = default)
    {
        var lookup = await dbContext.UserUsageLedgerEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == ledgerId, cancellationToken);
        if (lookup is null) return;

        var now = timeProvider.UtcNow;
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        if (transaction is not null)
            await AcquireUserBudgetLockAsync(lookup.UserId, lookup.PeriodMonth, transaction, cancellationToken);

        var entry = await dbContext.UserUsageLedgerEntries
            .SingleOrDefaultAsync(e => e.Id == ledgerId, cancellationToken);
        if (entry is null || entry.Status != UserUsageEntryStatus.Reserved)
        {
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return;
        }

        var summary = await dbContext.UserMonthlyUsageSummaries.SingleOrDefaultAsync(s =>
            s.UserId == entry.UserId &&
            s.PeriodMonth == entry.PeriodMonth &&
            s.Capability == entry.Capability,
            cancellationToken);
        if (summary is not null)
        {
            summary.UsedMicroUsd = Math.Max(0, summary.UsedMicroUsd - entry.ReservedMicroUsd);
            summary.RequestCount = Math.Max(0, summary.RequestCount - 1);
            summary.LastUsedAtUtc = now;
        }

        entry.Status = UserUsageEntryStatus.Released;
        entry.FinalMicroUsd = 0;
        entry.CompletedAtUtc = now;

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
    }

    public async Task<UserBudgetSnapshotDto> GetUserSnapshotAsync(
        int userId,
        string? periodMonth = null,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));

        var now = timeProvider.UtcNow;
        var resolvedMonth = string.IsNullOrWhiteSpace(periodMonth)
            ? now.ToString("yyyy-MM", CultureInfo.InvariantCulture)
            : periodMonth.Trim();
        var todayUtc = now.Date;

        var tiers = await UserBudgetTierResolver.LoadTiersAsync(dbContext, _options, cancellationToken);
        var profile = await dbContext.UserBudgetProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var tierCode = profile?.TierCode ?? "Free";
        var tier = UserBudgetTierResolver.ResolveTier(tiers, tierCode);
        var effectiveMonthlyBudget = profile?.MonthlyBudgetMicroUsdOverride ?? tier.MonthlyBudgetMicroUsd;

        var summaries = await dbContext.UserMonthlyUsageSummaries
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.PeriodMonth == resolvedMonth)
            .ToListAsync(cancellationToken);

        var dailyCounts = await dbContext.UserUsageLedgerEntries
            .AsNoTracking()
            .Where(e =>
                e.UserId == userId &&
                e.UsageDateUtc == todayUtc &&
                (e.Status == UserUsageEntryStatus.Reserved || e.Status == UserUsageEntryStatus.Succeeded))
            .GroupBy(e => e.Capability)
            .Select(g => new { Capability = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Capability, x => x.Count, cancellationToken);

        var summaryByCap = summaries.ToDictionary(s => s.Capability);
        var capabilities = Enum.GetValues<UserUsageCapability>()
            .Select(cap =>
            {
                var dailyLimit = ResolveDailyLimit(cap, profile, tier);
                var dailyUsed = dailyCounts.GetValueOrDefault(cap, 0);
                summaryByCap.TryGetValue(cap, out var sum);
                return new UserUsageCapabilitySnapshotDto(
                    cap,
                    dailyLimit,
                    dailyUsed,
                    Math.Max(0, dailyLimit - dailyUsed),
                    sum?.RequestCount ?? 0,
                    sum?.CacheHitCount ?? 0,
                    sum?.TotalUnits ?? 0,
                    sum?.UsedMicroUsd ?? 0,
                    sum?.BlockedCount ?? 0);
            })
            .ToList();

        var monthlyUsed = summaries.Sum(s => s.UsedMicroUsd);
        var utilization = effectiveMonthlyBudget <= 0
            ? (monthlyUsed > 0 ? 100m : 0m)
            : decimal.Round(monthlyUsed * 100m / effectiveMonthlyBudget, 2);

        var activeBlock = profile is not null && profile.IsAiBlocked &&
            (profile.BlockedUntilUtc is null || profile.BlockedUntilUtc > now);

        return new UserBudgetSnapshotDto(
            userId,
            resolvedMonth,
            tierCode,
            effectiveMonthlyBudget,
            monthlyUsed,
            utilization,
            activeBlock,
            activeBlock ? profile!.BlockedReason : null,
            activeBlock ? profile!.BlockedUntilUtc : null,
            profile?.MonthlyBudgetMicroUsdOverride,
            profile?.DailyAiCoachLimitOverride,
            profile?.DailyPronunciationLimitOverride,
            profile?.DailyAiVocabLimitOverride,
            FirstDayOfNextMonthUtc(now),
            capabilities);
    }

    public async Task<UserBudgetSnapshotDto> UpsertUserPolicyAsync(
        int userId,
        int adminUserId,
        UpdateUserBudgetPolicyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
        var tiers = await UserBudgetTierResolver.LoadTiersAsync(dbContext, _options, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.TierCode) || !tiers.ContainsKey(request.TierCode.Trim()))
            throw new ArgumentException($"Unknown tier code '{request.TierCode}'.", nameof(request));
        if (request.MonthlyBudgetMicroUsdOverride is < 0 ||
            request.DailyAiCoachLimitOverride is < 0 ||
            request.DailyPronunciationLimitOverride is < 0 ||
            request.DailyAiVocabLimitOverride is < 0)
            throw new ArgumentOutOfRangeException(nameof(request), "Overrides cannot be negative.");

        var now = timeProvider.UtcNow;
        var profile = await dbContext.UserBudgetProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (profile is null)
        {
            profile = new UserBudgetProfile { UserId = userId };
            dbContext.UserBudgetProfiles.Add(profile);
        }

        profile.TierCode = request.TierCode.Trim();
        profile.MonthlyBudgetMicroUsdOverride = request.MonthlyBudgetMicroUsdOverride;
        profile.DailyAiCoachLimitOverride = request.DailyAiCoachLimitOverride;
        profile.DailyPronunciationLimitOverride = request.DailyPronunciationLimitOverride;
        profile.DailyAiVocabLimitOverride = request.DailyAiVocabLimitOverride;
        profile.IsAiBlocked = request.IsAiBlocked;
        profile.BlockedReason = string.IsNullOrWhiteSpace(request.BlockedReason)
            ? null
            : TrimTo(request.BlockedReason, 300);
        profile.BlockedUntilUtc = request.IsAiBlocked ? request.BlockedUntilUtc : null;
        profile.UpdatedAtUtc = now;
        profile.UpdatedByAdminId = adminUserId > 0 ? adminUserId : null;

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetUserSnapshotAsync(userId, cancellationToken: cancellationToken);
    }

    public async Task<int> ReleaseExpiredReservationsAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.UtcNow;
        var cutoff = now.AddMinutes(-_options.ReservationTimeoutMinutes);
        var expiredIds = await dbContext.UserUsageLedgerEntries
            .AsNoTracking()
            .Where(e => e.Status == UserUsageEntryStatus.Reserved && e.CreatedAtUtc < cutoff)
            .Select(e => e.Id)
            .ToListAsync(cancellationToken);

        var released = 0;
        foreach (var id in expiredIds)
        {
            await ReleaseAsync(id, cancellationToken);
            released++;
        }

        return released;
    }

    private async Task ReleaseExpiredForUserInternalAsync(
        int userId,
        string periodMonth,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var cutoff = now.AddMinutes(-_options.ReservationTimeoutMinutes);
        var expired = await dbContext.UserUsageLedgerEntries
            .Where(e =>
                e.UserId == userId &&
                e.PeriodMonth == periodMonth &&
                e.Status == UserUsageEntryStatus.Reserved &&
                e.CreatedAtUtc < cutoff)
            .ToListAsync(cancellationToken);
        if (expired.Count == 0) return;

        var summaries = await dbContext.UserMonthlyUsageSummaries
            .Where(s => s.UserId == userId && s.PeriodMonth == periodMonth)
            .ToDictionaryAsync(s => s.Capability, cancellationToken);

        foreach (var entry in expired)
        {
            entry.Status = UserUsageEntryStatus.Released;
            entry.FinalMicroUsd = 0;
            entry.CompletedAtUtc = now;
            if (summaries.TryGetValue(entry.Capability, out var sum))
            {
                sum.UsedMicroUsd = Math.Max(0, sum.UsedMicroUsd - entry.ReservedMicroUsd);
                sum.RequestCount = Math.Max(0, sum.RequestCount - 1);
                sum.LastUsedAtUtc = now;
            }
        }
    }

    private async Task PersistBlockedAsync(
        int userId,
        string periodMonth,
        DateTime todayUtc,
        UserUsageCapability capability,
        string operationId,
        string providerCode,
        string modelVersion,
        UserMonthlyUsageSummary? summary,
        DateTime now,
        CancellationToken cancellationToken)
    {
        dbContext.UserUsageLedgerEntries.Add(new UserUsageLedgerEntry
        {
            UserId = userId,
            PeriodMonth = periodMonth,
            UsageDateUtc = todayUtc,
            Capability = capability,
            OperationId = operationId,
            ProviderCode = TrimTo(providerCode, 40),
            ModelVersion = TrimTo(modelVersion, 100),
            Units = 0,
            ReservedMicroUsd = 0,
            FinalMicroUsd = 0,
            Status = UserUsageEntryStatus.Blocked,
            CreatedAtUtc = now,
            CompletedAtUtc = now
        });

        if (summary is null)
        {
            dbContext.UserMonthlyUsageSummaries.Add(new UserMonthlyUsageSummary
            {
                UserId = userId,
                PeriodMonth = periodMonth,
                Capability = capability,
                BlockedCount = 1,
                LastUsedAtUtc = now
            });
        }
        else
        {
            summary.BlockedCount += 1;
            summary.LastUsedAtUtc = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task AcquireUserBudgetLockAsync(
        int userId,
        string periodMonth,
        IDbContextTransaction transaction,
        CancellationToken cancellationToken)
    {
        var acquired = await _lockProvider.AcquireLockAsync(
            dbContext,
            transaction,
            $"wordsoul:user-budget:{userId}:{periodMonth}",
            DbLockMode.Exclusive,
            timeoutSeconds: 10,
            cancellationToken);
        if (!acquired)
            throw new InvalidOperationException("Unable to acquire the user monthly budget lock.");
    }

    private static int ResolveDailyLimit(
        UserUsageCapability capability,
        UserBudgetProfile? profile,
        UserBudgetTierPolicy tier) => capability switch
    {
        UserUsageCapability.AiLanguageCoach => profile?.DailyAiCoachLimitOverride ?? tier.DailyAiCoachLimit,
        UserUsageCapability.Pronunciation => profile?.DailyPronunciationLimitOverride ?? tier.DailyPronunciationLimit,
        UserUsageCapability.AiVocabulary => profile?.DailyAiVocabLimitOverride ?? tier.DailyAiVocabLimit,
        UserUsageCapability.Tts => tier.DailyPronunciationLimit,
        UserUsageCapability.AiImage or UserUsageCapability.AiMusic => tier.DailyAiMediaLimit,
        _ => 0
    };

    private static DateTime FirstDayOfNextMonthUtc(DateTime now) =>
        new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);

    private static string TrimTo(string value, int maxLength)
    {
        var trimmed = (value ?? string.Empty).Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    private static UserBudgetOptions Validate(UserBudgetOptions options)
    {
        if (options.ReservationTimeoutMinutes <= 0 ||
            options.WarningThresholdPercent is <= 0 or >= 100 ||
            options.Tiers.Count == 0)
            throw new InvalidOperationException("UserBudget configuration is invalid.");
        return options;
    }
}
