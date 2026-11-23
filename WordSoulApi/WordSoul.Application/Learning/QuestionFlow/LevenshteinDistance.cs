namespace WordSoul.Application.Learning.QuestionFlow;

/// <summary>
/// Standard Wagner–Fischer edit-distance computation with an adaptive
/// near-miss threshold that narrows for short words to prevent false
/// positives (e.g. "cat" ↔ "car" is distance 1, but should count as wrong).
/// </summary>
public static class LevenshteinDistance
{
    /// <summary>
    /// Computes the minimum number of single-character edits (insert, delete,
    /// substitute) required to change <paramref name="source"/> into
    /// <paramref name="target"/>.
    /// </summary>
    public static int Compute(string? source, string? target)
    {
        if (string.IsNullOrEmpty(source))
            return target?.Length ?? 0;
        if (string.IsNullOrEmpty(target))
            return source.Length;

        var s = source.Trim();
        var t = target.Trim();

        var m = s.Length;
        var n = t.Length;

        if (m == 0) return n;
        if (n == 0) return m;

        var prev = new int[n + 1];
        var curr = new int[n + 1];

        for (var j = 0; j <= n; j++)
            prev[j] = j;

        for (var i = 1; i <= m; i++)
        {
            curr[0] = i;
            for (var j = 1; j <= n; j++)
            {
                var cost = char.ToLowerInvariant(s[i - 1]) == char.ToLowerInvariant(t[j - 1]) ? 0 : 1;
                curr[j] = Math.Min(
                    Math.Min(curr[j - 1] + 1, prev[j] + 1),
                    prev[j - 1] + cost);
            }

            for (var j = 0; j <= n; j++)
            {
                prev[j] = curr[j];
            }
        }

        return prev[n];
    }

    /// <summary>
    /// Returns the maximum Levenshtein distance that still qualifies as a
    /// near-miss for a word of the given length.
    /// <list type="bullet">
    ///   <item>Length ≤ 3 → 0 (no near-miss; too easy to confuse distinct words)</item>
    ///   <item>Length 4–5 → 1</item>
    ///   <item>Length ≥ 6 → 2</item>
    /// </list>
    /// </summary>
    public static int NearMissThreshold(int wordLength) => wordLength switch
    {
        <= 3 => 0,
        <= 5 => 1,
        _ => 2,
    };

    /// <summary>
    /// Determines whether <paramref name="answer"/> is a near-miss of
    /// <paramref name="correct"/> (wrong but close enough to be a typo).
    /// </summary>
    public static bool IsNearMiss(
        string answer,
        string correct,
        out int distance)
    {
        distance = Compute(answer, correct);
        if (distance == 0) return false; // exact match
        return distance <= NearMissThreshold(correct.Trim().Length);
    }
}
