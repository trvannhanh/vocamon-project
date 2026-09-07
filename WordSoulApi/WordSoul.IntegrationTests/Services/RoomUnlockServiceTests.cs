using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;
using WordSoul.Infrastructure.Persistence;
using WordSoul.IntegrationTests.Fakes;

namespace WordSoul.IntegrationTests.Services;

[Trait("Suite", "M08IdempotentRoomUnlock")]
public sealed class RoomUnlockServiceTests : IntegrationTestBase
{
    [Fact]
    public async Task EligibleRoom_CreatesOneProgressAndOneDurableEvent()
    {
        var user = new User { Email = "unlock-once@example.test" };
        var room = Room(921, 1, 1, 0, null);
        _context.AddRange(user, room);
        await _context.SaveChangesAsync();
        var now = new DateTime(2026, 9, 7, 8, 0, 0, DateTimeKind.Utc);
        var service = Service(now);

        var result = await service.RecordEligibleAsync(
            user.Id, room.Id, RoomUnlockTriggerSources.LevelUp);

        Assert.Equal("NEWLY_UNLOCKED", result.Status);
        var progress = await _context.UserGymProgresses.SingleAsync();
        var outbox = await _context.RoomUnlockedOutboxMessages.SingleAsync();
        Assert.Equal(GymStatus.Unlocked, progress.Status);
        Assert.Equal(now, progress.UnlockedAtUtc);
        Assert.Equal(progress.UnlockEventId, outbox.EventId);
        Assert.Contains("currentLevel", progress.UnlockEvidenceJson);
    }

    [Fact]
    public async Task FiveConcurrentRetries_ReturnOneNewAndOneEvent()
    {
        var user = new User { Email = "unlock-concurrent@example.test" };
        var room = Room(922, 1, 1, 0, null);
        _context.AddRange(user, room);
        await _context.SaveChangesAsync();
        var service = Service(new DateTime(2026, 9, 7, 9, 0, 0, DateTimeKind.Utc));

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            service.RecordEligibleAsync(user.Id, room.Id, RoomUnlockTriggerSources.LevelUp)));

        Assert.Single(results, item => item.Status == "NEWLY_UNLOCKED");
        Assert.Equal(4, results.Count(item => item.Status == "ALREADY_UNLOCKED"));
        Assert.Equal(1, await _context.UserGymProgresses.CountAsync());
        Assert.Equal(1, await _context.RoomUnlockedOutboxMessages.CountAsync());
        Assert.Single(results.Select(item => item.EventId).Distinct());
    }

    [Fact]
    public async Task Reconciliation_BackfillsLegacyAndUnlocksEligibleNextRoom()
    {
        var user = new User { Email = "unlock-retroactive@example.test", XP = 500 };
        var first = Room(923, 1, 1, 0, null);
        var second = Room(924, 2, 5, 0, first.Id);
        _context.AddRange(user, first, second);
        await _context.SaveChangesAsync();
        _context.UserGymProgresses.Add(new UserGymProgress
        {
            UserId = user.Id,
            GymLeaderId = first.Id,
            Status = GymStatus.Defeated,
            DefeatedAt = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc)
        });
        await _context.SaveChangesAsync();

        var results = await Service(new DateTime(2026, 9, 7, 10, 0, 0, DateTimeKind.Utc))
            .ReconcileEligibleAsync(user.Id, RoomUnlockTriggerSources.ProgressionReconciliation);

        Assert.Equal(2, results.Count);
        Assert.Equal(2, await _context.UserGymProgresses.CountAsync());
        Assert.Equal(2, await _context.RoomUnlockedOutboxMessages.CountAsync());
        Assert.All(await _context.UserGymProgresses.ToListAsync(), item => Assert.NotNull(item.UnlockEventId));
    }

    [Fact]
    public async Task IneligibleRoom_DoesNotWriteProgressOrEvent()
    {
        var user = new User { Email = "unlock-ineligible@example.test" };
        var room = Room(925, 1, 5, 10, null);
        _context.AddRange(user, room);
        await _context.SaveChangesAsync();

        var result = await Service(DateTime.UtcNow).RecordEligibleAsync(
            user.Id, room.Id, RoomUnlockTriggerSources.LevelUp);

        Assert.Equal("NOT_ELIGIBLE", result.Status);
        Assert.NotEmpty(result.MissingPrerequisites);
        Assert.Empty(_context.UserGymProgresses);
        Assert.Empty(_context.RoomUnlockedOutboxMessages);
    }

    private RoomUnlockService Service(DateTime now) => new(
        _context,
        new RoomUnlockEvaluator(_context, new FakeTimeProvider { UtcNow = now }),
        new FakeTimeProvider { UtcNow = now });

    private static GymLeader Room(int id, int order, int level, int mastered, int? prerequisiteId) => new()
    {
        Id = id,
        GymOrder = order,
        Name = $"Room {order}",
        Title = "Idempotency test",
        Description = "Room unlock service integration test",
        BadgeName = $"Badge {order}",
        RequiredLevel = level,
        RequiredSrsMasteredWords = mastered,
        PrerequisiteGymLeaderId = prerequisiteId,
        UnlockCriteriaVersion = RoomUnlockPolicy.ContractVersion
    };
}
