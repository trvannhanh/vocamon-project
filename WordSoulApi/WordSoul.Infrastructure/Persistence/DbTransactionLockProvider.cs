using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace WordSoul.Infrastructure.Persistence;

public sealed class DbTransactionLockProvider : IDbTransactionLockProvider
{
    public async Task<bool> AcquireLockAsync(
        DbContext dbContext,
        IDbContextTransaction transaction,
        string resourceKey,
        DbLockMode lockMode = DbLockMode.Exclusive,
        int timeoutSeconds = 10,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceKey);

        if (dbContext.Database.IsSqlServer())
        {
            await using var command = dbContext.Database.GetDbConnection().CreateCommand();
            command.Transaction = transaction.GetDbTransaction();
            command.CommandText = """
                DECLARE @lockResult int;
                EXEC @lockResult = sys.sp_getapplock
                    @Resource = @resource,
                    @LockMode = @lockMode,
                    @LockOwner = 'Transaction',
                    @LockTimeout = @lockTimeout;
                SELECT @lockResult;
                """;

            var resourceParam = command.CreateParameter();
            resourceParam.ParameterName = "@resource";
            resourceParam.Value = resourceKey;
            command.Parameters.Add(resourceParam);

            var modeParam = command.CreateParameter();
            modeParam.ParameterName = "@lockMode";
            modeParam.Value = lockMode == DbLockMode.Shared ? "Shared" : "Exclusive";
            command.Parameters.Add(modeParam);

            var timeoutParam = command.CreateParameter();
            timeoutParam.ParameterName = "@lockTimeout";
            timeoutParam.Value = timeoutSeconds * 1000;
            command.Parameters.Add(timeoutParam);

            var result = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
            return result >= 0;
        }

        if (dbContext.Database.IsNpgsql())
        {
            await using var command = dbContext.Database.GetDbConnection().CreateCommand();
            command.Transaction = transaction.GetDbTransaction();
            command.CommandText = lockMode == DbLockMode.Shared
                ? "SELECT pg_advisory_xact_lock_shared(hashtextextended(@resource, 0));"
                : "SELECT pg_advisory_xact_lock(hashtextextended(@resource, 0));";

            var resourceParam = command.CreateParameter();
            resourceParam.ParameterName = "@resource";
            resourceParam.Value = resourceKey;
            command.Parameters.Add(resourceParam);

            await command.ExecuteNonQueryAsync(cancellationToken);
            return true;
        }

        // For SQLite or non-relational test providers, proceed safely as no-op
        return true;
    }
}
