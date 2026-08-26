using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Application.Services;

public sealed class PronunciationSkillProfileService(
    IUnitOfWork uow,
    IPronunciationMemoryImpactPolicy impactPolicy)
    : IPronunciationSkillProfileService
{
    public const string EventType = "PronunciationResultReleasedV1";
    public const string SchemaVersion = "1.0";
    public const string Source = "M05";
    public const string ConsumerId = "m04-pronunciation-skill-profile-v1";
    public const string EligibilityReason = "ELIGIBLE_NORMALIZED_RESULT";

    private static readonly HashSet<string> Classifications =
        ["MASTERED", "GOOD", "NEEDS_PRACTICE", "SUBSTANDARD"];

    public async Task<PronunciationSkillProfileDto> ApplyAsync(
        PronunciationResultReleasedV1 message, CancellationToken ct = default)
    {
        Validate(message);
        var impact = impactPolicy.Evaluate(message.Classification);
        var evidence = new PronunciationSkillEvidence
        {
            EventId = message.EventId,
            AudioAttemptId = message.AudioAttemptId,
            UserId = message.UserId,
            VocabularyId = message.VocabularyId,
            OccurredAtUtc = message.OccurredAtUtc,
            TargetAccent = message.TargetAccent,
            AccuracyScore = message.AccuracyScore,
            FluencyScore = message.FluencyScore,
            CompletenessScore = message.CompletenessScore,
            PronunciationScore = message.PronunciationScore,
            Classification = message.Classification,
            ResultCode = message.ResultCode,
            ScoreCapReason = message.ScoreCapReason,
            AssessmentPolicyVersion = message.AssessmentPolicyVersion,
            PublicationPolicyVersion = message.PublicationPolicyVersion,
            Provider = message.Provider,
            ProviderVersion = message.ProviderVersion,
            EligibilityReasonCode = message.EligibilityReasonCode,
            ImpactDisposition = impact.ImpactDisposition,
            ImpactReasonCode = impact.ImpactReasonCode,
            ImpactPolicyVersion = impact.PolicyVersion,
            PayloadDigest = ComputeDigest(message),
            ProcessedAtUtc = DateTime.UtcNow
        };
        var now = DateTime.UtcNow;
        var claim = new PronunciationSkillInboxClaim
        {
            ConsumerId = ConsumerId,
            EventId = message.EventId,
            Source = message.Source,
            AudioAttemptId = message.AudioAttemptId,
            EventType = message.EventType,
            DeduplicationKey = message.DeduplicationKey,
            PayloadDigest = evidence.PayloadDigest,
            ClaimedAtUtc = now,
            LastSeenAtUtc = now,
            DeliveryCount = 1
        };
        var applied = await uow.PronunciationSkillProfile.ApplyAsync(evidence, claim, ct);
        return Map(message, applied, impact);
    }

    public static string ExpectedDeduplicationKey(Guid audioAttemptId) =>
        $"m05:pronunciation-result:{audioAttemptId:D}:m04:v1";

    internal static void Validate(PronunciationResultReleasedV1 message)
    {
        if (message.EventId == Guid.Empty || message.AudioAttemptId == Guid.Empty ||
            message.UserId <= 0 || message.VocabularyId <= 0 ||
            message.EventType != EventType || message.SchemaVersion != SchemaVersion ||
            message.Source != Source || message.EligibilityReasonCode != EligibilityReason ||
            message.DeduplicationKey != ExpectedDeduplicationKey(message.AudioAttemptId) ||
            message.OccurredAtUtc == default || message.OccurredAtUtc.Kind != DateTimeKind.Utc ||
            !Classifications.Contains(message.Classification) ||
            !ResultMatchesClassification(message.ResultCode, message.Classification) ||
            !ValidText(message.TargetAccent, 20) ||
            !ValidText(message.AssessmentPolicyVersion, 50) ||
            !ValidText(message.PublicationPolicyVersion, 50) ||
            !ValidText(message.Provider, 50) || !ValidText(message.ProviderVersion, 50) ||
            !ValidOptionalText(message.ScoreCapReason, 50) ||
            !ValidScore(message.AccuracyScore) || !ValidScore(message.FluencyScore) ||
            !ValidScore(message.CompletenessScore) || !ValidScore(message.PronunciationScore))
            throw new BadRequestException("Pronunciation progress event is invalid or not releasable.");
    }

    private static bool ResultMatchesClassification(string resultCode, string classification) =>
        classification switch
        {
            "MASTERED" => resultCode == "Perfect",
            "GOOD" or "NEEDS_PRACTICE" => resultCode == "NearMiss",
            "SUBSTANDARD" => resultCode == "Wrong",
            _ => false
        };

    private static bool ValidText(string value, int maxLength) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= maxLength && value == value.Trim();

    private static bool ValidOptionalText(string? value, int maxLength) =>
        value is null || (value.Length > 0 && value.Length <= maxLength && value == value.Trim());

    private static bool ValidScore(double value) =>
        !double.IsNaN(value) && !double.IsInfinity(value) && value is >= 0 and <= 100;

    public static string ComputeDigest(PronunciationResultReleasedV1 message)
    {
        var canonical = string.Join('|',
            message.EventId.ToString("N"), message.EventType, message.SchemaVersion,
            message.OccurredAtUtc.ToString("O", CultureInfo.InvariantCulture), message.Source,
            message.AudioAttemptId.ToString("N"), message.DeduplicationKey,
            message.UserId, message.VocabularyId,
            message.TargetAccent,
            message.AccuracyScore.ToString("R", CultureInfo.InvariantCulture),
            message.FluencyScore.ToString("R", CultureInfo.InvariantCulture),
            message.CompletenessScore.ToString("R", CultureInfo.InvariantCulture),
            message.PronunciationScore.ToString("R", CultureInfo.InvariantCulture),
            message.Classification, message.ResultCode, message.ScoreCapReason ?? "",
            message.AssessmentPolicyVersion, message.PublicationPolicyVersion,
            message.Provider, message.ProviderVersion, message.EligibilityReasonCode);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    private static PronunciationSkillProfileDto Map(
        PronunciationResultReleasedV1 message,
        Interfaces.Repositories.PronunciationSkillApplyData applied,
        PronunciationMemoryImpactDecision impact) => new()
        {
            ProfileId = applied.Profile.Id,
            EventId = message.EventId,
            AudioAttemptId = message.AudioAttemptId,
            Replayed = applied.Replayed,
            UserId = applied.Profile.UserId,
            VocabularyId = applied.Profile.VocabularyId,
            TargetAccent = applied.Profile.TargetAccent,
            AssessmentPolicyVersion = applied.Profile.AssessmentPolicyVersion,
            Provider = applied.Profile.Provider,
            ProviderVersion = applied.Profile.ProviderVersion,
            ImpactDisposition = impact.ImpactDisposition,
            ImpactReasonCode = impact.ImpactReasonCode,
            ImpactPolicyVersion = applied.Profile.ImpactPolicyVersion,
            MemoryMutationAllowed = impact.MemoryMutationAllowed,
            MaxIntervalDeltaDays = impact.MaxIntervalDeltaDays,
            MaxEasinessFactorDelta = impact.MaxEasinessFactorDelta,
            MemoryImpactReasonCode = impact.MemoryImpactReasonCode,
            TotalEvidenceCount = applied.Profile.TotalEvidenceCount,
            MasteredCount = applied.Profile.MasteredCount,
            GoodCount = applied.Profile.GoodCount,
            NeedsPracticeCount = applied.Profile.NeedsPracticeCount,
            SubstandardCount = applied.Profile.SubstandardCount,
            CurrentMasteredStreak = applied.Profile.CurrentMasteredStreak,
            LastPronunciationScore = applied.Profile.LastPronunciationScore,
            LastClassification = applied.Profile.LastClassification,
            LastEvidenceAtUtc = applied.Profile.LastEvidenceAtUtc
        };
}
