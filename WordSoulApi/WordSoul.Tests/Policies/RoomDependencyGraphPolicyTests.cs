using WordSoul.Domain.Policies;

namespace WordSoul.Tests.Policies;

public sealed class RoomDependencyGraphPolicyTests
{
    [Fact]
    public void Cycle_IsRejectedWithEveryAffectedRoom()
    {
        var rooms = new[]
        {
            new RoomDependencyNode(1, 1, true, 3),
            new RoomDependencyNode(2, 2, true, 1),
            new RoomDependencyNode(3, 3, true, 2)
        };

        var error = Assert.Throws<RoomDependencyGraphValidationException>(
            () => RoomDependencyGraphPolicy.Analyze(rooms));

        Assert.Equal("DEPENDENCY_CYCLE", error.Code);
        Assert.Equal([1, 2, 3], error.RoomIds);
    }

    [Fact]
    public void BranchingGraph_HasDeterministicTopologicalOrder()
    {
        var rooms = new[]
        {
            new RoomDependencyNode(4, 4, true, 2),
            new RoomDependencyNode(1, 1, true, null),
            new RoomDependencyNode(3, 3, true, 1),
            new RoomDependencyNode(2, 2, true, 1)
        };

        var result = RoomDependencyGraphPolicy.Analyze(rooms);

        Assert.Equal([1, 2, 3, 4], result.TopologicalOrder);
    }

    [Fact]
    public void InactiveChain_IsBypassedToNearestActiveAncestor()
    {
        var rooms = new[]
        {
            new RoomDependencyNode(1, 1, true, null),
            new RoomDependencyNode(2, 2, false, 1),
            new RoomDependencyNode(3, 3, false, 2),
            new RoomDependencyNode(4, 4, true, 3)
        };

        var result = RoomDependencyGraphPolicy.Analyze(rooms);

        Assert.Equal(1, result.EffectivePrerequisiteByRoomId[4]);
        Assert.Equal(1, result.EffectivePrerequisiteByRoomId[2]);
    }
}
