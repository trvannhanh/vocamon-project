using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using WordSoul.Application.Common;
using WordSoul.Application.DTOs.Battle;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Tests.Persistence;

public sealed class MatchExpirationServiceTests
{
    [Fact]
    public async Task CreatePveSession_WhenActiveMatchExists_ReturnsStableConflict()
    {
        var nowUtc = new DateTime(2026, 9, 7, 12, 0, 0, DateTimeKind.Utc);
        await using var db = CreateContext();
        var active = Match(BattleStatus.InProgress, nowUtc.AddMinutes(-1));
        db.BattleSessions.Add(active);
        await db.SaveChangesAsync();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = ArenaService(db, cache, nowUtc);

        var action = () => service.CreateSessionAsync(new StartArenaBattleRequestDto
        {
            GymLeaderId = 2,
            SelectedPetIds = [1, 2, 3]
        }, active.ChallengerUserId);

        var error = await action.Should().ThrowAsync<ActiveMatchExistsException>();
        error.Which.Code.Should().Be(ErrorCodes.ActiveMatchExists);
        error.Which.ActiveMatchId.Should().Be(active.Id);
    }

    [Fact]
    public async Task CreatePveSession_BeforeAbsoluteCooldown_ReturnsAvailableAtUtc()
    {
        var nowUtc = new DateTime(2026, 9, 7, 12, 0, 15, DateTimeKind.Utc);
        await using var db = CreateContext();
        var progress = new UserGymProgress
        {
            UserId = 1,
            GymLeaderId = 2,
            Status = GymStatus.Unlocked
        };
        progress.RecordBattleOutcome(BattleRetryPolicy.Decide(
            BattleRetryOutcomes.Defeat, nowUtc.AddSeconds(-15)));
        db.UserGymProgresses.Add(progress);
        await db.SaveChangesAsync();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = ArenaService(db, cache, nowUtc);

        var action = () => service.CreateSessionAsync(new StartArenaBattleRequestDto
        {
            GymLeaderId = 2,
            SelectedPetIds = [1, 2, 3]
        }, 1);

        var error = await action.Should().ThrowAsync<RoomCooldownActiveException>();
        error.Which.Code.Should().Be(ErrorCodes.RoomCooldownActive);
        error.Which.AvailableAtUtc.Should().Be(new DateTime(
            2026, 9, 7, 12, 0, 30, DateTimeKind.Utc));
    }

    [Fact]
    public async Task SubmitAnswer_AfterVictory_IsRejectedWithStableError()
    {
        var nowUtc = new DateTime(2026, 9, 5, 12, 0, 0, DateTimeKind.Utc);
        await using var db = CreateContext();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var match = Match(BattleStatus.InProgress, nowUtc.AddMinutes(-1));
        match.TransitionTo(BattleStatus.Victory, nowUtc);
        db.BattleSessions.Add(match);
        await db.SaveChangesAsync();
        var service = new ArenaBattleService(
            db,
            NullLogger<ArenaBattleService>.Instance,
            cache,
            Mock.Of<IPetCombatAssetVerifier>(),
            Mock.Of<IBattleQuestionSetProvider>(),
            Mock.Of<IPetEffectCatalogService>(),
            Mock.Of<ICombatRulesetCatalogService>(),
            Mock.Of<IRoomUnlockEvaluator>(),
            Mock.Of<IRoomUnlockService>(),
            new FixedTimeProvider(nowUtc));

        var action = () => service.SubmitAnswerAsync(
            new SubmitRoundAnswerDto { BattleSessionId = match.Id },
            match.ChallengerUserId);

        var error = await action.Should().ThrowAsync<MatchAlreadyFinalizedException>();
        error.Which.Code.Should().Be(ErrorCodes.MatchAlreadyFinalized);
    }

