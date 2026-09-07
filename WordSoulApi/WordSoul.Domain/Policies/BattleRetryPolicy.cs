namespace WordSoul.Domain.Policies;

public static class BattleRetryPolicy
{
    public const string ContractVersion = "M08-RETRY-COOLDOWN-POLICY-1.1";
    public const int ReservedStaminaUnits = 5;
    public static readonly TimeSpan DefeatCooldown = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan AbandonedCooldown = TimeSpan.FromSeconds(60);

    public static BattleRetryDecision Decide(string outcomeCode, DateTime occurredAtUtc)
    {
        var atUtc = EnsureUtc(occurredAtUtc);
        var cooldown = outcomeCode switch
        {
            BattleRetryOutcomes.Victory => TimeSpan.Zero,
            BattleRetryOutcomes.Defeat => DefeatCooldown,
            BattleRetryOutcomes.Abandoned => AbandonedCooldown,
            BattleRetryOutcomes.Expired => TimeSpan.Zero,
            BattleRetryOutcomes.SystemFault => TimeSpan.Zero,
            _ => throw new ArgumentOutOfRangeException(nameof(outcomeCode), outcomeCode, "Unsupported battle retry outcome.")
        };

        return new(
            outcomeCode,
            atUtc,
            atUtc.Add(cooldown),
            cooldown,
            outcomeCode == BattleRetryOutcomes.SystemFault,
            outcomeCode == BattleRetryOutcomes.SystemFault
                ? "REFUND_REQUIRED_PENDING_RESOURCE_LEDGER"
                : "CONSUMED_OR_NOT_APPLICABLE",
            ContractVersion);
    }

    private static DateTime EnsureUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}

public static class BattleRetryOutcomes
{
    public const string Victory = "VICTORY";
    public const string Defeat = "DEFEAT";
    public const string Abandoned = "ABANDONED";
    public const string Expired = "EXPIRED";
    public const string SystemFault = "SYSTEM_FAULT";
}

public sealed record BattleRetryDecision(
    string OutcomeCode,
    DateTime OccurredAtUtc,
    DateTime AvailableAtUtc,
    TimeSpan Cooldown,
    bool RequiresStaminaRefund,
    string ResourceDisposition,
    string PolicyVersion);
