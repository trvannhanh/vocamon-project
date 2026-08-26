using WordSoul.Application.DTOs.SRS;

namespace WordSoul.Application.Services.SRS;

public sealed class SrsPolicyRecoveryPolicy
{
    public const decimal RelapseRateThreshold = 35m;
    public const decimal ErrorRateThreshold = 5m;

    public SrsPolicyRecoveryDecision Evaluate(
        decimal relapseRatePercent,
        decimal errorRatePercent)
    {
        if (relapseRatePercent is < 0 or > 100 || errorRatePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(
                nameof(relapseRatePercent), "SRS health rates must be between 0 and 100.");

        if (relapseRatePercent > RelapseRateThreshold || errorRatePercent > ErrorRateThreshold)
        {
            return new SrsPolicyRecoveryDecision(
                "ROLLBACK_SAFE_DEFAULT",
                relapseRatePercent > RelapseRateThreshold
                    ? "RELEARNING_RELAPSE_THRESHOLD_EXCEEDED"
                    : "SRS_ERROR_THRESHOLD_EXCEEDED",
                "CRITICAL_SRS_POLICY_ROLLBACK",
                true,
                SrsAlgorithmSettings.Default);
        }

        return new SrsPolicyRecoveryDecision(
            "CONTINUE_CURRENT_POLICY",
            "SRS_HEALTH_WITHIN_LIMITS",
            null,
            true,
            null);
    }
}
