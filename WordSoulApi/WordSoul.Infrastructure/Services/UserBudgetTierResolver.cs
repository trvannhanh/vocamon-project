using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Configuration;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

internal static class UserBudgetTierResolver
{
    internal const string TierConfigKey = "UserBudgetTiersJson";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    internal static async Task<IReadOnlyDictionary<string, UserBudgetTierPolicy>> LoadTiersAsync(
        WordSoulDbContext dbContext,
        UserBudgetOptions options,
        CancellationToken cancellationToken)
    {
        var merged = new Dictionary<string, UserBudgetTierPolicy>(options.Tiers, StringComparer.OrdinalIgnoreCase);

        var config = await dbContext.SystemConfigurations
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Key == TierConfigKey, cancellationToken);
        if (config is null || string.IsNullOrWhiteSpace(config.Value))
            return merged;

        try
        {
            var overrides = JsonSerializer.Deserialize<Dictionary<string, UserBudgetTierPolicy>>(
                config.Value, JsonOptions);
            if (overrides is not null)
            {
                foreach (var (key, policy) in overrides)
                {
                    if (!string.IsNullOrWhiteSpace(key) && policy is not null)
                        merged[key.Trim()] = policy;
                }
            }
        }
        catch (JsonException)
        {
            // Keep static defaults if stored JSON is invalid.
        }

        return merged;
    }

    internal static UserBudgetTierPolicy ResolveTier(
        IReadOnlyDictionary<string, UserBudgetTierPolicy> tiers,
        string? tierCode)
    {
        if (!string.IsNullOrWhiteSpace(tierCode) && tiers.TryGetValue(tierCode.Trim(), out var policy))
            return policy;
        return tiers.TryGetValue("Free", out var fallback) ? fallback : new UserBudgetTierPolicy();
    }

    internal static bool IsActivelyBlocked(UserBudgetProfile? profile, DateTime nowUtc) =>
        profile is not null &&
        profile.IsAiBlocked &&
        (profile.BlockedUntilUtc is null || profile.BlockedUntilUtc > nowUtc);

    internal static decimal ComputeUtilizationPercent(long usedMicroUsd, long effectiveBudgetMicroUsd) =>
        effectiveBudgetMicroUsd <= 0
            ? (usedMicroUsd > 0 ? 100m : 0m)
            : decimal.Round(usedMicroUsd * 100m / effectiveBudgetMicroUsd, 2);

    internal static string SerializeTiers(IReadOnlyDictionary<string, UserBudgetTierPolicy> tiers) =>
        JsonSerializer.Serialize(tiers, JsonOptions);
}
