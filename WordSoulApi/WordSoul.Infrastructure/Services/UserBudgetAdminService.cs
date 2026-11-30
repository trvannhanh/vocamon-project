using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WordSoul.Application.Common;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.Admin;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class UserBudgetAdminService(
    WordSoulDbContext dbContext,
    IUserUsageBudgetService userUsageBudgetService,
    IActivityLogService activityLogService,
    ITimeProvider timeProvider,
    IOptions<UserBudgetOptions> userBudgetOptions,
    IOptions<AiMetricsOptions> aiMetricsOptions) : IUserBudgetAdminService
{
    private readonly UserBudgetOptions _userBudgetOptions = userBudgetOptions.Value;
    private readonly AiMetricsOptions _aiMetricsOptions = aiMetricsOptions.Value;

    public async Task<UserBudgetOverviewDto> GetOverviewAsync(
        string? periodMonth = null,
        int top = 10,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.UtcNow;
        var resolvedMonth = ResolveMonth(periodMonth, now);
        var boundedTop = Math.Clamp(top, 1, 50);
        var tiers = await UserBudgetTierResolver.LoadTiersAsync(dbContext, _userBudgetOptions, cancellationToken);

        var summaries = await dbContext.UserMonthlyUsageSummaries
            .AsNoTracking()
            .Where(s => s.PeriodMonth == resolvedMonth)
            .ToListAsync(cancellationToken);

        var profiles = await dbContext.UserBudgetProfiles
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var profileByUser = profiles.ToDictionary(p => p.UserId);

        var userIdsInMonth = summaries.Select(s => s.UserId)
            .Concat(profiles.Select(p => p.UserId))
            .Distinct()
            .ToList();

        var usersById = userIdsInMonth.Count == 0
            ? new Dictionary<int, (string? Username, string Email)>()
            : await dbContext.Users
                .AsNoTracking()
                .Where(u => userIdsInMonth.Contains(u.Id))
                .Select(u => new { u.Id, u.Username, u.Email })
                .ToDictionaryAsync(u => u.Id, u => (u.Username, u.Email), cancellationToken);

        var byCapability = Enum.GetValues<UserUsageCapability>()
            .Select(cap =>
            {
                var items = summaries.Where(s => s.Capability == cap).ToList();
                return new UserBudgetCapabilityAggregateDto(
                    cap,
                    items.Sum(i => i.RequestCount),
                    items.Sum(i => i.CacheHitCount),
                    items.Sum(i => i.TotalUnits),
                    items.Sum(i => i.UsedMicroUsd),
                    items.Sum(i => i.BlockedCount));
            })
            .ToList();

        var userRows = userIdsInMonth.Select(uid =>
        {
            profileByUser.TryGetValue(uid, out var profile);
            var tierCode = profile?.TierCode ?? "Free";
            var tierPolicy = UserBudgetTierResolver.ResolveTier(tiers, tierCode);
            var effectiveBudget = profile?.MonthlyBudgetMicroUsdOverride ?? tierPolicy.MonthlyBudgetMicroUsd;
            var monthlyUsed = summaries.Where(s => s.UserId == uid).Sum(s => s.UsedMicroUsd);
            var utilization = UserBudgetTierResolver.ComputeUtilizationPercent(monthlyUsed, effectiveBudget);
            var blocked = UserBudgetTierResolver.IsActivelyBlocked(profile, now);
            usersById.TryGetValue(uid, out var userInfo);
            return new TopUserBudgetUsageDto(
                uid,
                userInfo.Username,
                userInfo.Email ?? string.Empty,
                tierCode,
                effectiveBudget,
                monthlyUsed,
                utilization,
                blocked);
        }).ToList();

        var byTier = tiers.Keys
            .Select(tierCode =>
            {
                var matching = userRows.Where(r => string.Equals(r.TierCode, tierCode, StringComparison.OrdinalIgnoreCase)).ToList();
                return new UserBudgetTierAggregateDto(
                    tierCode,
                    matching.Count,
                    matching.Sum(m => m.MonthlyUsedMicroUsd));
            })
            .ToList();

        return new UserBudgetOverviewDto(
            resolvedMonth,
            _aiMetricsOptions.MonthlyBudgetMicroUsd,
            summaries.Sum(s => s.UsedMicroUsd),
            summaries.Sum(s => s.RequestCount),
            summaries.Sum(s => s.CacheHitCount),
            summaries.Sum(s => s.BlockedCount),
            userRows.Count(r => r.UtilizationPercent >= _userBudgetOptions.WarningThresholdPercent),
            userRows.Count(r => r.IsAiBlocked),
            byCapability,
            byTier,
            userRows
                .OrderByDescending(r => r.MonthlyUsedMicroUsd)
                .ThenBy(r => r.UserId)
                .Take(boundedTop)
                .ToList());
    }

    public async Task<PagedUserBudgetListDto> GetUsersAsync(
        string? search = null,
        string? tier = null,
        bool onlyBlocked = false,
        decimal? minUtilization = null,
        string? periodMonth = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.UtcNow;
        var resolvedMonth = ResolveMonth(periodMonth, now);
        var normalizedPage = Math.Max(1, page);
        var boundedSize = Math.Clamp(pageSize, 1, 100);
        var tiers = await UserBudgetTierResolver.LoadTiersAsync(dbContext, _userBudgetOptions, cancellationToken);

        var usersQuery = dbContext.Users
            .AsNoTracking()
            .Include(u => u.BudgetProfile)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            usersQuery = usersQuery.Where(u =>
                u.Email.ToLower().Contains(term) ||
                (u.Username != null && u.Username.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(tier))
        {
            var normalizedTier = tier.Trim();
            if (string.Equals(normalizedTier, "Free", StringComparison.OrdinalIgnoreCase))
            {
                usersQuery = usersQuery.Where(u =>
                    u.BudgetProfile == null || u.BudgetProfile.TierCode == "Free");
            }
            else
            {
                usersQuery = usersQuery.Where(u =>
                    u.BudgetProfile != null && u.BudgetProfile.TierCode == normalizedTier);
            }
        }

        if (onlyBlocked)
        {
            usersQuery = usersQuery.Where(u =>
                u.BudgetProfile != null &&
                u.BudgetProfile.IsAiBlocked &&
                (u.BudgetProfile.BlockedUntilUtc == null || u.BudgetProfile.BlockedUntilUtc > now));
        }

        var candidates = await usersQuery
            .OrderBy(u => u.Id)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.Email,
                Role = u.Role.ToString(),
                Profile = u.BudgetProfile
            })
            .ToListAsync(cancellationToken);

        var candidateIds = candidates.Select(c => c.Id).ToList();
        var summaryTotals = candidateIds.Count == 0
            ? new Dictionary<int, (long UsedMicroUsd, int Requests, int Blocked)>()
            : (await dbContext.UserMonthlyUsageSummaries
                .AsNoTracking()
                .Where(s => s.PeriodMonth == resolvedMonth && candidateIds.Contains(s.UserId))
                .ToListAsync(cancellationToken))
                .GroupBy(s => s.UserId)
                .ToDictionary(
                    g => g.Key,
                    g => (
                        UsedMicroUsd: g.Sum(x => x.UsedMicroUsd),
                        Requests: g.Sum(x => x.RequestCount),
                        Blocked: g.Sum(x => x.BlockedCount)));

        var items = candidates.Select(c =>
        {
            var tierCode = c.Profile?.TierCode ?? "Free";
            var tierPolicy = UserBudgetTierResolver.ResolveTier(tiers, tierCode);
            var effectiveBudget = c.Profile?.MonthlyBudgetMicroUsdOverride ?? tierPolicy.MonthlyBudgetMicroUsd;
            summaryTotals.TryGetValue(c.Id, out var agg);
            var utilization = UserBudgetTierResolver.ComputeUtilizationPercent(agg.UsedMicroUsd, effectiveBudget);
            var blocked = UserBudgetTierResolver.IsActivelyBlocked(c.Profile, now);
            return new UserBudgetListItemDto(
                c.Id,
                c.Username,
                c.Email,
                c.Role,
                tierCode,
                effectiveBudget,
                agg.UsedMicroUsd,
                utilization,
                agg.Requests,
                agg.Blocked,
                blocked,
                blocked ? c.Profile!.BlockedUntilUtc : null);
        }).AsEnumerable();

        if (minUtilization.HasValue)
            items = items.Where(i => i.UtilizationPercent >= minUtilization.Value);

        var materialized = items
            .OrderByDescending(i => i.MonthlyUsedMicroUsd)
            .ThenBy(i => i.UserId)
            .ToList();

        var paged = materialized
            .Skip((normalizedPage - 1) * boundedSize)
            .Take(boundedSize)
            .ToList();

        return new PagedUserBudgetListDto(materialized.Count, normalizedPage, boundedSize, paged);
    }

    public async Task<UserBudgetDetailDto> GetUserDetailAsync(
        int userId,
        string? periodMonth = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Id, u.Username, u.Email })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        var resolvedMonth = ResolveMonth(periodMonth, timeProvider.UtcNow);
        var normalizedPage = Math.Max(1, page);
        var boundedSize = Math.Clamp(pageSize, 1, 100);

        var snapshot = await userUsageBudgetService.GetUserSnapshotAsync(
            userId, resolvedMonth, cancellationToken);

        var ledgerQuery = dbContext.UserUsageLedgerEntries
            .AsNoTracking()
            .Where(e => e.UserId == userId && e.PeriodMonth == resolvedMonth);

        var totalCount = await ledgerQuery.CountAsync(cancellationToken);
        var entries = await ledgerQuery
            .OrderByDescending(e => e.CreatedAtUtc)
            .Skip((normalizedPage - 1) * boundedSize)
            .Take(boundedSize)
            .Select(e => new UserUsageLedgerItemDto(
                e.Id,
                e.PeriodMonth,
                e.UsageDateUtc,
                e.Capability,
                e.OperationId,
                e.ProviderCode,
                e.ModelVersion,
                e.Units,
                e.ReservedMicroUsd,
                e.FinalMicroUsd,
                e.CacheHit,
                e.Status,
                e.CreatedAtUtc,
                e.CompletedAtUtc))
            .ToListAsync(cancellationToken);

        return new UserBudgetDetailDto(
            snapshot,
            user.Username,
            user.Email,
            totalCount,
            normalizedPage,
            boundedSize,
            entries);
    }

    public async Task<UserBudgetSnapshotDto> GrantBonusAsync(
        int userId,
        int adminUserId,
        GrantUserBudgetBonusRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.BonusMicroUsd <= 0)
            throw new ArgumentOutOfRangeException(nameof(request), "BonusMicroUsd must be positive.");

        var userExists = await dbContext.Users.AnyAsync(u => u.Id == userId, cancellationToken);
        if (!userExists)
            throw new KeyNotFoundException($"User {userId} not found.");

        var current = await userUsageBudgetService.GetUserSnapshotAsync(userId, cancellationToken: cancellationToken);
        var newBudget = checked(current.EffectiveMonthlyBudgetMicroUsd + request.BonusMicroUsd);

        var updated = await userUsageBudgetService.UpsertUserPolicyAsync(
            userId,
            adminUserId,
            new UpdateUserBudgetPolicyRequestDto
            {
                TierCode = current.TierCode,
                MonthlyBudgetMicroUsdOverride = newBudget,
                DailyAiCoachLimitOverride = current.DailyAiCoachLimitOverride,
                DailyPronunciationLimitOverride = current.DailyPronunciationLimitOverride,
                DailyAiVocabLimitOverride = current.DailyAiVocabLimitOverride,
                IsAiBlocked = current.IsAiBlocked,
                BlockedReason = current.BlockedReason,
                BlockedUntilUtc = current.BlockedUntilUtc
            },
            cancellationToken);

        await activityLogService.CreateActivityLogAsync(
            adminUserId,
            "USER_BUDGET_BONUS_GRANTED",
            $"TargetUserId={userId}; BonusMicroUsd={request.BonusMicroUsd}; NewBudgetMicroUsd={newBudget}; Reason={request.Reason ?? "N/A"}",
            cancellationToken);

        return updated;
    }

    public async Task<IReadOnlyList<UserBudgetTierConfigDto>> GetTiersAsync(
        CancellationToken cancellationToken = default)
    {
        var tiers = await UserBudgetTierResolver.LoadTiersAsync(dbContext, _userBudgetOptions, cancellationToken);
        return tiers
            .Select(kvp => new UserBudgetTierConfigDto(
                kvp.Key,
                kvp.Value.MonthlyBudgetMicroUsd,
                kvp.Value.DailyAiCoachLimit,
                kvp.Value.DailyPronunciationLimit,
                kvp.Value.DailyAiVocabLimit,
                kvp.Value.DailyAiMediaLimit))
            .OrderBy(t => t.MonthlyBudgetMicroUsd)
            .ToList();
    }

    public async Task<IReadOnlyList<UserBudgetTierConfigDto>> UpdateTiersAsync(
        int adminUserId,
        UpdateUserBudgetTiersRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.Tiers is null || request.Tiers.Count == 0)
            throw new ArgumentException("At least one tier definition is required.", nameof(request));

        var current = new Dictionary<string, UserBudgetTierPolicy>(
            await UserBudgetTierResolver.LoadTiersAsync(dbContext, _userBudgetOptions, cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        foreach (var item in request.Tiers)
        {
            if (string.IsNullOrWhiteSpace(item.TierCode))
                throw new ArgumentException("TierCode cannot be empty.");
            if (item.MonthlyBudgetMicroUsd < 0 ||
                item.DailyAiCoachLimit < 0 ||
                item.DailyPronunciationLimit < 0 ||
                item.DailyAiVocabLimit < 0 ||
                item.DailyAiMediaLimit < 0)
                throw new ArgumentOutOfRangeException(nameof(request), "Tier limits cannot be negative.");

            current[item.TierCode.Trim()] = new UserBudgetTierPolicy
            {
                MonthlyBudgetMicroUsd = item.MonthlyBudgetMicroUsd,
                DailyAiCoachLimit = item.DailyAiCoachLimit,
                DailyPronunciationLimit = item.DailyPronunciationLimit,
                DailyAiVocabLimit = item.DailyAiVocabLimit,
                DailyAiMediaLimit = item.DailyAiMediaLimit
            };
        }

        var json = UserBudgetTierResolver.SerializeTiers(current);
        var now = timeProvider.UtcNow;
        var existingConfig = await dbContext.SystemConfigurations
            .FirstOrDefaultAsync(c => c.Key == UserBudgetTierResolver.TierConfigKey, cancellationToken);

        if (existingConfig is null)
        {
            dbContext.SystemConfigurations.Add(new SystemConfiguration
            {
                Key = UserBudgetTierResolver.TierConfigKey,
                Value = json,
                DataType = "String",
                Category = "AI_BUDGET",
                Description = "Per-tier default monthly micro-USD budget and daily capability quotas (JSON).",
                IsLiveEditable = true,
                LastUpdatedAt = now,
                LastUpdatedBy = $"Admin:{adminUserId}"
            });
        }
        else
        {
            existingConfig.Value = json;
            existingConfig.LastUpdatedAt = now;
            existingConfig.LastUpdatedBy = $"Admin:{adminUserId}";
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await activityLogService.CreateActivityLogAsync(
            adminUserId,
            "USER_BUDGET_TIERS_UPDATED",
            $"Updated {request.Tiers.Count} tier policies.",
            cancellationToken);

        return await GetTiersAsync(cancellationToken);
    }

    private static string ResolveMonth(string? periodMonth, DateTime utcNow) =>
        string.IsNullOrWhiteSpace(periodMonth)
            ? utcNow.ToString("yyyy-MM", CultureInfo.InvariantCulture)
            : periodMonth.Trim();
}
