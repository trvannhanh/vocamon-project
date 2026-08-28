namespace WordSoul.Application.Interfaces.Services;

public interface IPronunciationOperationRegistry
{
    IPronunciationOperationLease Register(int userId, CancellationToken requestCancellation);
    void CancelActiveForConsentWithdrawal(int userId);
}

public interface IPronunciationOperationLease : IDisposable
{
    CancellationToken Token { get; }
    bool CancelledForConsentWithdrawal { get; }
}
