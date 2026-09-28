namespace WordSoul.Application.Policies;

public static class AiStagingGovernancePolicy
{
    public const string Version = "M02-AI-STAGING-GOVERNANCE-1.1";
    public const int DraftExpirationDays = 14;
    public const int TerminalRetentionDays = 30;
    public const int CleanupBatchSize = 500;
    public const string HallucinationReason = "HALLUCINATION";
    public const string SafetyViolationReason = "SAFETY_VIOLATION";
    public const string RejectionWarningCode = "AI_CONTENT_PREVIOUSLY_REJECTED";

    public static bool CreatesRejectionBlock(string reason)
    {
        var code = NormalizeReason(reason).Split(':', 2)[0];
        return string.Equals(code, HallucinationReason, StringComparison.Ordinal) ||
               string.Equals(code, SafetyViolationReason, StringComparison.Ordinal);
    }

    public static string RejectionReasonCode(string reason) => NormalizeReason(reason).Split(':', 2)[0];

    public static string NormalizeIdentity(string value) => value.Trim().ToLowerInvariant();

    public static string NormalizeReason(string value) =>
        value.Trim().Replace(' ', '_').Replace('-', '_').ToUpperInvariant();
}
