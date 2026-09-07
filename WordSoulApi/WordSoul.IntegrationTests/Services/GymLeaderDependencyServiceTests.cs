using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WordSoul.Application.DTOs.Gym;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Policies;
using WordSoul.Infrastructure.Persistence;
using WordSoul.IntegrationTests.Fakes;

namespace WordSoul.IntegrationTests.Services;

[Trait("Suite", "M08RoomDependency")]
public sealed class GymLeaderDependencyServiceTests : IntegrationTestBase
{
    [Fact]
    public async Task AdminUpdateThatCreatesCycle_IsRejectedWithoutPersistence()
    {
        var first = Room(931, 1, null);
        var second = Room(932, 2, first.Id);
        var third = Room(933, 3, second.Id);
        _context.AddRange(first, second, third);
        await _context.SaveChangesAsync();
        var evaluator = new RoomUnlockEvaluator(_context, new FakeTimeProvider());
        var service = new GymLeaderService(
            _context,
            NullLogger<GymLeaderService>.Instance,
            evaluator,
            new StaticRoomUnlockService());

        var error = await Assert.ThrowsAsync<RoomDependencyGraphValidationException>(() =>
            service.AdminUpdateRoomDependencyAsync(first.Id, new RoomDependencyUpdateDto
            {
                IsActive = true,
                PrerequisiteRoomId = third.Id
            }));

        Assert.Equal("DEPENDENCY_CYCLE", error.Code);
        _context.ChangeTracker.Clear();
        Assert.Null((await _context.GymLeaders.SingleAsync(room => room.Id == first.Id))
            .PrerequisiteGymLeaderId);
    }

    [Fact]
    public async Task AdminCanDeactivateRoom_WhenResultingGraphRemainsValid()
    {
        var first = Room(941, 1, null);
        var second = Room(942, 2, first.Id);
        _context.AddRange(first, second);
        await _context.SaveChangesAsync();
        var evaluator = new RoomUnlockEvaluator(_context, new FakeTimeProvider());
        var service = new GymLeaderService(
            _context,
            NullLogger<GymLeaderService>.Instance,
            evaluator,
            new StaticRoomUnlockService());

        var result = await service.AdminUpdateRoomDependencyAsync(second.Id,
            new RoomDependencyUpdateDto
            {
                IsActive = false,
                PrerequisiteRoomId = first.Id
            });

        Assert.False(result.IsActive);
        Assert.Equal(first.Id, result.PrerequisiteRoomId);
        Assert.False((await _context.GymLeaders.SingleAsync(room => room.Id == second.Id)).IsActive);
    }

    private static GymLeader Room(int id, int order, int? prerequisiteId) => new()
    {
        Id = id,
        GymOrder = order,
        Name = $"Dependency room {order}",
        Title = "Test room",
        Description = "Dependency graph integration test",
        BadgeName = $"Badge {order}",
        PrerequisiteGymLeaderId = prerequisiteId,
        UnlockCriteriaVersion = RoomUnlockPolicy.ContractVersion
    };
}
