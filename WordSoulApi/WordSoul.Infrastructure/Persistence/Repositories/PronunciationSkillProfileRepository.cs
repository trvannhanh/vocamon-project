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
        PronunciationSkillEvidence evidence, CancellationToken ct = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, ct);
        var existing = await context.PronunciationSkillEvidences.SingleOrDefaultAsync(x =>
            x.EventId == evidence.EventId || x.AudioAttemptId == evidence.AudioAttemptId, ct);
        if (existing is not null)
        {
            if (existing.EventId != evidence.EventId ||
                existing.AudioAttemptId != evidence.AudioAttemptId ||
                existing.PayloadDigest != evidence.PayloadDigest)
                throw new IdempotencyConflictException();
            var replayProfile = await FindProfileAsync(existing, ct)
                ?? throw new InvalidOperationException("Pronunciation evidence profile is missing.");
            await transaction.CommitAsync(ct);
            return new PronunciationSkillApplyData(replayProfile, true);
        }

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

    private Task<PronunciationSkillProfile?> FindProfileAsync(
        PronunciationSkillEvidence evidence, CancellationToken ct) =>
        context.PronunciationSkillProfiles.SingleOrDefaultAsync(x =>
            x.UserId == evidence.UserId && x.VocabularyId == evidence.VocabularyId &&
            x.TargetAccent == evidence.TargetAccent &&
            x.AssessmentPolicyVersion == evidence.AssessmentPolicyVersion &&
            x.Provider == evidence.Provider && x.ProviderVersion == evidence.ProviderVersion, ct);
}