    [Fact]
    public async Task ExpireDueMatches_ExpiresAbsoluteAndPausedDeadlinesOnly()
    {
        var nowUtc = new DateTime(2026, 9, 5, 12, 0, 0, DateTimeKind.Utc);
        await using var db = CreateContext();

        var absoluteDue = Match(BattleStatus.InProgress, nowUtc.AddMinutes(-15));
        var pausedDue = Match(BattleStatus.InProgress, nowUtc.AddMinutes(-6));
        pausedDue.TransitionTo(BattleStatus.Paused, nowUtc.AddMinutes(-5));
        var active = Match(BattleStatus.InProgress, nowUtc.AddMinutes(-1));
        var terminal = Match(BattleStatus.InProgress, nowUtc.AddMinutes(-20));
        terminal.TransitionTo(BattleStatus.Victory, nowUtc.AddMinutes(-19));
        db.BattleSessions.AddRange(absoluteDue, pausedDue, active, terminal);
        await db.SaveChangesAsync();

        var service = new MatchExpirationService(db, new FixedTimeProvider(nowUtc));
        var count = await service.ExpireDueMatchesAsync();

        count.Should().Be(2);
        absoluteDue.Status.Should().Be(BattleStatus.Expired);
        pausedDue.Status.Should().Be(BattleStatus.Expired);
        active.Status.Should().Be(BattleStatus.InProgress);
        terminal.Status.Should().Be(BattleStatus.Victory);
    }

    [Fact]
    public async Task SystemFault_RecordsImmediateRetryAndPendingRefundWithoutCountingAttempt()
    {
        var nowUtc = new DateTime(2026, 9, 7, 12, 0, 0, DateTimeKind.Utc);
        await using var db = CreateContext();
        var match = Match(BattleStatus.InProgress, nowUtc.AddMinutes(-1));
        match.GymLeaderId = 9;
        db.BattleSessions.Add(match);
        db.UserGymProgresses.Add(new UserGymProgress
        {
            UserId = match.ChallengerUserId,
            GymLeaderId = 9,
            Status = GymStatus.Unlocked
        });
        await db.SaveChangesAsync();

        var service = new MatchExpirationService(db, new FixedTimeProvider(nowUtc));
        var cancelled = await service.CancelPveForSystemFaultAsync(match.Id);

        cancelled.Should().BeTrue();
        match.Status.Should().Be(BattleStatus.Expired);
        match.RetryOutcomeCode.Should().Be(BattleRetryOutcomes.SystemFault);
        match.RetryAvailableAtUtc.Should().Be(nowUtc);
        match.StaminaRefundRequired.Should().BeTrue();
        var progress = await db.UserGymProgresses.SingleAsync();
        progress.TotalAttempts.Should().Be(0);
        progress.LastBattleOutcomeCode.Should().Be(BattleRetryOutcomes.SystemFault);
        progress.RetryAvailableAtUtc.Should().Be(nowUtc);
    }

    private static BattleSession Match(BattleStatus status, DateTime startedAtUtc)
    {
        var session = new BattleSession { ChallengerUserId = 1 };
        session.InitializeLifecycle(startedAtUtc, status);
        return session;
    }

    private static WordSoulDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase($"match-expiration-{Guid.NewGuid():N}")
            .Options;
        return new WordSoulDbContext(options);
    }

    private static ArenaBattleService ArenaService(
        WordSoulDbContext db,
        IMemoryCache cache,
        DateTime nowUtc) => new(
            db,
            NullLogger<ArenaBattleService>.Instance,
            cache,
            Mock.Of<IPetCombatAssetVerifier>(),
            Mock.Of<IBattleQuestionSetProvider>(),
            Mock.Of<IPetEffectCatalogService>(),
            Mock.Of<ICombatRulesetCatalogService>(),
            Mock.Of<IRoomUnlockEvaluator>(),
            Mock.Of<IRoomUnlockService>(),
            new FixedTimeProvider(nowUtc));

    private sealed class FixedTimeProvider(DateTime utcNow) : ITimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }

}
