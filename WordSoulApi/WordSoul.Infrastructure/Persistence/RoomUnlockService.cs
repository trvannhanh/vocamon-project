using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Common;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Infrastructure.Persistence;

public sealed class RoomUnlockService(
    WordSoulDbContext db,
    IRoomUnlockEvaluator evaluator,
    ITimeProvider timeProvider) : IRoomUnlockService
{
    private static readonly SemaphoreSlim[] LocalGates =
        Enumerable.Range(0, 256).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<RoomUnlockRecordResult> RecordEligibleAsync(
        int userId,
        int roomId,
        string triggerSource,
        CancellationToken ct = default)
    {
        if (!RoomUnlockTriggerSources.IsSupported(triggerSource))
            throw new ArgumentException($"Unsupported room unlock trigger '{triggerSource}'.", nameof(triggerSource));

        var gateIndex = (int)((uint)HashCode.Combine(userId, roomId) % LocalGates.Length);
        var gate = LocalGates[gateIndex];
        await gate.WaitAsync(ct);
        try
        {
            return await RecordWithinTransactionAsync(userId, roomId, triggerSource, ct);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<IReadOnlyList<RoomUnlockRecordResult>> ReconcileEligibleAsync(
        int userId,
        string triggerSource,
        CancellationToken ct = default)
    {
        var evaluations = await evaluator.EvaluateAllAsync(userId, ct);
        var results = new List<RoomUnlockRecordResult>();
        foreach (var evaluation in evaluations.Values.OrderBy(item => item.RoomId))
        {
            if (!evaluation.IsUnlocked) continue;
            results.Add(await RecordEligibleAsync(userId, evaluation.RoomId, triggerSource, ct));
        }

        return results;
    }

    private async Task<RoomUnlockRecordResult> RecordWithinTransactionAsync(
        int userId,
        int roomId,
        string triggerSource,
        CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        UserGymProgress? progress = null;
        RoomUnlockedOutboxMessage? outbox = null;
        try
        {
            var evaluation = await evaluator.EvaluateAsync(userId, roomId, ct)
                ?? throw new KeyNotFoundException($"Room {roomId} not found.");
            progress = await db.UserGymProgresses
                .SingleOrDefaultAsync(item => item.UserId == userId && item.GymLeaderId == roomId, ct);

            if (progress is not null && progress.Status != GymStatus.Locked)
            {
                if (!progress.UnlockEventId.HasValue)
                {
                    var legacyEventId = Guid.NewGuid();
                    var evidence = JsonSerializer.Serialize(evaluation, JsonOptions);
                    var legacyUnlockedAtUtc = progress.DefeatedAt ?? progress.LastAttemptAt ?? timeProvider.UtcNow;
                    progress.BackfillUnlockEvidence(
                        legacyEventId, legacyUnlockedAtUtc, triggerSource,
                        evaluation.CriteriaVersion, evidence);
                    outbox = CreateOutbox(progress, evidence);
                    db.RoomUnlockedOutboxMessages.Add(outbox);
                    await db.SaveChangesAsync(ct);
                }

                await transaction.CommitAsync(ct);
                return Result(progress, "ALREADY_UNLOCKED", evaluation.MissingPrerequisites);
            }

            if (!evaluation.IsUnlocked)
            {
                await transaction.CommitAsync(ct);
                return new(userId, roomId, "NOT_ELIGIBLE", null, null, null,
                    evaluation.CriteriaVersion, evaluation.MissingPrerequisites);
            }

            progress ??= new UserGymProgress { UserId = userId, GymLeaderId = roomId };
            if (db.Entry(progress).State == EntityState.Detached)
                db.UserGymProgresses.Add(progress);

            var eventId = Guid.NewGuid();
            var unlockedAtUtc = timeProvider.UtcNow;
            var evidenceJson = JsonSerializer.Serialize(evaluation, JsonOptions);
            progress.RecordUnlock(eventId, unlockedAtUtc, triggerSource,
                evaluation.CriteriaVersion, evidenceJson);
            outbox = CreateOutbox(progress, evidenceJson);
            db.RoomUnlockedOutboxMessages.Add(outbox);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Result(progress, "NEWLY_UNLOCKED", []);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            var winner = await db.UserGymProgresses.AsNoTracking()
                .SingleOrDefaultAsync(item => item.UserId == userId && item.GymLeaderId == roomId, ct);
            if (winner is not null && winner.Status != GymStatus.Locked)
                return Result(winner, "ALREADY_UNLOCKED", []);
            throw;
        }
    }

    private static RoomUnlockedOutboxMessage CreateOutbox(UserGymProgress progress, string evidenceJson) =>
        RoomUnlockedOutboxMessage.Create(
            progress.UnlockEventId!.Value,
            progress.UserId,
            progress.GymLeaderId,
            progress.UnlockedAtUtc!.Value,
            progress.UnlockTriggerSource!,
            progress.UnlockCriteriaVersion!,
            JsonSerializer.Serialize(new
            {
                eventId = progress.UnlockEventId,
                userId = progress.UserId,
                roomId = progress.GymLeaderId,
                occurredAtUtc = progress.UnlockedAtUtc,
                triggerSource = progress.UnlockTriggerSource,
                criteriaVersion = progress.UnlockCriteriaVersion,
                evidence = JsonSerializer.Deserialize<JsonElement>(evidenceJson)
            }, JsonOptions));

    private static RoomUnlockRecordResult Result(
        UserGymProgress progress,
        string status,
        IReadOnlyList<RoomUnlockRequirement> missing) => new(
            progress.UserId,
            progress.GymLeaderId,
            status,
            progress.UnlockEventId,
            progress.UnlockedAtUtc,
            progress.UnlockTriggerSource,
            progress.UnlockCriteriaVersion ?? RoomUnlockPolicy.ContractVersion,
            missing);
}
