using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Policies;

namespace WordSoul.IntegrationTests.Persistence;

[Trait("Suite", "M08FirstClear")]
public sealed class PveRoomFirstClearPersistenceTests : IntegrationTestBase
{
    private static readonly DateTime ClearedAtUtc =
        new(2026, 9, 7, 13, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task SameUserAndRoom_CannotStoreTwoFirstClearSignals()
    {
        _context.PveRoomFirstClearedOutboxMessages.Add(Signal(Guid.NewGuid(), 10));
        await _context.SaveChangesAsync();
        _context.PveRoomFirstClearedOutboxMessages.Add(Signal(Guid.NewGuid(), 11));

        await Assert.ThrowsAsync<DbUpdateException>(() => _context.SaveChangesAsync());
    }

    [Fact]
    public async Task FirstClearSignal_PersistsTraceWithoutMutatingAssets()
    {
        var eventId = Guid.NewGuid();
        _context.PveRoomFirstClearedOutboxMessages.Add(Signal(eventId, 10));

        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var stored = await _context.PveRoomFirstClearedOutboxMessages.SingleAsync();
        Assert.Equal(eventId, stored.EventId);
        Assert.Equal(PveRoomProgressPolicy.RewardDispositionPending, stored.RewardDisposition);
        Assert.Null(stored.DispatchedAtUtc);
        Assert.Empty(_context.UserAchievements);
        Assert.Empty(_context.UserItems);
    }

    private static PveRoomFirstClearedOutboxMessage Signal(Guid eventId, int battleSessionId) =>
        PveRoomFirstClearedOutboxMessage.Create(
            eventId,
            userId: 1,
            gymLeaderId: 2,
            battleSessionId,
            ClearedAtUtc,
            scorePercent: 80,
            starRating: 3,
            PveRoomProgressPolicy.ContractVersion,
            PveRoomProgressPolicy.RewardDispositionPending,
            "{}");
}
