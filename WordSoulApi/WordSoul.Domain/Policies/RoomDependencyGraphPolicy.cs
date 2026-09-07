namespace WordSoul.Domain.Policies;

public static class RoomDependencyGraphPolicy
{
    public const string ContractVersion = "M08-ROOM-DEPENDENCY-GRAPH-1.0";

    public static RoomDependencyGraphAnalysis Analyze(IEnumerable<RoomDependencyNode> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var nodes = source.ToList();
        var duplicateIds = nodes.GroupBy(node => node.RoomId)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .OrderBy(id => id)
            .ToArray();
        if (duplicateIds.Length > 0)
            throw new RoomDependencyGraphValidationException(
                "DUPLICATE_ROOM_ID", duplicateIds, "Room IDs must be unique.");

        var byId = nodes.ToDictionary(node => node.RoomId);
        var missing = nodes
            .Where(node => node.PrerequisiteRoomId is int prerequisiteId && !byId.ContainsKey(prerequisiteId))
            .Select(node => node.RoomId)
            .OrderBy(id => id)
            .ToArray();
        if (missing.Length > 0)
            throw new RoomDependencyGraphValidationException(
                "MISSING_PREREQUISITE", missing, "Every prerequisite must reference an existing room.");

        var selfDependent = nodes
            .Where(node => node.PrerequisiteRoomId == node.RoomId)
            .Select(node => node.RoomId)
            .OrderBy(id => id)
            .ToArray();
        if (selfDependent.Length > 0)
            throw new RoomDependencyGraphValidationException(
                "SELF_DEPENDENCY", selfDependent, "A room cannot depend on itself.");

        var children = nodes.ToDictionary(node => node.RoomId, _ => new List<int>());
        var inDegree = nodes.ToDictionary(node => node.RoomId, _ => 0);
        foreach (var node in nodes.Where(node => node.PrerequisiteRoomId.HasValue))
        {
            children[node.PrerequisiteRoomId!.Value].Add(node.RoomId);
            inDegree[node.RoomId]++;
        }

        var ready = new SortedSet<(int Order, int RoomId)>(
            nodes.Where(node => inDegree[node.RoomId] == 0)
                .Select(node => (node.GymOrder, node.RoomId)));
        var topologicalOrder = new List<int>(nodes.Count);
        while (ready.Count > 0)
        {
            var current = ready.Min;
            ready.Remove(current);
            topologicalOrder.Add(current.RoomId);
            foreach (var childId in children[current.RoomId])
            {
                inDegree[childId]--;
                if (inDegree[childId] == 0)
                    ready.Add((byId[childId].GymOrder, childId));
            }
        }

        if (topologicalOrder.Count != nodes.Count)
        {
            var cycleRooms = inDegree.Where(pair => pair.Value > 0)
                .Select(pair => pair.Key)
                .OrderBy(id => id)
                .ToArray();
            throw new RoomDependencyGraphValidationException(
                "DEPENDENCY_CYCLE", cycleRooms, "Room dependency graph must be acyclic.");
        }

        var effectivePrerequisites = new Dictionary<int, int?>(nodes.Count);
        foreach (var node in nodes)
        {
            var prerequisiteId = node.PrerequisiteRoomId;
            while (prerequisiteId is int candidateId && !byId[candidateId].IsActive)
                prerequisiteId = byId[candidateId].PrerequisiteRoomId;
            effectivePrerequisites[node.RoomId] = prerequisiteId;
        }

        return new(topologicalOrder, effectivePrerequisites);
    }
}

public sealed record RoomDependencyNode(
    int RoomId,
    int GymOrder,
    bool IsActive,
    int? PrerequisiteRoomId);

public sealed record RoomDependencyGraphAnalysis(
    IReadOnlyList<int> TopologicalOrder,
    IReadOnlyDictionary<int, int?> EffectivePrerequisiteByRoomId);

public sealed class RoomDependencyGraphValidationException(
    string code,
    IReadOnlyList<int> roomIds,
    string message) : InvalidOperationException(message)
{
    public string Code { get; } = code;
    public IReadOnlyList<int> RoomIds { get; } = roomIds;
}
