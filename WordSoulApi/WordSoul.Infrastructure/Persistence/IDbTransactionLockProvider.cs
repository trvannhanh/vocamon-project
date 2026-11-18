using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace WordSoul.Infrastructure.Persistence;

public enum DbLockMode
{
    Exclusive,
    Shared
}

public interface IDbTransactionLockProvider
{
    Task<bool> AcquireLockAsync(
        DbContext dbContext,
        IDbContextTransaction transaction,
        string resourceKey,
        DbLockMode lockMode = DbLockMode.Exclusive,
        int timeoutSeconds = 10,
        CancellationToken cancellationToken = default);
}
