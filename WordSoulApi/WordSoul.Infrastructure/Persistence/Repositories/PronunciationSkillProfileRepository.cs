using System.Data;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Domain.Entities;

namespace WordSoul.Infrastructure.Persistence.Repositories;

public sealed class PronunciationSkillProfileRepository(WordSoulDbContext context)
    : IPronunciationSkillProfileRepository
{
    public async Task<PronunciationSkillApplyData> ApplyAsync(
        PronunciationSkillEvidence evidence,
        PronunciationSkillInboxClaim claim,
        CancellationToken ct = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, ct);
        var matchingClaims = await context.PronunciationSkillInboxClaims.Where(x =>
            (x.ConsumerId == claim.ConsumerId && x.EventId == claim.EventId) ||
            (x.ConsumerId == claim.ConsumerId && x.Source == claim.Source &&
             x.AudioAttemptId == claim.AudioAttemptId && x.EventType == claim.EventType))
            .Take(2).ToListAsync(ct);
        var matchingEvidence = await context.PronunciationSkillEvidences.Where(x =>
            x.EventId == evidence.EventId || x.AudioAttemptId == evidence.AudioAttemptId)
            .Take(2).ToListAsync(ct);
        if (matchingClaims.Count > 1 || matchingEvidence.Count > 1)
            throw new IdempotencyConflictException();
        var existingClaim = matchingClaims.SingleOrDefault();
        var existing = matchingEvidence.SingleOrDefault();
        if (existingClaim is not null)
        {
            if (existingClaim.EventId != claim.EventId ||
                existingClaim.Source != claim.Source ||
                existingClaim.AudioAttemptId != claim.AudioAttemptId ||
                existingClaim.EventType != claim.EventType ||
                existingClaim.DeduplicationKey != claim.DeduplicationKey ||
                existingClaim.PayloadDigest != claim.PayloadDigest || existing is null ||
                existing.EventId != evidence.EventId || existing.AudioAttemptId != evidence.AudioAttemptId ||
                existing.PayloadDigest != evidence.PayloadDigest)
                throw new IdempotencyConflictException();
            existingClaim.LastSeenAtUtc = DateTime.UtcNow;
            existingClaim.DeliveryCount++;
            await context.SaveChangesAsync(ct);
            var claimedProfile = await FindProfileAsync(existing, ct)
                ?? throw new InvalidOperationException("Pronunciation evidence profile is missing.");
            await transaction.CommitAsync(ct);
            return new PronunciationSkillApplyData(claimedProfile, true);
        }

        if (existing is not null)
        {
            if (existing.EventId != evidence.EventId ||
                existing.AudioAttemptId != evidence.AudioAttemptId ||
                existing.PayloadDigest != evidence.PayloadDigest)
                throw new IdempotencyConflictException();
            context.PronunciationSkillInboxClaims.Add(claim);
            await context.SaveChangesAsync(ct);
            var replayProfile = await FindProfileAsync(existing, ct)
                ?? throw new InvalidOperationException("Pronunciation evidence profile is missing.");
            await transaction.CommitAsync(ct);
            return new PronunciationSkillApplyData(replayProfile, true);
        }

        context.PronunciationSkillInboxClaims.Add(claim);
        context.PronunciationSkillEvidences.Add(evidence);
        await context.SaveChangesAsync(ct);

        var profile = await FindProfileAsync(evidence, ct);
        var now = DateTime.UtcNow;
        if (profile is null)
        {
            profile = new PronunciationSkillProfile
            {
                UserId = evidence.UserId,
                VocabularyId = evidence.VocabularyId,
                TargetAccent = evidence.TargetAccent,
                AssessmentPolicyVersion = evidence.AssessmentPolicyVersion,
                Provider = evidence.Provider,
                ProviderVersion = evidence.ProviderVersion,
                ImpactPolicyVersion = evidence.ImpactPolicyVersion,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            context.PronunciationSkillProfiles.Add(profile);
        }

        var cohort = await context.PronunciationSkillEvidences.AsNoTracking()
            .Where(x => x.UserId == evidence.UserId && x.VocabularyId == evidence.VocabularyId &&
                x.TargetAccent == evidence.TargetAccent &&
                x.AssessmentPolicyVersion == evidence.AssessmentPolicyVersion &&
                x.Provider == evidence.Provider && x.ProviderVersion == evidence.ProviderVersion)
            .OrderByDescending(x => x.OccurredAtUtc).ThenByDescending(x => x.EventId)
            .ToListAsync(ct);
        var latest = cohort[0];
        profile.TotalEvidenceCount = cohort.Count;
        profile.MasteredCount = cohort.Count(x => x.Classification == "MASTERED");
        profile.GoodCount = cohort.Count(x => x.Classification == "GOOD");
        profile.NeedsPracticeCount = cohort.Count(x => x.Classification == "NEEDS_PRACTICE");
        profile.SubstandardCount = cohort.Count(x => x.Classification == "SUBSTANDARD");
        profile.CurrentMasteredStreak = cohort.TakeWhile(x => x.Classification == "MASTERED").Count();
        profile.LastPronunciationScore = latest.PronunciationScore;
        profile.LastClassification = latest.Classification;
        profile.LastEvidenceAtUtc = latest.OccurredAtUtc;
        profile.LastEventId = latest.EventId;
        profile.ImpactPolicyVersion = evidence.ImpactPolicyVersion;
        profile.UpdatedAtUtc = now;

        await context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new PronunciationSkillApplyData(profile, false);
    }

    public async Task<PronunciationSkillQuarantineRecord> RecordQuarantineAsync(
        PronunciationSkillQuarantineRecord record, CancellationToken ct = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, ct);
        var existing = await context.PronunciationSkillQuarantineRecords.SingleOrDefaultAsync(x =>
            x.ConsumerId == record.ConsumerId && x.EventId == record.EventId &&
            x.PayloadDigest == record.PayloadDigest && x.ReasonCode == record.ReasonCode, ct);
        if (existing is not null)
        {
            existing.LastSeenAtUtc = DateTime.UtcNow;
            existing.DeliveryCount++;
            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return existing;
        }

        context.PronunciationSkillQuarantineRecords.Add(record);
        await context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return record;
    }

    public async Task<PronunciationSkillReconcileData> ReconcileAsync(
        string consumerId, Guid eventId, Guid audioAttemptId, string payloadDigest,
        CancellationToken ct = default)
    {
        var claims = await context.PronunciationSkillInboxClaims.AsNoTracking().Where(x =>
            (x.ConsumerId == consumerId && x.EventId == eventId) ||
            (x.ConsumerId == consumerId && x.AudioAttemptId == audioAttemptId))
            .Take(2).ToListAsync(ct);
        var evidences = await context.PronunciationSkillEvidences.AsNoTracking().Where(x =>
            x.EventId == eventId || x.AudioAttemptId == audioAttemptId)
            .Take(2).ToListAsync(ct);
        var claim = claims.Count == 1 ? claims[0] : null;
        var evidence = evidences.Count == 1 ? evidences[0] : null;
        var outcome = claims.Count == 1 && evidences.Count == 1 &&
            claim!.EventId == eventId && claim.AudioAttemptId == audioAttemptId &&
            claim.PayloadDigest == payloadDigest && evidence!.PayloadDigest == payloadDigest
                ? "APPLIED"
                : claims.Count > 0 || evidences.Count > 0 ? "CONFLICT" : "NOT_FOUND";
        PronunciationSkillProfile? profile = null;
        if (outcome == "APPLIED")
            profile = await FindProfileAsync(evidence!, ct);

        var quarantine = await context.PronunciationSkillQuarantineRecords.SingleOrDefaultAsync(x =>
            x.ConsumerId == consumerId && x.EventId == eventId && x.PayloadDigest == payloadDigest, ct);
        if (quarantine is not null)
        {
            quarantine.LastReconciledAtUtc = DateTime.UtcNow;
            quarantine.ReconcileOutcome = outcome;
            if (outcome is "APPLIED" or "CONFLICT")
                quarantine.Status = outcome == "APPLIED" ? "RESOLVED_APPLIED" : "CONFIRMED_CONFLICT";
            await context.SaveChangesAsync(ct);
        }
        return new PronunciationSkillReconcileData(outcome, profile, quarantine);
    }

    private Task<PronunciationSkillProfile?> FindProfileAsync(
        PronunciationSkillEvidence evidence, CancellationToken ct) =>
        context.PronunciationSkillProfiles.SingleOrDefaultAsync(x =>
            x.UserId == evidence.UserId && x.VocabularyId == evidence.VocabularyId &&
            x.TargetAccent == evidence.TargetAccent &&
            x.AssessmentPolicyVersion == evidence.AssessmentPolicyVersion &&
            x.Provider == evidence.Provider && x.ProviderVersion == evidence.ProviderVersion, ct);
}
