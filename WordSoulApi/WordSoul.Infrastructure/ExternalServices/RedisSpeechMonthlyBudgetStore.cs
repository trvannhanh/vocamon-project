using StackExchange.Redis;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.ExternalServices;

public sealed class RedisSpeechMonthlyBudgetStore(IConnectionMultiplexer connection) : ISpeechMonthlyBudgetStore
{
    private const string ReserveScript = """
        local used = tonumber(redis.call('HGET', KEYS[1], 'used')) or 0
        local next = used + tonumber(ARGV[1])
        local budget = tonumber(ARGV[2])
        if next > budget then
            return {2, used}
        end
        redis.call('HSET', KEYS[1], 'used', next)
        redis.call('EXPIREAT', KEYS[1], ARGV[4])
        local warning = budget * tonumber(ARGV[3]) / 100
        if next >= warning and redis.call('HSETNX', KEYS[1], 'warningSent', 1) == 1 then
            return {1, next}
        end
        return {0, next}
        """;

    public async Task<SpeechBudgetReservation> TryReserveAsync(
        SpeechCapability capability,
        long estimatedCostMicroUsd,
        long monthlyBudgetMicroUsd,
        int warningThresholdPercent,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var month = utcNow.ToString("yyyyMM", System.Globalization.CultureInfo.InvariantCulture);
        var key = (RedisKey)$"wordsoul:speech-budget:{month}:{capability.ToString().ToLowerInvariant()}";
        var nextMonth = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);
        var result = (RedisResult[])(await connection.GetDatabase().ScriptEvaluateAsync(
            ReserveScript,
            [key],
            [estimatedCostMicroUsd, monthlyBudgetMicroUsd, warningThresholdPercent,
                new DateTimeOffset(nextMonth).ToUnixTimeSeconds()]))!;
        var status = (int)(long)result[0];
        var used = (long)result[1];
        return new SpeechBudgetReservation(
            status switch
            {
                0 => SpeechBudgetReservationStatus.Allowed,
                1 => SpeechBudgetReservationStatus.WarningThresholdReached,
                _ => SpeechBudgetReservationStatus.Exhausted
            },
            used,
            monthlyBudgetMicroUsd);
    }
}
