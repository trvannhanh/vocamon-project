using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class SetRewardConfigurationMutationService(WordSoulDbContext db)
    : ISetRewardConfigurationMutationService
{
    private static readonly SemaphoreSlim[] MutationGates =
        Enumerable.Range(0, 256).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    public async Task<SetRewardConfigurationSnapshotDto> GetAsync(
        int vocabularySetId, CancellationToken ct = default)
    {
        var localGate = GetConfigurationGate(vocabularySetId);
        await localGate.WaitAsync(ct);
        try
        {
            await using var transaction = db.Database.IsRelational()
                ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct)
                : null;
            if (transaction is not null && db.Database.IsSqlServer())
                await AcquireConfigurationLockAsync(vocabularySetId, "Shared", transaction, ct);

            var items = await db.SetRewardPets
                .AsNoTracking()
                .Where(x => x.VocabularySetId == vocabularySetId)
                .Include(x => x.Pet)
                .OrderBy(x => x.PetId)
                .ToListAsync(ct);
            var durableVersion = await db.SetRewardConfigurations
                .AsNoTracking()
                .Where(x => x.VocabularySetId == vocabularySetId)
                .Select(x => (int?)x.Version)
                .SingleOrDefaultAsync(ct);
            var version = durableVersion ?? (items.Count == 0 ? 0 : items.Max(x => x.ConfigVersion));
            if (transaction is not null) await transaction.CommitAsync(ct);

            return new SetRewardConfigurationSnapshotDto(
                version,
                items.Select(x => new SetRewardPetSnapshotItemDto(
                    x.PetId,
                    x.DropRate,
                    x.ConfigVersion,
                    x.UpdatedAtUtc,
                    x.Pet?.Name,
                    x.Pet?.ImageUrl,
                    x.Pet?.Rarity.ToString())).ToList());
        }
        finally
        {
            localGate.Release();
        }
    }

    public Task<SetRewardConfigurationMutationResult> AddAsync(
        int vocabularySetId, int actorUserId, SetRewardPetDto request,
        CancellationToken ct = default) => ExecuteAsync(
            "ADD", vocabularySetId, request.PetId, actorUserId,
            request.OperationId, request.ExpectedConfigVersion,
            request.DropRate, request.ConfirmHighImpactChange, ct);

    public Task<SetRewardConfigurationMutationResult> UpdateAsync(
        int vocabularySetId, int petId, int actorUserId, SetRewardPetDto request,
        CancellationToken ct = default) => ExecuteAsync(
            "UPDATE", vocabularySetId, petId, actorUserId,
            request.OperationId, request.ExpectedConfigVersion,
            request.DropRate, request.ConfirmHighImpactChange, ct);

    public Task<SetRewardConfigurationMutationResult> RemoveAsync(
        int vocabularySetId, int petId, int actorUserId,
        SetRewardPetMutationDto request, CancellationToken ct = default) => ExecuteAsync(
            "REMOVE", vocabularySetId, petId, actorUserId,
            request.OperationId, request.ExpectedConfigVersion,
            null, request.ConfirmHighImpactChange, ct);

    private async Task<SetRewardConfigurationMutationResult> ExecuteAsync(
        string action,
        int vocabularySetId,
        int petId,
        int actorUserId,
        Guid operationId,
        int expectedVersion,
        double? dropRate,
        bool confirmHighImpactChange,
        CancellationToken ct)
    {
        if (operationId == Guid.Empty)
            return Invalid("OPERATION_ID_REQUIRED");
        if (actorUserId <= 0)
            return Invalid("ACTOR_REQUIRED");

        var fingerprint = Fingerprint(
            action, vocabularySetId, petId, actorUserId, expectedVersion, dropRate,
            confirmHighImpactChange);
        var localGate = GetConfigurationGate(vocabularySetId);
        await localGate.WaitAsync(ct);
        IDbContextTransaction? transaction = null;
        try
        {
            if (db.Database.IsRelational())
                transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            if (transaction is not null && db.Database.IsSqlServer())
                await AcquireConfigurationLockAsync(vocabularySetId, "Exclusive", transaction, ct);

            var replay = await db.SetRewardConfigurationMutations
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.OperationId == operationId, ct);
            if (replay is not null)
            {
                if (transaction is not null) await transaction.CommitAsync(ct);
                return replay.PayloadFingerprint == fingerprint
                    ? new(SetRewardMutationStatus.Success, replay.ResultVersion, Replayed: true)
                    : new(SetRewardMutationStatus.IdempotencyConflict, replay.ResultVersion,
                        IssueCode: "IDEMPOTENCY_CONFLICT");
            }

            var set = await db.VocabularySets.SingleOrDefaultAsync(x => x.Id == vocabularySetId, ct);
            if (set is null) return await FinishAsync(NotFound(), transaction, ct);
            if (!set.IsActive)
                return await FinishAsync(Invalid(SetRewardConfigurationMutationPolicy.InactiveVocabularySet), transaction, ct);

            var entries = await db.SetRewardPets
                .Where(x => x.VocabularySetId == vocabularySetId)
                .ToListAsync(ct);
            var configuration = await db.SetRewardConfigurations
                .SingleOrDefaultAsync(x => x.VocabularySetId == vocabularySetId, ct);
            var currentVersion = configuration?.Version
                ?? (entries.Count == 0 ? 0 : entries.Max(x => x.ConfigVersion));
            if (expectedVersion != currentVersion)
                return await FinishAsync(
                    new(SetRewardMutationStatus.VersionConflict, currentVersion,
                        IssueCode: "CONFIG_VERSION_CONFLICT"), transaction, ct);

            string? issueCode;
            SetRewardPet? target;
            double? previousDropRate = null;
            double? resultDropRate = null;
            switch (action)
            {
                case "ADD":
                    issueCode = SetRewardConfigurationMutationPolicy.ValidateAdditionPreflight(
                        true, confirmHighImpactChange, entries.Select(x => x.PetId).ToHashSet(),
                        petId, dropRate!.Value);
                    if (issueCode is not null)
                        return await FinishAsync(Invalid(issueCode, currentVersion), transaction, ct);
                    var petActive = await db.Pets
                        .Where(x => x.Id == petId)
                        .Select(x => (bool?)x.IsActive)
                        .SingleOrDefaultAsync(ct);
                    issueCode = SetRewardConfigurationMutationPolicy.ValidatePet(petActive == true);
                    if (issueCode is not null)
                        return await FinishAsync(Invalid(issueCode, currentVersion), transaction, ct);
                    target = new SetRewardPet
                    {
                        VocabularySetId = vocabularySetId,
                        PetId = petId,
                        DropRate = dropRate.Value
                    };
                    await db.SetRewardPets.AddAsync(target, ct);
                    entries.Add(target);
                    resultDropRate = target.DropRate;
                    break;
                case "UPDATE":
                    target = entries.SingleOrDefault(x => x.PetId == petId);
                    if (target is null) return await FinishAsync(NotFound(currentVersion), transaction, ct);
                    previousDropRate = target.DropRate;
                    issueCode = SetRewardConfigurationMutationPolicy.ValidateUpdate(
                        target.DropRate, dropRate!.Value, confirmHighImpactChange);
                    if (issueCode is not null)
                        return await FinishAsync(Invalid(issueCode, currentVersion), transaction, ct);
                    target.DropRate = dropRate.Value;
                    resultDropRate = target.DropRate;
                    break;
                case "REMOVE":
                    target = entries.SingleOrDefault(x => x.PetId == petId);
                    if (target is null) return await FinishAsync(NotFound(currentVersion), transaction, ct);
                    previousDropRate = target.DropRate;
                    issueCode = SetRewardConfigurationMutationPolicy.ValidateRemoval(confirmHighImpactChange);
                    if (issueCode is not null)
                        return await FinishAsync(Invalid(issueCode, currentVersion), transaction, ct);
                    db.SetRewardPets.Remove(target);
                    entries.Remove(target);
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported reward mutation action: {action}");
            }

            var now = DateTime.UtcNow;
            var nextVersion = checked(currentVersion + 1);
            configuration ??= new SetRewardConfiguration
            {
                VocabularySetId = vocabularySetId,
                Version = currentVersion
            };
            if (db.Entry(configuration).State == EntityState.Detached)
                await db.SetRewardConfigurations.AddAsync(configuration, ct);
            configuration.Version = nextVersion;
            configuration.UpdatedAtUtc = now;
            foreach (var entry in entries)
            {
                entry.ConfigVersion = nextVersion;
                entry.UpdatedAtUtc = now;
            }

            await db.SetRewardConfigurationMutations.AddAsync(new SetRewardConfigurationMutation
            {
                OperationId = operationId,
                VocabularySetId = vocabularySetId,
                Action = action,
                PetId = petId,
                PayloadFingerprint = fingerprint,
                PreviousVersion = currentVersion,
                ResultVersion = nextVersion,
                PreviousDropRate = previousDropRate,
                ResultDropRate = resultDropRate,
                ConfirmHighImpactChange = confirmHighImpactChange,
                ActorUserId = actorUserId,
                OccurredAtUtc = now,
                PolicyVersion = SetRewardConfigurationMutationPolicy.Version
            }, ct);

            await db.SaveChangesAsync(ct);
            if (transaction is not null) await transaction.CommitAsync(ct);
            return new(SetRewardMutationStatus.Success, nextVersion);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (transaction is not null) await transaction.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            var currentVersion = await CurrentVersionAsync(vocabularySetId, ct);
            return new(SetRewardMutationStatus.VersionConflict, currentVersion,
                IssueCode: "CONFIG_VERSION_CONFLICT");
        }
        catch (SetRewardConfigurationLockUnavailableException)
        {
            if (transaction is not null) await transaction.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            return new(SetRewardMutationStatus.Unavailable,
                await CurrentVersionAsync(vocabularySetId, ct),
                IssueCode: "REWARD_CONFIG_LOCK_UNAVAILABLE");
        }
        catch (DbUpdateException)
        {
            if (transaction is not null) await transaction.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            var replay = await db.SetRewardConfigurationMutations.AsNoTracking()
                .SingleOrDefaultAsync(x => x.OperationId == operationId, ct);
            if (replay is not null)
                return replay.PayloadFingerprint == fingerprint
                    ? new(SetRewardMutationStatus.Success, replay.ResultVersion, Replayed: true)
                    : new(SetRewardMutationStatus.IdempotencyConflict, replay.ResultVersion,
                        IssueCode: "IDEMPOTENCY_CONFLICT");
            throw;
        }
        finally
        {
            if (transaction is not null) await transaction.DisposeAsync();
            localGate.Release();
        }
    }

    private async Task<int> CurrentVersionAsync(int setId, CancellationToken ct) =>
        await db.SetRewardConfigurations.AsNoTracking()
            .Where(x => x.VocabularySetId == setId)
            .Select(x => (int?)x.Version)
            .SingleOrDefaultAsync(ct) ?? 0;

    private static SemaphoreSlim GetConfigurationGate(int setId) =>
        MutationGates[(int)((uint)setId % MutationGates.Length)];

    private async Task AcquireConfigurationLockAsync(
        int setId,
        string lockMode,
        IDbContextTransaction transaction,
        CancellationToken ct)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = """
            DECLARE @lockResult int;
            EXEC @lockResult = sys.sp_getapplock
                @Resource = @resource,
                @LockMode = @lockMode,
                @LockOwner = 'Transaction',
                @LockTimeout = 10000;
            SELECT @lockResult;
            """;
        var resource = command.CreateParameter();
        resource.ParameterName = "@resource";
        resource.Value = $"wordsoul:set-reward-config:{setId}";
        command.Parameters.Add(resource);
        var mode = command.CreateParameter();
        mode.ParameterName = "@lockMode";
        mode.Value = lockMode;
        command.Parameters.Add(mode);

        var result = Convert.ToInt32(await command.ExecuteScalarAsync(ct));
        if (result < 0)
            throw new SetRewardConfigurationLockUnavailableException();
    }

    private static async Task<SetRewardConfigurationMutationResult> FinishAsync(
        SetRewardConfigurationMutationResult result,
        IDbContextTransaction? transaction,
        CancellationToken ct)
    {
        if (transaction is not null) await transaction.CommitAsync(ct);
        return result;
    }

    private static SetRewardConfigurationMutationResult Invalid(string issueCode, int version = 0) =>
        new(SetRewardMutationStatus.ValidationFailed, version, IssueCode: issueCode);

    private static SetRewardConfigurationMutationResult NotFound(int version = 0) =>
        new(SetRewardMutationStatus.NotFound, version, IssueCode: "NOT_FOUND");

    private static string Fingerprint(
        string action, int setId, int petId, int actorUserId, int expectedVersion,
        double? dropRate, bool confirmed)
    {
        var source = string.Join('|', SetRewardConfigurationMutationPolicy.Version, action,
            setId, petId, actorUserId, expectedVersion,
            dropRate?.ToString("R", CultureInfo.InvariantCulture) ?? "-", confirmed);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source))).ToLowerInvariant();
    }

    private sealed class SetRewardConfigurationLockUnavailableException : Exception
    {
    }
}
