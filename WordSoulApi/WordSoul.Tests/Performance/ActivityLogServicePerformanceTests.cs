

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using System.Diagnostics;
using WordSoul.Application.Services;
using WordSoul.Infrastructure.Persistence;
using Xunit.Abstractions;

namespace WordSoul.Tests.Performance;

[CollectionDefinition("ActivityLog performance", DisableParallelization = true)]
public sealed class ActivityLogPerformanceCollection;

[Collection("ActivityLog performance")]
public sealed class ActivityLogServicePerformanceTests(ITestOutputHelper output)
{
    [Fact]
    public async Task CreateActivityLog_SingleWrite_ShouldBeFast()
    {
        using var fixture = await CreateFixtureAsync();
        var stopwatch = Stopwatch.StartNew();
        await fixture.Service.TrackUserLoginAsync(1);
        stopwatch.Stop();
        output.WriteLine($"Single write after warm-up: {stopwatch.ElapsedMilliseconds} ms");

        Assert.True(stopwatch.ElapsedMilliseconds < 100,
            $"Single write took too long: {stopwatch.ElapsedMilliseconds} ms");
        Assert.Equal(1, await fixture.Context.ActivityLogs.CountAsync(log => log.UserId == 1));
    }

    [Fact]
    public async Task CreateActivityLog_100SequentialWrites_ShouldBeAcceptable()
    {
        using var fixture = await CreateFixtureAsync();
        var stopwatch = Stopwatch.StartNew();
        for (int i = 0; i < 100; i++)
            await fixture.Service.TrackUserLoginAsync(1);
        stopwatch.Stop();
        output.WriteLine($"100 sequential writes after warm-up: {stopwatch.ElapsedMilliseconds} ms");

        Assert.True(stopwatch.ElapsedMilliseconds < 2000,
            $"100 sequential writes too slow: {stopwatch.ElapsedMilliseconds} ms");
        Assert.Equal(100, await fixture.Context.ActivityLogs.CountAsync(log => log.UserId == 1));
    }

    [Fact]
    public async Task CreateActivityLog_100ConcurrentWrites_ShouldNotCrash()
    {
        var fixtures = new List<PerformanceFixture>();
        try
        {
            for (int i = 0; i < 100; i++) fixtures.Add(await CreateFixtureAsync());
            var stopwatch = Stopwatch.StartNew();
            // Each request owns its context. InMemory saves often finish synchronously,
            // so use separate tasks to exercise concurrent requests.
            await Task.WhenAll(fixtures.Select(f => Task.Run(() => f.Service.TrackUserLoginAsync(1))));
            stopwatch.Stop();
            output.WriteLine($"100 concurrent writes after warm-up: {stopwatch.ElapsedMilliseconds} ms");

            Assert.True(stopwatch.ElapsedMilliseconds < 3000,
                $"100 concurrent writes too slow: {stopwatch.ElapsedMilliseconds} ms");
            foreach (var fixture in fixtures)
                Assert.Equal(1, await fixture.Context.ActivityLogs.CountAsync(log => log.UserId == 1));
        }
        finally
        {
            foreach (var fixture in fixtures) fixture.Dispose();
        }
    }

    private static async Task<PerformanceFixture> CreateFixtureAsync()
    {
        var context = new WordSoulDbContext(new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase($"ActivityLogPerf_{Guid.NewGuid():N}").Options);
        var cache = new MemoryCache(new MemoryCacheOptions());
        var fixture = new PerformanceFixture(context, cache);
        try
        {
            // Model creation, JIT and repository initialization are setup, not write latency.
            await fixture.Service.TrackUserLoginAsync(2);
            Assert.Equal(1, await context.ActivityLogs.CountAsync(log => log.UserId == 2));
            return fixture;
        }
        catch { fixture.Dispose(); throw; }
    }

    private sealed class PerformanceFixture(WordSoulDbContext context, MemoryCache cache) : IDisposable
    {
        public WordSoulDbContext Context { get; } = context;
        public ActivityLogService Service { get; } = new(new UnitOfWork(context), cache, NullLogger<ActivityLogService>.Instance);
        public void Dispose() { Context.Dispose(); cache.Dispose(); }
    }
}

