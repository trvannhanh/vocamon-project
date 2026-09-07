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
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Tests.Persistence;

public sealed class MatchExpirationServiceTests
{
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

    private sealed class FixedTimeProvider(DateTime utcNow) : ITimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }

}
