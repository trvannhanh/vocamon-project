using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class VocabularyLifecycleService(
    WordSoulDbContext dbContext,
    IDistributedCache cache) : IVocabularyLifecycleService
{
    private static readonly SemaphoreSlim[] MutationGates =
        Enumerable.Range(0, 256).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    public async Task<VocabularyImpactDto> ScanImpactAsync(
        int sourceVocabularyId, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Vocabularies.AnyAsync(v => v.Id == sourceVocabularyId, cancellationToken))
            throw new KeyNotFoundException("VOCABULARY_NOT_FOUND");

        var impact = await LoadImpactAsync(sourceVocabularyId, cancellationToken);
        return ToDto(impact);
    }

    public Task<VocabularyLifecycleResultDto> DeprecateAsync(
        int sourceVocabularyId, int actorUserId, VocabularyLifecycleMutationDto request,
        CancellationToken cancellationToken = default) => MutateAsync(
            "DEPRECATE", sourceVocabularyId, request.TargetVocabularyId, null, actorUserId,
            request.OperationId, request.ExpectedSourceVersion, cancellationToken,
            static (service, source, target, _, ct) => service.DeprecateCoreAsync(source, target!, ct));

    public Task<VocabularyLifecycleResultDto> MergeAsync(
        int sourceVocabularyId, int actorUserId, VocabularyLifecycleMutationDto request,
        CancellationToken cancellationToken = default) => MutateAsync(
            "MERGE", sourceVocabularyId, request.TargetVocabularyId, null, actorUserId,
            request.OperationId, request.ExpectedSourceVersion, cancellationToken,
            static (service, source, target, _, ct) => service.MergeCoreAsync(source, target!, ct));

    public Task<VocabularyLifecycleResultDto> ReplaceInSetAsync(
        int sourceVocabularyId, int vocabularySetId, int actorUserId, ReplaceVocabularyInSetDto request,
        CancellationToken cancellationToken = default) => MutateAsync(
            "REPLACE_IN_SET", sourceVocabularyId, request.TargetVocabularyId, vocabularySetId, actorUserId,
            request.OperationId, request.ExpectedSourceVersion, cancellationToken,
            static (service, source, target, setId, ct) => service.ReplaceInSetCoreAsync(source, target!, setId!.Value, ct));

    public Task<VocabularyLifecycleResultDto> RestoreAsync(
        int sourceVocabularyId, int actorUserId, VocabularyLifecycleMutationDto request,
        CancellationToken cancellationToken = default) => MutateAsync(
            "RESTORE", sourceVocabularyId, null, null, actorUserId,
            request.OperationId, request.ExpectedSourceVersion, cancellationToken,
            static (service, source, _, _, ct) => service.RestoreCoreAsync(source, ct),
            requiresReplacement: false);

    private async Task<VocabularyLifecycleResultDto> MutateAsync(
        string action,
        int sourceId,
        int? targetId,
        int? setId,
        int actorUserId,
        Guid operationId,
        int expectedSourceVersion,
        CancellationToken cancellationToken,
        Func<VocabularyLifecycleService, Vocabulary, Vocabulary?, int?, CancellationToken, Task<IReadOnlyCollection<int>>> mutation,
        bool requiresReplacement = true)
    {
        var gate = MutationGates[(int)((uint)sourceId % MutationGates.Length)];
        await gate.WaitAsync(cancellationToken);
        try
        {
            return await MutateUnderGateAsync(action, sourceId, targetId, setId, actorUserId,
                operationId, expectedSourceVersion, cancellationToken, mutation, requiresReplacement);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("VOCABULARY_LIFECYCLE_VERSION_CONFLICT");
        }
        catch (DbUpdateException)
        {
            dbContext.ChangeTracker.Clear();
            var committed = await dbContext.VocabularyLifecycleOperations.AsNoTracking()
                .SingleOrDefaultAsync(operation => operation.OperationId == operationId, cancellationToken);
            if (committed is not null)
            {
                var fingerprint = Fingerprint(
                    action, sourceId, targetId, setId, actorUserId, expectedSourceVersion);
                return await ReplayAsync(committed, fingerprint, cancellationToken);
            }
            throw new InvalidOperationException("VOCABULARY_LIFECYCLE_CONCURRENT_WRITE_CONFLICT");
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<VocabularyLifecycleResultDto> MutateUnderGateAsync(
        string action,
        int sourceId,
        int? targetId,
        int? setId,
        int actorUserId,
        Guid operationId,
        int expectedSourceVersion,
        CancellationToken cancellationToken,
        Func<VocabularyLifecycleService, Vocabulary, Vocabulary?, int?, CancellationToken, Task<IReadOnlyCollection<int>>> mutation,
        bool requiresReplacement = true)
    {
        if (actorUserId <= 0) throw new UnauthorizedAccessException("CONTENT_ADMIN_REQUIRED");
        if (operationId == Guid.Empty) throw new InvalidOperationException("OPERATION_ID_REQUIRED");

        var fingerprint = Fingerprint(
            action, sourceId, targetId, setId, actorUserId, expectedSourceVersion);
        var existing = await dbContext.VocabularyLifecycleOperations.AsNoTracking()
            .SingleOrDefaultAsync(operation => operation.OperationId == operationId, cancellationToken);
        if (existing is not null)
            return await ReplayAsync(existing, fingerprint, cancellationToken);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        existing = await dbContext.VocabularyLifecycleOperations
            .SingleOrDefaultAsync(operation => operation.OperationId == operationId, cancellationToken);
        if (existing is not null)
            return await ReplayAsync(existing, fingerprint, cancellationToken);

        var source = await dbContext.Vocabularies
            .SingleOrDefaultAsync(vocabulary => vocabulary.Id == sourceId, cancellationToken)
            ?? throw new KeyNotFoundException("VOCABULARY_NOT_FOUND");
        if (source.LifecycleVersion != expectedSourceVersion)
            throw new InvalidOperationException("VOCABULARY_LIFECYCLE_VERSION_CONFLICT");

        Vocabulary? target = null;
        if (requiresReplacement)
        {
            if (targetId is null) throw new InvalidOperationException("REPLACEMENT_REQUIRED");
            target = await dbContext.Vocabularies
                .SingleOrDefaultAsync(vocabulary => vocabulary.Id == targetId.Value, cancellationToken)
                ?? throw new KeyNotFoundException("REPLACEMENT_VOCABULARY_NOT_FOUND");
            if (target.RetirementStatus != VocabularyRetirementStatus.Active)
                throw new InvalidOperationException("REPLACEMENT_VOCABULARY_NOT_ACTIVE");
        }

        var impact = await LoadImpactAsync(sourceId, cancellationToken);
        if (requiresReplacement)
        {
            var decision = VocabularyLifecyclePolicy.Evaluate(new(
                sourceId, target!.Id, true,
                target.PublicationStatus == VocabularyPublicationStatus.Published,
                target.QualityScore, target.RightsCleared), impact);
            if (!decision.Allowed) throw new InvalidOperationException(decision.IssueCode);
        }
        else if (impact.ActiveBattleCount > 0 || impact.ActiveLeaderboardCount > 0)
        {
            throw new InvalidOperationException(VocabularyLifecyclePolicy.Blocked);
        }

        var affectedSetIds = await mutation(this, source, target, setId, cancellationToken);
        source.LifecycleVersion = checked(source.LifecycleVersion + 1);

        // Persist membership changes first so the aggregate difficulty query observes the new set.
        await dbContext.SaveChangesAsync(cancellationToken);
        foreach (var affectedSetId in affectedSetIds.Distinct())
            await RecalculateDifficultyAsync(affectedSetId, cancellationToken);

        var operation = new VocabularyLifecycleOperation
        {
            OperationId = operationId,
            Action = action,
            SourceVocabularyId = sourceId,
            TargetVocabularyId = targetId,
            VocabularySetId = setId,
            ActorUserId = actorUserId,
            PayloadFingerprint = fingerprint,
            ImpactClassification = Classify(impact),
            VocabularySetCount = impact.VocabularySetCount,
            ActiveLearningSessionCount = impact.ActiveLearningSessionCount,
            SrsProgressCount = impact.SrsProgressCount,
            ActiveBattleCount = impact.ActiveBattleCount,
            ActiveLeaderboardCount = impact.ActiveLeaderboardCount,
            ResultingSourceVersion = source.LifecycleVersion,
            PolicyVersion = VocabularyLifecyclePolicy.Version
        };
        dbContext.VocabularyLifecycleOperations.Add(operation);
        await dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        // Invalidate only after commit. Removing the key before commit lets another request
        // repopulate the old payload while this transaction is still invisible.
        // The database is already committed, so request cancellation must not leave a stale
        // lesson payload behind. A provider failure still surfaces and the idempotent replay
        // path above retries this cleanup without repeating the mutation.
        await InvalidateLessonPayloadsAsync(affectedSetIds, CancellationToken.None);

        return ToResult(operation, replayed: false);
    }

    private Task<IReadOnlyCollection<int>> DeprecateCoreAsync(
        Vocabulary source, Vocabulary target, CancellationToken cancellationToken)
    {
        if (source.RetirementStatus == VocabularyRetirementStatus.Archived)
            throw new InvalidOperationException("ARCHIVED_VOCABULARY_CANNOT_BE_DEPRECATED");
        source.RetirementStatus = VocabularyRetirementStatus.Deprecated;
        source.ReplacementVocabularyId = target.Id;
        source.RetiredAtUtc = DateTime.UtcNow;
        return AffectedSetIdsAsync(source.Id, cancellationToken);
    }

    private async Task<IReadOnlyCollection<int>> MergeCoreAsync(
        Vocabulary source, Vocabulary target, CancellationToken cancellationToken)
    {
        if (source.RetirementStatus == VocabularyRetirementStatus.Archived)
            throw new InvalidOperationException("VOCABULARY_ALREADY_ARCHIVED");

        var affectedSetIds = await MoveMembershipsAsync(source.Id, target.Id, null, cancellationToken);
        await MergeProgressAsync(source.Id, target.Id, cancellationToken);
        await AddVariantAsync(source, target, cancellationToken);

        source.RetirementStatus = VocabularyRetirementStatus.Archived;
        source.ReplacementVocabularyId = target.Id;
        source.RetiredAtUtc = DateTime.UtcNow;
        return affectedSetIds;
    }

    private async Task<IReadOnlyCollection<int>> ReplaceInSetCoreAsync(
        Vocabulary source, Vocabulary target, int vocabularySetId, CancellationToken cancellationToken)
    {
        var affected = await MoveMembershipsAsync(source.Id, target.Id, vocabularySetId, cancellationToken);
        if (affected.Count == 0) throw new KeyNotFoundException("SOURCE_MEMBERSHIP_NOT_FOUND");
        return affected;
    }

    private Task<IReadOnlyCollection<int>> RestoreCoreAsync(
        Vocabulary source, CancellationToken cancellationToken)
    {
        if (source.RetirementStatus != VocabularyRetirementStatus.Deprecated)
            throw new InvalidOperationException("ONLY_DEPRECATED_VOCABULARY_CAN_BE_RESTORED");
        source.RetirementStatus = VocabularyRetirementStatus.Active;
        source.ReplacementVocabularyId = null;
        source.RetiredAtUtc = null;
        return AffectedSetIdsAsync(source.Id, cancellationToken);
    }

    private async Task<List<int>> MoveMembershipsAsync(
        int sourceId, int targetId, int? onlySetId, CancellationToken cancellationToken)
    {
        var sourceQuery = dbContext.SetVocabularies.Where(link => link.VocabularyId == sourceId);
        if (onlySetId.HasValue) sourceQuery = sourceQuery.Where(link => link.VocabularySetId == onlySetId.Value);
        var sourceLinks = await sourceQuery.ToListAsync(cancellationToken);
        var setIds = sourceLinks.Select(link => link.VocabularySetId).Distinct().ToList();
        var targetLinks = await dbContext.SetVocabularies
            .Where(link => link.VocabularyId == targetId && setIds.Contains(link.VocabularySetId))
            .ToDictionaryAsync(link => link.VocabularySetId, cancellationToken);

        foreach (var sourceLink in sourceLinks)
        {
            if (targetLinks.TryGetValue(sourceLink.VocabularySetId, out var targetLink))
            {
                targetLink.Order = Math.Min(targetLink.Order, sourceLink.Order);
                targetLink.OverrideMeaning ??= sourceLink.OverrideMeaning;
                targetLink.OverrideExampleSentence ??= sourceLink.OverrideExampleSentence;
                targetLink.OverridePronunciation ??= sourceLink.OverridePronunciation;
                targetLink.OverrideDescription ??= sourceLink.OverrideDescription;
            }
            else
            {
                dbContext.SetVocabularies.Add(new SetVocabulary
                {
                    VocabularySetId = sourceLink.VocabularySetId,
                    VocabularyId = targetId,
                    Order = sourceLink.Order,
                    OverrideMeaning = sourceLink.OverrideMeaning,
                    OverrideExampleSentence = sourceLink.OverrideExampleSentence,
                    OverridePronunciation = sourceLink.OverridePronunciation,
                    OverrideDescription = sourceLink.OverrideDescription
                });
            }
            dbContext.SetVocabularies.Remove(sourceLink);
        }

        return setIds;
    }

    private async Task MergeProgressAsync(int sourceId, int targetId, CancellationToken cancellationToken)
    {
        var sources = await dbContext.UserVocabularyProgresses
            .Where(progress => progress.VocabularyId == sourceId).ToListAsync(cancellationToken);
        var userIds = sources.Select(progress => progress.UserId).ToList();
        var targets = await dbContext.UserVocabularyProgresses
            .Where(progress => progress.VocabularyId == targetId && userIds.Contains(progress.UserId))
            .ToDictionaryAsync(progress => progress.UserId, cancellationToken);

        foreach (var source in sources)
        {
            if (!targets.TryGetValue(source.UserId, out var target))
            {
                target = CloneProgress(source, targetId);
                dbContext.UserVocabularyProgresses.Add(target);
            }
            else
            {
                MergeProgressValues(source, target);
            }
            dbContext.UserVocabularyProgresses.Remove(source);
        }
    }

    private async Task AddVariantAsync(Vocabulary source, Vocabulary target, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(source.Word)) return;
        var normalized = source.Word.Trim().ToUpperInvariant();
        var existing = await dbContext.VocabularyVariants.SingleOrDefaultAsync(
            variant => variant.NormalizedValue == normalized, cancellationToken);
        if (existing is not null)
        {
            if (existing.VocabularyId != target.Id)
                throw new InvalidOperationException("VOCABULARY_VARIANT_CONFLICT");
            return;
        }
        dbContext.VocabularyVariants.Add(new VocabularyVariant
        {
            VocabularyId = target.Id,
            SourceVocabularyId = source.Id,
            Value = source.Word.Trim(),
            NormalizedValue = normalized,
            PolicyVersion = VocabularyLifecyclePolicy.Version
        });
    }

    private async Task RecalculateDifficultyAsync(int setId, CancellationToken cancellationToken)
    {
        var set = await dbContext.VocabularySets.SingleAsync(item => item.Id == setId, cancellationToken);
        var levels = await dbContext.SetVocabularies
            .Where(link => link.VocabularySetId == setId)
            .Select(link => link.Vocabulary!.CEFRLevel)
            .ToListAsync(cancellationToken);
        var values = levels.Where(level => level.HasValue).Select(level => (int)level!.Value).ToList();
        set.DifficultyScore = values.Count == 0 ? 0m : Math.Round((decimal)values.Average() * 20m, 2);
        set.DifficultyLevel = set.DifficultyScore switch
        {
            < 40m => VocabularyDifficultyLevel.Easy,
            < 75m => VocabularyDifficultyLevel.Medium,
            _ => VocabularyDifficultyLevel.Hard
        };
    }

    private async Task<ReferenceImpactCounts> LoadImpactAsync(int sourceId, CancellationToken cancellationToken)
    {
        var setCount = await dbContext.SetVocabularies.CountAsync(link => link.VocabularyId == sourceId, cancellationToken);
        var activeSessions = await dbContext.SessionVocabularies
            .Where(item => item.VocabularyId == sourceId && !item.LearningSession!.IsCompleted)
            .Select(item => item.LearningSessionId)
            .Distinct()
            .CountAsync(cancellationToken);
        var progressCount = await dbContext.UserVocabularyProgresses.CountAsync(
            progress => progress.VocabularyId == sourceId, cancellationToken);

        // Rounds pin vocabulary references. Legacy matches with no rounds remain unknown and blocking.
        var activeBattles = await dbContext.BattleSessions.CountAsync(
            battle => (battle.Status == BattleStatus.MatchInit ||
                      battle.Status == BattleStatus.InProgress ||
                      battle.Status == BattleStatus.Paused) &&
                      (battle.Rounds.Any(round => round.VocabularyId == sourceId) || !battle.Rounds.Any()),
            cancellationToken);
        return new(setCount, activeSessions, progressCount, activeBattles, 0);
    }

    private async Task<IReadOnlyCollection<int>> AffectedSetIdsAsync(
        int sourceId, CancellationToken cancellationToken) =>
        await dbContext.SetVocabularies.Where(link => link.VocabularyId == sourceId)
            .Select(link => link.VocabularySetId).Distinct().ToListAsync(cancellationToken);

    private static UserVocabularyProgress CloneProgress(UserVocabularyProgress source, int targetId)
    {
        var target = new UserVocabularyProgress { UserId = source.UserId, VocabularyId = targetId };
        CopyProgressValues(source, target);
        return target;
    }

    private static void MergeProgressValues(UserVocabularyProgress source, UserVocabularyProgress target)
    {
        var merged = VocabularyLifecyclePolicy.MergeProgress(
            Snapshot(source), Snapshot(target));
        target.CorrectAttempt = merged.CorrectAttempt;
        target.TotalAttempt = merged.TotalAttempt;
        target.EasinessFactor = merged.EasinessFactor;
        target.Interval = merged.Interval;
        target.Repetition = merged.Repetition;
        target.RetentionScore = merged.RetentionScore;
        target.NextReviewTime = merged.NextReviewTime;
        target.FirstLearnedAt = merged.FirstLearnedAt;
        target.MasteredAt = merged.MasteredAt;
        target.LastUpdated = source.LastUpdated > target.LastUpdated ? source.LastUpdated : target.LastUpdated;
        target.LastGrade = Math.Max(source.LastGrade, target.LastGrade);
        target.CorrectCount = checked(source.CorrectCount + target.CorrectCount);
        target.WrongCount = checked(source.WrongCount + target.WrongCount);
        target.InitialRecallCount = checked(source.InitialRecallCount + target.InitialRecallCount);
        target.InitialRecallCorrectCount = checked(source.InitialRecallCorrectCount + target.InitialRecallCorrectCount);
        target.LearningPracticeAttemptCount = checked(source.LearningPracticeAttemptCount + target.LearningPracticeAttemptCount);
        target.LearningPracticeSuccessCount = checked(source.LearningPracticeSuccessCount + target.LearningPracticeSuccessCount);
        target.RemediationAttemptCount = checked(source.RemediationAttemptCount + target.RemediationAttemptCount);
        target.RemediationSuccessCount = checked(source.RemediationSuccessCount + target.RemediationSuccessCount);
        target.MemoryState = MemoryStateRank(source.MemoryState) > MemoryStateRank(target.MemoryState)
            ? source.MemoryState : target.MemoryState;
    }

    private static void CopyProgressValues(UserVocabularyProgress source, UserVocabularyProgress target)
    {
        target.CorrectAttempt = source.CorrectAttempt;
        target.TotalAttempt = source.TotalAttempt;
        target.LastUpdated = source.LastUpdated;
        target.NextReviewTime = source.NextReviewTime;
        target.EasinessFactor = source.EasinessFactor;
        target.Interval = source.Interval;
        target.Repetition = source.Repetition;
        target.LastGrade = source.LastGrade;
        target.CorrectCount = source.CorrectCount;
        target.WrongCount = source.WrongCount;
        target.RetentionScore = source.RetentionScore;
        target.MemoryState = source.MemoryState;
        target.FirstLearnedAt = source.FirstLearnedAt;
        target.MasteredAt = source.MasteredAt;
        target.InitialRecallCount = source.InitialRecallCount;
        target.InitialRecallCorrectCount = source.InitialRecallCorrectCount;
        target.LearningPracticeAttemptCount = source.LearningPracticeAttemptCount;
        target.LearningPracticeSuccessCount = source.LearningPracticeSuccessCount;
        target.RemediationAttemptCount = source.RemediationAttemptCount;
        target.RemediationSuccessCount = source.RemediationSuccessCount;
    }

    private static VocabularyProgressSnapshot Snapshot(UserVocabularyProgress value) => new(
        value.CorrectAttempt, value.TotalAttempt, value.EasinessFactor, value.Interval,
        value.Repetition, value.RetentionScore, value.NextReviewTime,
        value.FirstLearnedAt, value.MasteredAt);

    private static int MemoryStateRank(string state) => state.ToUpperInvariant() switch
    {
        "MASTERED" => 3,
        "REVIEW" => 2,
        "LEARNING" => 1,
        _ => 0
    };

    private static VocabularyImpactDto ToDto(ReferenceImpactCounts impact) => new(
        impact.VocabularySetCount, impact.ActiveLearningSessionCount, impact.SrsProgressCount,
        impact.ActiveBattleCount, impact.ActiveLeaderboardCount, Classify(impact));

    private static string Classify(ReferenceImpactCounts impact) =>
        impact.ActiveBattleCount > 0 || impact.ActiveLeaderboardCount > 0
            ? VocabularyLifecyclePolicy.Blocked
            : impact.Values.Any(value => value > 0)
                ? VocabularyLifecyclePolicy.Warn
                : VocabularyLifecyclePolicy.Safe;

    private static string Fingerprint(
        string action,
        int sourceId,
        int? targetId,
        int? setId,
        int actorUserId,
        int expectedVersion) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{VocabularyLifecyclePolicy.Version}|{action}|{sourceId}|{targetId}|{setId}|{actorUserId}|{expectedVersion}")))
            .ToLowerInvariant();

    private async Task<VocabularyLifecycleResultDto> ReplayAsync(
        VocabularyLifecycleOperation operation,
        string fingerprint,
        CancellationToken cancellationToken)
    {
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(operation.PayloadFingerprint), Encoding.ASCII.GetBytes(fingerprint)))
            throw new InvalidOperationException("IDEMPOTENCY_CONFLICT");

        // A previous request may have committed and then failed while invalidating cache.
        // Replaying the same operation is therefore also the repair path for that partial
        // infrastructure failure.
        var affectedSetIds = await dbContext.SetVocabularies.AsNoTracking()
            .Where(link => link.VocabularyId == operation.SourceVocabularyId ||
                           (operation.TargetVocabularyId.HasValue &&
                            link.VocabularyId == operation.TargetVocabularyId.Value))
            .Select(link => link.VocabularySetId)
            .Distinct()
            .ToListAsync(cancellationToken);
        if (operation.VocabularySetId.HasValue)
            affectedSetIds.Add(operation.VocabularySetId.Value);
        await InvalidateLessonPayloadsAsync(affectedSetIds, cancellationToken);

        return ToResult(operation, replayed: true);
    }

    private async Task InvalidateLessonPayloadsAsync(
        IEnumerable<int> affectedSetIds,
        CancellationToken cancellationToken)
    {
        foreach (var affectedSetId in affectedSetIds.Distinct())
            await cache.RemoveAsync($"lesson_payload:{affectedSetId}", cancellationToken);
    }

    private static VocabularyLifecycleResultDto ToResult(
        VocabularyLifecycleOperation operation, bool replayed) => new(
        operation.OperationId, operation.Action, operation.SourceVocabularyId,
        operation.TargetVocabularyId, operation.VocabularySetId,
        operation.ResultingSourceVersion, operation.ImpactClassification,
        replayed, operation.PolicyVersion);
}
