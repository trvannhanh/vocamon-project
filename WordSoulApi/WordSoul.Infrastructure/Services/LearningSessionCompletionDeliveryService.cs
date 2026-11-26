using Microsoft.EntityFrameworkCore;
using System.Data;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class LearningSessionCompletionDeliveryService(
    WordSoulDbContext db,
    IDailyQuestService quests,
    IGymLeaderService gyms,
    IUserAchievementService? achievements = null)
{
    public async Task DeliverAsync(Guid eventId, CancellationToken ct = default)
    {
        try { await DeliverCoreAsync(eventId, ct); }
        catch when (!ct.IsCancellationRequested)
        {
            db.ChangeTracker.Clear();
            var pending = await db.LearningSessionCompletedOutboxMessages.SingleAsync(m => m.EventId == eventId, ct);
            var requiresAchievementDispatch = pending.IsNewPetCaught || pending.IsVocabularySetNewlyCompleted;
            if (pending.QuestDispatchedAtUtc is not null &&
                pending.GymDispatchedAtUtc is not null &&
                (!requiresAchievementDispatch || achievements is null || pending.AchievementDispatchedAtUtc is not null))
            {
                return;
            }
            pending.DeliveryFailureCount = Math.Min(pending.DeliveryFailureCount + 1, 1000);
            pending.RetryAtUtc = DateTime.UtcNow.AddSeconds(Math.Min(3600,
                30 * Math.Pow(2, Math.Min(pending.DeliveryFailureCount - 1, 7))));
            pending.DeliveryConcurrencyToken = Guid.NewGuid();
            await db.SaveChangesAsync(ct);
            throw;
        }
    }

    private async Task DeliverCoreAsync(Guid eventId, CancellationToken ct)
    {
        await using (var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct))
        {
            try
            {
                var message = await db.LearningSessionCompletedOutboxMessages.SingleAsync(m => m.EventId == eventId, ct);
                if (message.ContractVersion != "LearningSessionCompletedV1" ||
                    !Enum.IsDefined(message.SessionType) || message.SessionId <= 0 || message.UserId <= 0)
                    throw new InvalidOperationException("INVALID_SESSION_COMPLETION_EVENT");
                if (message.QuestDispatchedAtUtc is null)
                {
                    // CAS and its write lock serialize competing consumers before progress mutation.
                    message.DeliveryConcurrencyToken = Guid.NewGuid();
                    await db.SaveChangesAsync(ct);
                    await quests.UpdateQuestProgressForDateAsync(message.UserId,
                        message.SessionType == SessionType.Learning ? QuestType.Learn : QuestType.Review,
                        DateTime.SpecifyKind(message.OccurredAtUtc, DateTimeKind.Utc), ct: ct);
                    message.QuestDispatchedAtUtc = DateTime.UtcNow;
                    await db.SaveChangesAsync(ct);
                }
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                db.ChangeTracker.Clear();
                throw;
            }
        }

        db.ChangeTracker.Clear();
        var pending = await db.LearningSessionCompletedOutboxMessages.SingleAsync(m => m.EventId == eventId, ct);
        var requiresAchievementDispatch = pending.IsNewPetCaught || pending.IsVocabularySetNewlyCompleted;
        if (pending.GymDispatchedAtUtc is null)
        {
            // Gym reconciliation owns its transaction and unique unlock/outbox identities.
            // A crash before this acknowledgement may replay that idempotent operation.
            await gyms.CheckAndUnlockGymsAsync(pending.UserId, ct);
            pending.GymDispatchedAtUtc = DateTime.UtcNow;
            if (!requiresAchievementDispatch || achievements is null)
                pending.RetryAtUtc = null;
            pending.DeliveryConcurrencyToken = Guid.NewGuid();
            await db.SaveChangesAsync(ct);
        }

        if (pending.AchievementDispatchedAtUtc is null && (!requiresAchievementDispatch || achievements is not null))
        {
            if (achievements is not null)
            {
                if (pending.IsNewPetCaught)
                    await achievements.UpdateAchievementProgressAsync(
                        pending.UserId, ConditionType.CatchedPets, 1, ct);

                if (pending.IsVocabularySetNewlyCompleted)
                    await achievements.UpdateAchievementProgressAsync(
                        pending.UserId, ConditionType.CompletedSet, 1, ct);
            }

            pending.AchievementDispatchedAtUtc = DateTime.UtcNow;
            pending.RetryAtUtc = null;
            pending.DeliveryConcurrencyToken = Guid.NewGuid();
            await db.SaveChangesAsync(ct);
        }
    }
}
