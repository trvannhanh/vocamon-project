using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WordSoul.Api.Errors;
using WordSoul.Application.Common;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.Admin;
using WordSoul.Application.Exceptions;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M12CrossFunctional")]
public sealed class UserUsageBudgetServiceTests
{
    private static readonly DateTime BaseNow = new(2026, 11, 30, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ReserveAndComplete_UpdatesLedgerAndMonthlySummary()
    {
        await using var db = CreateContext();
        await SeedUserAsync(db, 1);
        var service = CreateService(db, new MutableTimeProvider(BaseNow));

        var reservation = await service.ReserveAsync(
            userId: 1,
            UserUsageCapability.AiLanguageCoach,
            operationId: "op-1",
            providerCode: "GOOGLE_GEMINI",
            modelVersion: "gemini-4-neon",
            estimatedUnits: 1000,
            estimatedMicroUsd: 15_000);

        reservation.IsDuplicateReplay.Should().BeFalse();
        reservation.ReservedMicroUsd.Should().Be(15_000);

        await service.CompleteAsync(reservation.LedgerId, actualUnits: 420, actualMicroUsd: 6_300);

        var entry = await db.UserUsageLedgerEntries.SingleAsync();
        entry.Status.Should().Be(UserUsageEntryStatus.Succeeded);
        entry.Units.Should().Be(420);
        entry.FinalMicroUsd.Should().Be(6_300);

        var snapshot = await service.GetUserSnapshotAsync(1);
        snapshot.TierCode.Should().Be("Free");
        snapshot.MonthlyUsedMicroUsd.Should().Be(6_300);
        snapshot.EffectiveMonthlyBudgetMicroUsd.Should().Be(150_000);
        var coachCap = snapshot.Capabilities.Single(c => c.Capability == UserUsageCapability.AiLanguageCoach);
        coachCap.DailyUsed.Should().Be(1);
        coachCap.DailyRemaining.Should().Be(9);
        coachCap.MonthlyRequests.Should().Be(1);
    }

    [Fact]
    public async Task Reserve_SameOperationId_ReturnsIdempotentReplayWithoutDoubleCharging()
    {
        await using var db = CreateContext();
        await SeedUserAsync(db, 1);
        var service = CreateService(db, new MutableTimeProvider(BaseNow));

        var first = await service.ReserveAsync(1, UserUsageCapability.AiLanguageCoach, "op-dup", "GOOGLE_GEMINI", "gemini-4-neon", 500, 10_000);
        var second = await service.ReserveAsync(1, UserUsageCapability.AiLanguageCoach, "op-dup", "GOOGLE_GEMINI", "gemini-4-neon", 500, 10_000);

        first.IsDuplicateReplay.Should().BeFalse();
        second.IsDuplicateReplay.Should().BeTrue();
        second.LedgerId.Should().Be(first.LedgerId);

        var summary = await db.UserMonthlyUsageSummaries.SingleAsync();
        summary.RequestCount.Should().Be(1);
        summary.UsedMicroUsd.Should().Be(10_000);
    }

    [Fact]
    public async Task Complete_WithCacheHit_RefundsReservedCostAndTracksCacheHitCount()
    {
        await using var db = CreateContext();
        await SeedUserAsync(db, 1);
        var service = CreateService(db, new MutableTimeProvider(BaseNow));

        var reservation = await service.ReserveAsync(1, UserUsageCapability.AiLanguageCoach, "op-cache", "GOOGLE_GEMINI", "gemini-4-neon", 500, 10_000);
        await service.CompleteAsync(reservation.LedgerId, actualUnits: 0, actualMicroUsd: 0, cacheHit: true);

        var summary = await db.UserMonthlyUsageSummaries.SingleAsync();
        summary.UsedMicroUsd.Should().Be(0);
        summary.CacheHitCount.Should().Be(1);
        summary.RequestCount.Should().Be(1);
    }

    [Fact]
    public async Task Release_RefundsReservedBudgetAndDecrementsRequestCount()
    {
        await using var db = CreateContext();
        await SeedUserAsync(db, 1);
        var service = CreateService(db, new MutableTimeProvider(BaseNow));

        var reservation = await service.ReserveAsync(1, UserUsageCapability.Pronunciation, "op-rel", "AZURE", "speech-v1", 10, 5_000);
        await service.ReleaseAsync(reservation.LedgerId);

        var entry = await db.UserUsageLedgerEntries.SingleAsync();
        entry.Status.Should().Be(UserUsageEntryStatus.Released);
        var summary = await db.UserMonthlyUsageSummaries.SingleAsync();
        summary.UsedMicroUsd.Should().Be(0);
        summary.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task Reserve_ExceedingMonthlyBudget_ThrowsAndRecordsBlockedAudit()
    {
        await using var db = CreateContext();
        await SeedUserAsync(db, 1);
        var service = CreateService(db, new MutableTimeProvider(BaseNow));

        var first = await service.ReserveAsync(1, UserUsageCapability.AiLanguageCoach, "op-m1", "GOOGLE_GEMINI", "gemini-4-neon", 1000, 140_000);
        first.WarningThresholdCrossed.Should().BeTrue(); // 140k >= 80% of 150k

        var act = () => service.ReserveAsync(1, UserUsageCapability.AiLanguageCoach, "op-m2", "GOOGLE_GEMINI", "gemini-4-neon", 1000, 20_000);
        var err = await act.Should().ThrowAsync<UserBudgetExceededException>();
        err.Which.Code.Should().Be(ErrorCodes.UserBudgetExceeded);

        var summary = await db.UserMonthlyUsageSummaries.SingleAsync();
        summary.BlockedCount.Should().Be(1);
        db.UserUsageLedgerEntries.Should().ContainSingle(e => e.Status == UserUsageEntryStatus.Blocked);
    }

    [Fact]
    public async Task Reserve_ExceedingDailyQuota_ThrowsDailyQuotaExceeded()
    {
        await using var db = CreateContext();
        await SeedUserAsync(db, 1);
        var service = CreateService(db, new MutableTimeProvider(BaseNow));

        await service.UpsertUserPolicyAsync(1, adminUserId: 99, new UpdateUserBudgetPolicyRequestDto
        {
            TierCode = "Free",
            DailyAiCoachLimitOverride = 2
        });

        await service.ReserveAsync(1, UserUsageCapability.AiLanguageCoach, "d1", "GOOGLE_GEMINI", "gemini-4-neon", 10, 100);
        await service.ReserveAsync(1, UserUsageCapability.AiLanguageCoach, "d2", "GOOGLE_GEMINI", "gemini-4-neon", 10, 100);

        var act = () => service.ReserveAsync(1, UserUsageCapability.AiLanguageCoach, "d3", "GOOGLE_GEMINI", "gemini-4-neon", 10, 100);
        var err = await act.Should().ThrowAsync<UserBudgetExceededException>();
        err.Which.Code.Should().Be(ErrorCodes.UserDailyQuotaExceeded);
    }

    [Fact]
    public async Task Reserve_WhenUserAiBlocked_RespectsExpiry()
    {
        await using var db = CreateContext();
        await SeedUserAsync(db, 1);
        var time = new MutableTimeProvider(BaseNow);
        var service = CreateService(db, time);

        await service.UpsertUserPolicyAsync(1, adminUserId: 99, new UpdateUserBudgetPolicyRequestDto
        {
            TierCode = "ProLearner",
            IsAiBlocked = true,
            BlockedReason = "Abuse spike",
            BlockedUntilUtc = BaseNow.AddHours(2)
        });

        await FluentActions.Invoking(() =>
                service.ReserveAsync(1, UserUsageCapability.AiLanguageCoach, "blk-1", "GOOGLE_GEMINI", "gemini-4-neon", 10, 100))
            .Should().ThrowAsync<UserBudgetExceededException>()
            .Where(e => e.Code == ErrorCodes.UserAiBlocked);

        // Advance past BlockedUntilUtc
        time.UtcNow = BaseNow.AddHours(3);
        var allowed = await service.ReserveAsync(1, UserUsageCapability.AiLanguageCoach, "blk-2", "GOOGLE_GEMINI", "gemini-4-neon", 10, 100);
        allowed.IsDuplicateReplay.Should().BeFalse();
    }

    [Fact]
    public async Task ReleaseExpiredReservations_FreesStaleEntries()
    {
        await using var db = CreateContext();
        await SeedUserAsync(db, 1);
        var time = new MutableTimeProvider(BaseNow);
        var service = CreateService(db, time);

        await service.ReserveAsync(1, UserUsageCapability.AiLanguageCoach, "stale-1", "GOOGLE_GEMINI", "gemini-4-neon", 100, 50_000);
        time.UtcNow = BaseNow.AddMinutes(10);

        var releasedCount = await service.ReleaseExpiredReservationsAsync();
        releasedCount.Should().Be(1);

        var summary = await db.UserMonthlyUsageSummaries.SingleAsync();
        summary.UsedMicroUsd.Should().Be(0);
        summary.RequestCount.Should().Be(0);
    }

    [Fact]
    public void ApiErrorCatalog_MapsUserBudgetErrorCodes()
    {
        ApiErrorCatalog.ForApplicationCode(ErrorCodes.UserBudgetExceeded).Status.Should().Be(429);
        ApiErrorCatalog.ForApplicationCode(ErrorCodes.UserDailyQuotaExceeded).Status.Should().Be(429);
        ApiErrorCatalog.ForApplicationCode(ErrorCodes.UserAiBlocked).Status.Should().Be(403);
    }

    private static async Task SeedUserAsync(WordSoulDbContext db, int userId)
    {
        db.Users.Add(new User
        {
            Id = userId,
            Email = $"user{userId}@example.com",
            Username = $"user{userId}"
        });
        await db.SaveChangesAsync();
    }

    private static UserUsageBudgetService CreateService(WordSoulDbContext db, ITimeProvider timeProvider) => new(
        db,
        timeProvider,
        Options.Create(new UserBudgetOptions()));

    private static WordSoulDbContext CreateContext() => new(
        new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase($"user-budget-{Guid.NewGuid():N}")
            .Options);

    private sealed class MutableTimeProvider(DateTime utcNow) : ITimeProvider
    {
        public DateTime UtcNow { get; set; } = utcNow;
    }
}
