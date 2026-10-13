using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using PhaseCSqlVerification;

namespace WordSoul.IntegrationTests.Services;

// These tests do not connect to Redis. Owner execution supplies multi-process Redis proof.
public sealed class PhaseCRedisHarnessTests
{
    [Theory]
    [InlineData("localhost,password=unsafe", 6379, 0)]
    [InlineData("localhost\n", 6379, 0)]
    [InlineData("localhost", 0, 0)]
    [InlineData("localhost", 6379, -1)]
    public void Options_RejectEndpointInjectionOrInvalidDatabase(string host, int port, int database)
    {
        var action = () => HarnessCache.RedisOptions(new(host, port, database, false, null, false), Guid.NewGuid(), null);
        action.Should().Throw<InvalidOperationException>().WithMessage("INVALID_REDIS_TEST_ENDPOINT");
    }

    [Fact]
    public void Options_RequireAuthenticationWhenExplicitAndIsolateEachRun()
    {
        var profile = new RedisTestProfile("localhost", 6380, 0, true, "test-user", true);
        var absent = () => HarnessCache.RedisOptions(profile, Guid.NewGuid(), null);
        absent.Should().Throw<InvalidOperationException>().WithMessage("REDIS_TEST_PASSWORD_REQUIRED");
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var syntheticPassword = Guid.NewGuid().ToString("N");
        var first = HarnessCache.RedisOptions(profile, firstId, syntheticPassword);
        var second = HarnessCache.RedisOptions(profile, secondId, syntheticPassword);
        first.InstanceName.Should().Be($"phase-c:{firstId:N}:").And.NotBe(second.InstanceName);
        first.ConfigurationOptions!.AllowAdmin.Should().BeFalse();
        first.ConfigurationOptions.Ssl.Should().BeTrue();
        first.ConfigurationOptions.DefaultDatabase.Should().Be(0);
        first.ConfigurationOptions.Password.Should().Be(syntheticPassword);
        var emptyRun = () => HarnessCache.RedisOptions(profile, Guid.Empty, syntheticPassword);
        emptyRun.Should().Throw<InvalidOperationException>().WithMessage("REDIS_RUN_ID_REQUIRED");
    }

    [Fact]
    public async Task CacheAssertions_RejectMissingSharedLessonOrControlLossAndObserveRemoval()
    {
        using var cache = new HarnessCache(Verification.LocalCache(), "phase-c:synthetic:");
        var missing = () => cache.WitnessAsync(3);
        await missing.Should().ThrowAsync<InvalidOperationException>().WithMessage("REDIS_TEST_LESSON_NOT_SHARED");
        await cache.ProbeAsync();
        await cache.PrimeAsync(3);
        var stale = () => cache.VerifyInvalidationAsync(3);
        await stale.Should().ThrowAsync<InvalidOperationException>().WithMessage("REDIS_TEST_LESSON_NOT_INVALIDATED");
        await cache.Cache.RemoveAsync("lesson_payload:3");
        await cache.VerifyInvalidationAsync(3);
        await cache.Cache.SetAsync("lesson_payload:control", [0], new DistributedCacheEntryOptions());
        var control = () => cache.VerifyInvalidationAsync(3);
        await control.Should().ThrowAsync<InvalidOperationException>().WithMessage("REDIS_TEST_CONTROL_CHANGED");
    }
}
