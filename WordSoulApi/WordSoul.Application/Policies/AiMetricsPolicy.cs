namespace WordSoul.Application.Policies;

public static class AiMetricsPolicy
{
    public const string Version = "M02-AI-METRICS-COST-GOVERNANCE-1.1";
    public const decimal DirectApprovalTargetPercent = 70m;
    public const decimal RejectionAlertPercent = 15m;
    public const int MinimumReservedTokensPerItemUpperBound = 20_000;
    public const string BudgetWarningCode = "AI_BUDGET_WARNING_80";
    public const string BudgetExhaustedCode = "AI_MONTHLY_BUDGET_EXCEEDED";
    public const string QualityAlertCode = "AI_QUALITY_DEGRADATION_ALERT";
}
