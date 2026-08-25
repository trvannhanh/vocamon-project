namespace WordSoul.Application.Exceptions;

public class RateLimitException : WordSoulException
{
    public override string Code => ErrorCodes.RateLimitExceeded;

    public int? RetryAfterSeconds { get; }
    public DateTime? RetryAtUtc { get; }
    public string? Scope { get; }
    public int? Limit { get; }

    public RateLimitException(string message, int? retryAfterSeconds = null, DateTime? retryAtUtc = null,
        string? scope = null, int? limit = null)
        : base(message)
    {
        RetryAfterSeconds = retryAfterSeconds;
        RetryAtUtc = retryAtUtc;
        Scope = scope;
        Limit = limit;
    }
}
