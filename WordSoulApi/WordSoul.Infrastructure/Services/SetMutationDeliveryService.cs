using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class SetMutationDeliveryService(WordSoulDbContext db, IDistributedCache cache)
{
    public async Task DeliverAsync(Guid eventId, CancellationToken ct = default)
    {
        try
        {
            var message = await db.SetMutationOutboxMessages.AsNoTracking().SingleAsync(m => m.EventId == eventId, ct);
            if (message.ContractVersion != "SetMutatedIntegrationEventV1" ||
                message.VocabularySetId <= 0 || message.ContentVersion <= 0 || string.IsNullOrWhiteSpace(message.MutationType))
                throw new InvalidOperationException("INVALID_SET_MUTATION_EVENT");
            if (message.CacheInvalidatedAtUtc is null)
                await cache.RemoveAsync($"lesson_payload:{message.VocabularySetId}", ct);
            await ConsumeAsync(eventId, "M03", ct);
            await ConsumeAsync(eventId, "M04", ct);
        }
        catch when (!ct.IsCancellationRequested)
        {
            db.ChangeTracker.Clear();
            var message = await db.SetMutationOutboxMessages.SingleAsync(m => m.EventId == eventId, ct);
            if (message.M03DispatchedAtUtc is not null && message.M04DispatchedAtUtc is not null) return;
            message.DeliveryFailureCount = Math.Min(message.DeliveryFailureCount + 1, 1000);
            message.RetryAtUtc = DateTime.UtcNow.AddSeconds(Math.Min(300, 2 * Math.Pow(2, Math.Min(message.DeliveryFailureCount - 1, 8))));
            message.DeliveryConcurrencyToken = Guid.NewGuid();
            await db.SaveChangesAsync(ct);
            throw;
        }
    }

    private async Task ConsumeAsync(Guid eventId, string consumer, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            var message = await db.SetMutationOutboxMessages.SingleAsync(m => m.EventId == eventId, ct);
            var claimed = await db.SetMutationInboxClaims.AnyAsync(m => m.EventId == eventId && m.Consumer == consumer, ct);
            if (!claimed)
            {
                // Claim the message before a cursor change, with CAS held until commit.
                message.DeliveryConcurrencyToken = Guid.NewGuid();
                await db.SaveChangesAsync(ct);
                var cursor = await db.SetMutationConsumerCursors.SingleOrDefaultAsync(
                    s => s.VocabularySetId == message.VocabularySetId && s.Consumer == consumer, ct);
                if (cursor is null)
                {
                    cursor = new() { VocabularySetId = message.VocabularySetId, Consumer = consumer };
                    db.SetMutationConsumerCursors.Add(cursor);
                }
                if (message.ContentVersion > cursor.ContentVersion)
                {
                    cursor.ContentVersion = message.ContentVersion;
                    cursor.LastEventId = message.EventId;
                    cursor.OccurredAtUtc = message.OccurredAtUtc;
                }
                db.SetMutationInboxClaims.Add(new() { EventId = eventId, Consumer = consumer });
            }
            message.CacheInvalidatedAtUtc ??= DateTime.UtcNow;
            if (consumer == "M03") message.M03DispatchedAtUtc ??= DateTime.UtcNow;
            else message.M04DispatchedAtUtc ??= DateTime.UtcNow;
            if (message.M03DispatchedAtUtc is not null && message.M04DispatchedAtUtc is not null) message.RetryAtUtc = null;
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            throw;
        }
    }
}
