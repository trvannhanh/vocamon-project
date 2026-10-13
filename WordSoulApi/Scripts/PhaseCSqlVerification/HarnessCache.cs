using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace PhaseCSqlVerification;

// Contains endpoint metadata only. Authentication material is never serialized.
public sealed record RedisTestProfile(string Host, int Port, int Database, bool Tls, string? User, bool RequirePassword);

public sealed class HarnessCache(IDistributedCache cache, string? keyNamespace) : IDisposable
{
    public IDistributedCache Cache { get; } = cache;
    public string? KeyNamespace { get; } = keyNamespace;
    public bool UsesRedis => KeyNamespace is not null;
    private const string ControlKey = "lesson_payload:control";
    private static readonly byte[] ControlValue = Encoding.UTF8.GetBytes("phase-c-control");
    private static readonly byte[] LessonValue = Encoding.UTF8.GetBytes("phase-c-synthetic-lesson");
    private static DistributedCacheEntryOptions Expiry() => new() { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) };

    public static RedisCacheOptions RedisOptions(RedisTestProfile profile, Guid runId, string? password)
    {
        Verification.Require(runId != Guid.Empty, "REDIS_RUN_ID_REQUIRED");
        Verification.Require(Regex.IsMatch(profile.Host ?? "", @"\A[A-Za-z0-9][A-Za-z0-9.-]{0,252}\z") &&
            profile.Port is >= 1 and <= 65535 && profile.Database is >= 0 and <= 15, "INVALID_REDIS_TEST_ENDPOINT");
        Verification.Require(profile.User is null || Regex.IsMatch(profile.User, @"\A[A-Za-z0-9_.-]{1,128}\z"), "INVALID_REDIS_TEST_USER");
        Verification.Require(!profile.RequirePassword || !string.IsNullOrEmpty(password), "REDIS_TEST_PASSWORD_REQUIRED");
        var configuration = new ConfigurationOptions {
            DefaultDatabase = profile.Database, Ssl = profile.Tls, User = profile.User,
            Password = profile.RequirePassword ? password : null, AbortOnConnectFail = true,
            AllowAdmin = false, ConnectTimeout = 5000, SyncTimeout = 5000, AsyncTimeout = 5000,
            ConnectRetry = 1, ClientName = "WordSoul Phase C test"
        };
        configuration.EndPoints.Add(profile.Host!, profile.Port);
        return new RedisCacheOptions { ConfigurationOptions = configuration, InstanceName = $"phase-c:{runId:N}:" };
    }

    public static HarnessCache FromFolder(string folder, Guid runId)
    {
        var path = Path.Combine(folder, "redis-test.json");
        if (!File.Exists(path)) return new(Verification.LocalCache(), null);
        var profile = JsonSerializer.Deserialize<RedisTestProfile>(File.ReadAllText(path));
        Verification.Require(profile is not null, "INVALID_REDIS_TEST_PROFILE");
        // Only the explicitly enabled test password is read, never API configuration.
        var password = profile!.RequirePassword ? Environment.GetEnvironmentVariable("WORDSOUL_PHASEC_REDIS_PASSWORD") : null;
        var options = RedisOptions(profile, runId, password);
        return new(new RedisCache(Options.Create(options)), options.InstanceName);
    }

    public async Task ProbeAsync(CancellationToken ct = default)
    {
        await Cache.SetAsync(ControlKey, ControlValue, Expiry(), ct);
        Verification.Require((await Cache.GetAsync(ControlKey, ct))?.SequenceEqual(ControlValue) == true, "REDIS_TEST_PROBE_FAILED");
    }

    public async Task PrimeAsync(int setId, CancellationToken ct = default)
    {
        Verification.Require(setId > 0, "INVALID_CACHE_FIXTURE_SET");
        await Cache.SetAsync($"lesson_payload:{setId}", LessonValue, Expiry(), ct);
        await WitnessAsync(setId, ct);
    }

    public async Task WitnessAsync(int setId, CancellationToken ct = default)
    {
        Verification.Require(setId > 0, "INVALID_CACHE_FIXTURE_SET");
        Verification.Require((await Cache.GetAsync($"lesson_payload:{setId}", ct))?.SequenceEqual(LessonValue) == true,
            "REDIS_TEST_LESSON_NOT_SHARED");
        Verification.Require((await Cache.GetAsync(ControlKey, ct))?.SequenceEqual(ControlValue) == true, "REDIS_TEST_CONTROL_MISSING");
    }

    public async Task VerifyInvalidationAsync(int setId, CancellationToken ct = default)
    {
        Verification.Require(setId > 0, "INVALID_CACHE_FIXTURE_SET");
        Verification.Require(await Cache.GetAsync($"lesson_payload:{setId}", ct) is null, "REDIS_TEST_LESSON_NOT_INVALIDATED");
        Verification.Require((await Cache.GetAsync(ControlKey, ct))?.SequenceEqual(ControlValue) == true, "REDIS_TEST_CONTROL_CHANGED");
    }

    public void Dispose() => (Cache as IDisposable)?.Dispose();
}
