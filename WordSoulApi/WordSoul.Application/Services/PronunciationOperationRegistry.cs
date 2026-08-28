using System.Collections.Concurrent;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Application.Services;

public sealed class PronunciationOperationRegistry : IPronunciationOperationRegistry
{
    private readonly ConcurrentDictionary<(int UserId, Guid OperationId), Lease> _active = new();

    public IPronunciationOperationLease Register(int userId, CancellationToken requestCancellation)
    {
        var operationId = Guid.NewGuid();
        var lease = new Lease(userId, operationId, requestCancellation, Remove);
        _active.TryAdd((userId, operationId), lease);
        return lease;
    }

    public void CancelActiveForConsentWithdrawal(int userId)
    {
        foreach (var operation in _active)
            if (operation.Key.UserId == userId)
                operation.Value.CancelForConsentWithdrawal();
    }

    private void Remove(int userId, Guid operationId)
    {
        _active.TryRemove((userId, operationId), out _);
    }

    private sealed class Lease(
        int userId,
        Guid operationId,
        CancellationToken requestCancellation,
        Action<int, Guid> remove) : IPronunciationOperationLease
    {
        private readonly CancellationTokenSource _cancellation =
            CancellationTokenSource.CreateLinkedTokenSource(requestCancellation);
        private int _cancelledForWithdrawal;
        private int _disposed;

        public CancellationToken Token => _cancellation.Token;
        public bool CancelledForConsentWithdrawal => Volatile.Read(ref _cancelledForWithdrawal) == 1;

        public void CancelForConsentWithdrawal()
        {
            Interlocked.Exchange(ref _cancelledForWithdrawal, 1);
            try { _cancellation.Cancel(); }
            catch (ObjectDisposedException) { }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 1) return;
            remove(userId, operationId);
            _cancellation.Dispose();
        }
    }
}
