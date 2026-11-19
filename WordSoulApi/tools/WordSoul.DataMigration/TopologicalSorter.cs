using System;
using System.Collections.Generic;
using System.Linq;

namespace WordSoul.DataMigration;

public static class TopologicalSorter
{
    public static List<TableMetadata> Sort(List<TableMetadata> tables, List<ForeignKeyMetadata> foreignKeys)
    {
        var tableDict = tables.ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);

        // Map dependencies (Table -> Tables it depends on)
        var dependencies = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in tables)
        {
            dependencies[t.Name] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        foreach (var fk in foreignKeys)
        {
            if (tableDict.ContainsKey(fk.DependentTable) && tableDict.ContainsKey(fk.ReferencedTable))
            {
                // Ignore self-references (e.g. GymLeaders -> GymLeaders, Vocabularies -> Vocabularies)
                if (!fk.DependentTable.Equals(fk.ReferencedTable, StringComparison.OrdinalIgnoreCase))
                {
                    dependencies[fk.DependentTable].Add(fk.ReferencedTable);
                }
            }
        }

        // Kahn's algorithm for topological sorting
        var inDegree = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var dependents = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var t in tables)
        {
            inDegree[t.Name] = dependencies[t.Name].Count;
            dependents[t.Name] = new List<string>();
        }

        foreach (var (dependentTable, referencedTables) in dependencies)
        {
            foreach (var refTable in referencedTables)
            {
                dependents[refTable].Add(dependentTable);
            }
        }

        var queue = new Queue<string>(inDegree.Where(kv => kv.Value == 0).Select(kv => kv.Key));
        var sorted = new List<TableMetadata>();

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            sorted.Add(tableDict[current]);

            foreach (var next in dependents[current])
            {
                inDegree[next]--;
                if (inDegree[next] == 0)
                {
                    queue.Enqueue(next);
                }
            }
        }

        // If there are remaining tables with cycles, append them
        if (sorted.Count < tables.Count)
        {
            var remaining = tables.Where(t => !sorted.Contains(t)).ToList();
            Console.WriteLine($"[WARN] Found {remaining.Count} table(s) involved in dependency cycles: {string.Join(", ", remaining.Select(r => r.Name))}");
            sorted.AddRange(remaining);
        }

        return sorted;
    }
}
