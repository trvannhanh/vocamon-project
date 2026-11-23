using System;
using System.Diagnostics;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using Xunit;

namespace WordSoul.IntegrationTests.Persistence;

[Trait("Category", "PostgreSql")]
public class PostgreSqlAdvisoryLockTests
{
    private static readonly string PgConnectionString = Environment.GetEnvironmentVariable("POSTGRESQL_CONNECTION_STRING")
        ?? "Host=localhost;Port=5433;Database=wordsoul_dev;Username=wordsoul;Password=wordsoul_dev_pw";

    private static WordSoulDbContext CreateContext()
    {
        var builder = new DbContextOptionsBuilder<WordSoulDbContext>();
        builder.UseNpgsql(PgConnectionString, b => b.MigrationsAssembly("WordSoul.Infrastructure.PostgreSql"));
        return new WordSoulDbContext(builder.Options);
    }

    [Fact]
    public async Task AdvisoryLock_SameResourceKey_BlocksUntilFirstTransactionCompletes()
    {
        var lockProvider = new DbTransactionLockProvider();
        var resourceKey = $"test:budget-lock:{Guid.NewGuid():N}";

        var tx1Acquired = new TaskCompletionSource<bool>();
        var tx2Started = new TaskCompletionSource<bool>();
        var tx1CanRelease = new TaskCompletionSource<bool>();
        var tx2AcquiredTime = DateTime.MinValue;
        var tx1ReleaseTime = DateTime.MinValue;

        // Task 1: Holds lock for a controlled period
        var task1 = Task.Run(async () =>
        {
            await using var ctx1 = CreateContext();
            await using var tx1 = await ctx1.Database.BeginTransactionAsync();
            var acquired = await lockProvider.AcquireLockAsync(ctx1, tx1, resourceKey, DbLockMode.Exclusive, 10);
            tx1Acquired.SetResult(acquired);

            // Wait until signaled to release
            await tx1CanRelease.Task;
            tx1ReleaseTime = DateTime.UtcNow;
            await tx1.CommitAsync();
        });

        // Task 2: Attempts to acquire same lock
        var task2 = Task.Run(async () =>
        {
            // Wait for tx1 to acquire first
            await tx1Acquired.Task;
            await using var ctx2 = CreateContext();
            await using var tx2 = await ctx2.Database.BeginTransactionAsync();
            tx2Started.SetResult(true);

            // This should block until tx1 commits
            var acquired = await lockProvider.AcquireLockAsync(ctx2, tx2, resourceKey, DbLockMode.Exclusive, 10);
            tx2AcquiredTime = DateTime.UtcNow;
            await tx2.CommitAsync();
            return acquired;
        });

        await tx2Started.Task;
        // Delay slightly to confirm task2 is genuinely blocked waiting on the lock
        await Task.Delay(200);

        // Signal task 1 to release
        tx1CanRelease.SetResult(true);

        await Task.WhenAll(task1, task2);

        var task2Acquired = await task2;
        task2Acquired.Should().BeTrue();
        tx2AcquiredTime.Should().BeOnOrAfter(tx1ReleaseTime, "Transaction 2 must acquire the advisory lock strictly AFTER transaction 1 releases it");
    }

    [Fact]
    public async Task AdvisoryLock_DifferentResourceKeys_DoNotBlockEachOther()
    {
        var lockProvider = new DbTransactionLockProvider();
        var keyA = $"test:resource-A:{Guid.NewGuid():N}";
        var keyB = $"test:resource-B:{Guid.NewGuid():N}";

        await using var ctx1 = CreateContext();
        await using var tx1 = await ctx1.Database.BeginTransactionAsync();
        var lockedA = await lockProvider.AcquireLockAsync(ctx1, tx1, keyA, DbLockMode.Exclusive, 10);
        lockedA.Should().BeTrue();

        // Concurrently acquire key B
        var sw = Stopwatch.StartNew();
        await using var ctx2 = CreateContext();
        await using var tx2 = await ctx2.Database.BeginTransactionAsync();
        var lockedB = await lockProvider.AcquireLockAsync(ctx2, tx2, keyB, DbLockMode.Exclusive, 10);
        sw.Stop();

        lockedB.Should().BeTrue();
        sw.ElapsedMilliseconds.Should().BeLessThan(1000, "Different advisory keys must not block each other");

        await tx1.CommitAsync();
        await tx2.CommitAsync();
    }
}
