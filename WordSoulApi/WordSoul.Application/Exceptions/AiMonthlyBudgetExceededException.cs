namespace WordSoul.Application.Exceptions;

public sealed class AiMonthlyBudgetExceededException(DateTime retryAtUtc, long limitMicroUsd)
    : RateLimitException(
        "The monthly AI budget has been exhausted.",
        retryAtUtc: retryAtUtc,
        scope: "AI_MONTHLY_BUDGET")
{
    public override string Code => ErrorCodes.AiMonthlyBudgetExceeded;

    public long MonthlyBudgetMicroUsd { get; } = limitMicroUsd;
}
