using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage;
using WordSoul.Application.Models;
using WordSoul.Domain.Entities;

namespace WordSoul.Infrastructure.Persistence;

public partial class WordSoulDbContext
{
    private static readonly string[] SetFields = ["Title", "Description", "Theme", "ImageUrl", "DifficultyLevel", "DifficultyScore", "IsActive", "IsPublic"];
    private static readonly string[] LinkFields = ["Order", "OverrideMeaning", "OverrideDescription", "OverridePronunciation", "OverrideExampleSentence"];

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        SaveChangesAsync(acceptAllChangesOnSuccess).GetAwaiter().GetResult();

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ChangeTracker.DetectChanges();
        var candidates = ChangeTracker.Entries().Any(e =>
            (e.Entity is SetVocabulary && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted) ||
            (e.Entity is VocabularySet or Vocabulary && e.State is EntityState.Modified or EntityState.Deleted));
        if (!candidates) return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        IDbContextTransaction? owned = null;
        try
        {
            if (Database.IsRelational() && Database.CurrentTransaction is null)
                owned = await Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var messages = await CaptureSetMutationsAsync(cancellationToken);
            var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            if (owned is not null) await owned.CommitAsync(cancellationToken);
            if (Database.CurrentTransaction is null || owned is not null)
            {
                foreach (var message in messages)
                {
                    if (_setMutationCache is null) break;
                    try { await _setMutationCache.RemoveAsync($"lesson_payload:{message.VocabularySetId}", CancellationToken.None); }
                    catch { /* Durable worker retries after commit; never fabricate a rollback. */ }
                }
            }
            return result;
        }
        catch
        {
            if (owned is not null)
            {
                await owned.RollbackAsync(CancellationToken.None);
                ChangeTracker.Clear();
            }
            throw;
        }
        finally { if (owned is not null) await owned.DisposeAsync(); }
    }

    private async Task<List<SetMutationOutboxMessage>> CaptureSetMutationsAsync(CancellationToken ct)
    {
        var affected = new Dictionary<int, HashSet<string>>();
        var changedVocabularyIds = new List<int>();
        void Mark(int id, string reason)
        {
            if (id <= 0) return;
            if (!affected.TryGetValue(id, out var reasons)) affected[id] = reasons = [];
            reasons.Add(reason);
        }
        foreach (var entry in ChangeTracker.Entries<SetVocabulary>().ToList())
        {
            if (entry.State == EntityState.Added) Mark(entry.Entity.VocabularySetId, "ITEM_ADDED");
            else if (entry.State == EntityState.Deleted) Mark(entry.Entity.VocabularySetId, "ITEM_REMOVED");
            else if (entry.State == EntityState.Modified)
            {
                var stored = await entry.GetDatabaseValuesAsync(ct);
                if (stored is not null && Changed(entry, stored, LinkFields)) Mark(entry.Entity.VocabularySetId, "ITEM_UPDATED");
            }
        }
        foreach (var entry in ChangeTracker.Entries<VocabularySet>().ToList())
        {
            if (entry.State == EntityState.Deleted) throw new InvalidOperationException("VOCABULARY_SET_PHYSICAL_DELETE_FORBIDDEN");
            if (entry.State != EntityState.Modified) continue;
            var stored = await entry.GetDatabaseValuesAsync(ct);
            if (stored is not null && Changed(entry, stored, SetFields))
                Mark(entry.Entity.Id, entry.Entity.IsActive ? "SET_UPDATED" : "SET_RECALLED");
        }
        foreach (var entry in ChangeTracker.Entries<Vocabulary>().Where(e => e.State == EntityState.Modified).ToList())
        {
            var stored = await entry.GetDatabaseValuesAsync(ct);
            if (stored is null) continue;
            var before = (Vocabulary)stored.ToObject();
            if (VocabularyContentSnapshot.From(before) == VocabularyContentSnapshot.From(entry.Entity) &&
                before.RetirementStatus == entry.Entity.RetirementStatus && before.PublicationStatus == entry.Entity.PublicationStatus)
                continue;
            changedVocabularyIds.Add(entry.Entity.Id);
            foreach (var id in await SetVocabularies.AsNoTracking().Where(s => s.VocabularyId == entry.Entity.Id)
                .Select(s => s.VocabularySetId).ToListAsync(ct)) Mark(id, "CONTENT_UPDATED");
        }
        if (affected.Count == 0 && changedVocabularyIds.Count == 0) return [];
        var ids = affected.Keys.ToList();
        // New sets saved for the first time have neither cached payload nor legacy active sessions.
        var persistedSets = await VocabularySets.AsNoTracking().Where(s => ids.Contains(s.Id)).ToListAsync(ct);
        ids = persistedSets.Select(s => s.Id).ToList();
        await PinLegacySessionsAsync(ids, changedVocabularyIds, ct);
        var messages = new List<SetMutationOutboxMessage>();
        foreach (var storedSet in persistedSets)
        {
            var tracked = ChangeTracker.Entries<VocabularySet>().SingleOrDefault(e => e.Entity.Id == storedSet.Id);
            if (tracked is null) tracked = Entry(storedSet);
            if (tracked.State == EntityState.Detached) tracked.State = EntityState.Unchanged;
            tracked.Entity.ContentVersion = checked(storedSet.ContentVersion + 1);
            tracked.Property(s => s.ContentVersion).IsModified = true;
            var message = new SetMutationOutboxMessage
            {
                VocabularySetId = storedSet.Id, ContentVersion = tracked.Entity.ContentVersion,
                MutationType = string.Join(',', affected[storedSet.Id].Order(StringComparer.Ordinal))
            };
            SetMutationOutboxMessages.Add(message);
            messages.Add(message);
        }
        return messages;
    }

    private async Task PinLegacySessionsAsync(List<int> setIds, List<int> vocabularyIds, CancellationToken ct)
    {
        var legacy = await SessionVocabularies.AsNoTracking().Include(s => s.Vocabulary)
            .Where(s => (s.ContentSnapshotJson == null || s.ContentSnapshotJson.Trim() == "") && !s.LearningSession!.IsCompleted &&
                ((s.LearningSession.VocabularySetId != null && setIds.Contains(s.LearningSession.VocabularySetId.Value)) ||
                    vocabularyIds.Contains(s.VocabularyId)))
            .Select(s => new { Item = s, SetId = s.LearningSession!.VocabularySetId }).ToListAsync(ct);
        if (legacy.Count == 0) return;
        var legacySetIds = legacy.Where(s => s.SetId.HasValue).Select(s => s.SetId!.Value).Distinct().ToList();
        var oldLinks = await SetVocabularies.AsNoTracking().Where(s => legacySetIds.Contains(s.VocabularySetId)).ToListAsync(ct);
        foreach (var row in legacy)
        {
            var old = row.Item;
            var link = oldLinks.SingleOrDefault(s => s.VocabularySetId == row.SetId && s.VocabularyId == old.VocabularyId);
            var snapshot = VocabularyContentSnapshot.From(old.Vocabulary!) with
            {
                Meaning = link?.OverrideMeaning ?? old.Vocabulary!.Meaning,
                Pronunciation = link?.OverridePronunciation ?? old.Vocabulary!.Pronunciation,
                Description = link?.OverrideDescription ?? old.Vocabulary!.Description,
                ExampleSentence = link?.OverrideExampleSentence ?? old.Vocabulary!.ExampleSentence
            };
            snapshot.Validate(old.VocabularyId);
            var tracked = ChangeTracker.Entries<SessionVocabulary>().SingleOrDefault(e =>
                e.Entity.LearningSessionId == old.LearningSessionId && e.Entity.VocabularyId == old.VocabularyId);
            if (tracked is null)
            {
                old.Vocabulary = null; old.LearningSession = null;
                tracked = Entry(old); tracked.State = EntityState.Unchanged;
            }
            if (!string.IsNullOrWhiteSpace(tracked.Entity.ContentSnapshotJson)) continue;
            tracked.Property(s => s.ContentSnapshotJson).CurrentValue = snapshot.Serialize();
            tracked.Property(s => s.ContentRevisionDigest).CurrentValue = snapshot.Digest();
            tracked.Property(s => s.ConcurrencyToken).CurrentValue = Guid.NewGuid();
            tracked.Property(s => s.ContentSnapshotJson).IsModified = true;
            tracked.Property(s => s.ContentRevisionDigest).IsModified = true;
            tracked.Property(s => s.ConcurrencyToken).IsModified = true;
        }
    }

    private static bool Changed(EntityEntry entry, PropertyValues stored, IEnumerable<string> fields) =>
        fields.Any(field => !Equals(entry.Property(field).CurrentValue, stored[field]));
}
