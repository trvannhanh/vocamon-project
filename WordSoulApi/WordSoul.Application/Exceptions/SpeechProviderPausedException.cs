namespace WordSoul.Application.Exceptions;

public sealed class SpeechProviderPausedException(string failureCode) : Exception(failureCode)
{
    public string FailureCode { get; } = failureCode;
}
