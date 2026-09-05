using WordSoul.Domain.Policies;

namespace WordSoul.Domain.Entities;

public sealed class CombatRulesetVersion
{
    public int Id { get; private set; }
    public string Version { get; private set; } = string.Empty;
    public string SnapshotJson { get; private set; } = string.Empty;
    public string SnapshotDigest { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? ActivatedAtUtc { get; private set; }
    public DateTime? DeactivatedAtUtc { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;

    private CombatRulesetVersion()
    {
    }

    public static CombatRulesetVersion Publish(
        CombatRulesetSnapshot snapshot,
        string createdBy,
        DateTime createdAtUtc)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(createdBy);
        var json = snapshot.ToCanonicalJson();
        return new CombatRulesetVersion
        {
            Version = snapshot.Version,
            SnapshotJson = json,
            SnapshotDigest = CombatRulesetSnapshot.ComputeDigest(json),
            CreatedAtUtc = AsUtc(createdAtUtc),
            CreatedBy = createdBy.Trim()
        };
    }

    public CombatRulesetSnapshot ReadVerifiedSnapshot()
    {
        var actualDigest = CombatRulesetSnapshot.ComputeDigest(SnapshotJson);
        if (!CryptographicEquals(SnapshotDigest, actualDigest))
            throw new InvalidOperationException($"Combat ruleset '{Version}' failed digest verification.");

        var snapshot = CombatRulesetSnapshot.FromJson(SnapshotJson);
        if (!string.Equals(snapshot.Version, Version, StringComparison.Ordinal))
            throw new InvalidOperationException("Combat ruleset version does not match its snapshot.");
        return snapshot;
    }

    public void Activate(DateTime activatedAtUtc)
    {
        ReadVerifiedSnapshot();
        IsActive = true;
        ActivatedAtUtc = AsUtc(activatedAtUtc);
        DeactivatedAtUtc = null;
    }

    public void Deactivate(DateTime deactivatedAtUtc)
    {
        if (!IsActive) return;
        IsActive = false;
        DeactivatedAtUtc = AsUtc(deactivatedAtUtc);
    }

    private static bool CryptographicEquals(string expected, string actual)
    {
        if (expected.Length != actual.Length) return false;
        return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.ASCII.GetBytes(expected),
            System.Text.Encoding.ASCII.GetBytes(actual));
    }

    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
