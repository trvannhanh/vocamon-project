namespace WordSoul.Application.Exceptions;

public sealed class UserBudgetExceededException : RateLimitException
{
    private readonly string _code;

    public UserBudgetExceededException(
        string code,
        string message,
        DateTime retryAtUtc,
        long limitMicroUsd = 0,
        int dailyLimit = 0)
        : base(message, retryAtUtc: retryAtUtc, scope: "USER_AI_BUDGET")
    {
        _code = code;
        LimitMicroUsd = limitMicroUsd;
        DailyLimit = dailyLimit;
    }

    public override string Code => _code;
    public long LimitMicroUsd { get; }
    public int DailyLimit { get; }
}
