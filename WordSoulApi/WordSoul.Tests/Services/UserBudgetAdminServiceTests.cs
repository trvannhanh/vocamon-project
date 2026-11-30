using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using WordSoul.Application.Common;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.Admin;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M12CrossFunctional")]
public sealed class UserBudgetAdminServiceTests
{
    private static readonly DateTime Now = new(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task GetOverviewAndGetUsers_AggregateSummariesAndFiltersCorrectly()
    {
        await using var db = CreateContext();
        db.Users.AddRange(
            new User { Id = 1, Username = "alice", Email = "alice@example.com", Role = UserRole.User },
            new User { Id = 2, Username = "bob", Email = "bob@example.com", Role = UserRole.User });
        db.UserBudgetProfiles.Add(new UserBudgetProfile
        {
            UserId = 2,
            TierCode = "ProLearner",
            IsAiBlocked = true,
            BlockedReason = "Spam"
        });
        db.UserMonthlyUsageSummaries.AddRange(
            new UserMonthlyUsageSummary
            {
                UserId = 1, PeriodMonth = "2026-11", Capability = UserUsageCapability.AiLanguageCoach,
                RequestCount = 4, CacheHitCount = 1, TotalUnits = 1200, UsedMicroUsd = 130_000, BlockedCount = 0
            },
            new UserMonthlyUsageSummary
            {
                UserId = 2, PeriodMonth = "2026-11", Capability = UserUsageCapability.Pronunciation,
                RequestCount = 10, CacheHitCount = 0, TotalUnits = 50, UsedMicroUsd = 50_000, BlockedCount = 2
            });
        await db.SaveChangesAsync();

        var service = CreateAdminService(db);

        var overview = await service.GetOverviewAsync("2026-11", top: 5);
        overview.SystemMonthlyBudgetMicroUsd.Should().Be(9_000_000);
        overview.TotalUsersMonthlyUsedMicroUsd.Should().Be(180_000);
        overview.TotalRequests.Should().Be(14);
        overview.TotalCacheHits.Should().Be(1);
        overview.TotalBlockedRequests.Should().Be(2);
        overview.WarningUsersCount.Should().Be(1); // alice: 130k / 150k = 86.67%
        overview.BlockedUsersCount.Should().Be(1); // bob
        overview.TopUsers.First().UserId.Should().Be(1);

        var blockedOnly = await service.GetUsersAsync(onlyBlocked: true, periodMonth: "2026-11");
        blockedOnly.TotalCount.Should().Be(1);
        blockedOnly.Items.Single().Username.Should().Be("bob");

        var searchAlice = await service.GetUsersAsync(search: "alice", tier: "Free", minUtilization: 80m, periodMonth: "2026-11");
        searchAlice.TotalCount.Should().Be(1);
        searchAlice.Items.Single().UtilizationPercent.Should().BeGreaterThanOrEqualTo(80m);
    }

    [Fact]
    public async Task GrantBonusAndUpdateTiers_UpdateLivePolicyAndAuditLogs()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 1, Username = "alice", Email = "alice@example.com" });
        await db.SaveChangesAsync();

        var activityLog = new Mock<IActivityLogService>();
        var budgetService = new UserUsageBudgetService(db, new FixedTimeProvider(Now), Options.Create(new UserBudgetOptions()));
        var adminService = CreateAdminService(db, budgetService, activityLog.Object);

        // Update Free tier live to $0.25 (250,000 micro-USD)
        await adminService.UpdateTiersAsync(adminUserId: 99, new UpdateUserBudgetTiersRequestDto
        {
            Tiers = [new UserBudgetTierConfigDto("Free", 250_000, 15, 40, 8, 0)]
        });

        var afterTierUpdate = await budgetService.GetUserSnapshotAsync(1);
        afterTierUpdate.EffectiveMonthlyBudgetMicroUsd.Should().Be(250_000);

        // Grant +$0.10 bonus -> 350,000 micro-USD override
        var afterBonus = await adminService.GrantBonusAsync(1, adminUserId: 99, new GrantUserBudgetBonusRequestDto
        {
            BonusMicroUsd = 100_000,
            Reason = "Campaign reward"
        });
        afterBonus.EffectiveMonthlyBudgetMicroUsd.Should().Be(350_000);

        activityLog.Verify(x => x.CreateActivityLogAsync(99, "USER_BUDGET_TIERS_UPDATED", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        activityLog.Verify(x => x.CreateActivityLogAsync(99, "USER_BUDGET_BONUS_GRANTED", It.Is<string>(d => d.Contains("BonusMicroUsd=100000")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetUserDetail_MissingUser_ThrowsKeyNotFound()
    {
        await using var db = CreateContext();
        var service = CreateAdminService(db);

        await FluentActions.Invoking(() => service.GetUserDetailAsync(999))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    private static UserBudgetAdminService CreateAdminService(
        WordSoulDbContext db,
        IUserUsageBudgetService? budgetService = null,
        IActivityLogService? activityLog = null)
    {
        var opts = Options.Create(new UserBudgetOptions());
        var time = new FixedTimeProvider(Now);
        return new UserBudgetAdminService(
            db,
            budgetService ?? new UserUsageBudgetService(db, time, opts),
            activityLog ?? Mock.Of<IActivityLogService>(),
            time,
            opts,
            Options.Create(new AiMetricsOptions()));
    }

    private static WordSoulDbContext CreateContext() => new(
        new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase($"user-budget-admin-{Guid.NewGuid():N}")
            .Options);

    private sealed class FixedTimeProvider(DateTime utcNow) : ITimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }
}
