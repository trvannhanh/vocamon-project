using System.Security.Cryptography;
using System.Text;

namespace WordSoul.Application.Policies;

public static class VocabularyLifecyclePolicy
{
    public const string Version = "M02-DEPRECATION-REPLACEMENT-1.0";
    public const string Safe = "SAFE_NO_ACTIVE_REF";
    public const string Warn = "WARN_CASCADE_UPDATE";
    public const string Blocked = "BLOCKING_HARD_DEPENDENCY";

    public static VocabularyLifecycleDecision Evaluate(
        VocabularyLifecycleRequest request,
        ReferenceImpactCounts impact)
    {
        if (request.SourceVocabularyId <= 0 || request.TargetVocabularyId <= 0 ||
            request.SourceVocabularyId == request.TargetVocabularyId)
            return Denied("INVALID_REPLACEMENT_IDENTITY", impact);
        if (!request.ActorIsContentAdmin)
            return Denied("CONTENT_ADMIN_REQUIRED", impact);
        if (!request.TargetIsPublished)
            return Denied("REPLACEMENT_NOT_PUBLISHED", impact);
        if (request.TargetQualityScore < 80m)
            return Denied("SUBSTANDARD_REPLACEMENT_HEADWORD", impact);
        if (!request.TargetRightsCleared)
            return Denied("ASSET_RIGHTS_NOT_CLEARED", impact);

        var classification = Classify(impact);
        if (classification == Blocked)
            return Denied(Blocked, impact);

        return new(true, null, classification, PreserveHistory: true,
            PhysicalDeleteAllowed: false, RequiresTransaction: true,
            RequiresCacheInvalidation: true, RequiresAudit: true);
    }

    public static VocabularyProgressMerge MergeProgress(
        VocabularyProgressSnapshot source,
        VocabularyProgressSnapshot target) => new(
        CorrectAttempt: checked(source.CorrectAttempt + target.CorrectAttempt),
        TotalAttempt: checked(source.TotalAttempt + target.TotalAttempt),
        EasinessFactor: Math.Max(source.EasinessFactor, target.EasinessFactor),
        Interval: Math.Max(source.Interval, target.Interval),
        Repetition: Math.Max(source.Repetition, target.Repetition),
        RetentionScore: Math.Max(source.RetentionScore, target.RetentionScore),
        NextReviewTime: source.NextReviewTime <= target.NextReviewTime
            ? source.NextReviewTime : target.NextReviewTime,
        FirstLearnedAt: Earliest(source.FirstLearnedAt, target.FirstLearnedAt),
        MasteredAt: Earliest(source.MasteredAt, target.MasteredAt));

    private static string Classify(ReferenceImpactCounts impact)
    {
        if (impact.Values.Any(value => value < 0))
            throw new ArgumentOutOfRangeException(nameof(impact));
        if (impact.ActiveBattleCount > 0 || impact.ActiveLeaderboardCount > 0)
            return Blocked;
        return impact.Values.Any(value => value > 0) ? Warn : Safe;
    }

    private static VocabularyLifecycleDecision Denied(
        string issueCode, ReferenceImpactCounts impact) => new(
        false, issueCode, Classify(impact), PreserveHistory: true,
        PhysicalDeleteAllowed: false, RequiresTransaction: true,
        RequiresCacheInvalidation: false, RequiresAudit: true);

    private static DateTime? Earliest(DateTime? left, DateTime? right) =>
        left is null ? right : right is null ? left : left <= right ? left : right;
}

public sealed record VocabularyLifecycleRequest(
    int SourceVocabularyId,
    int TargetVocabularyId,
    bool ActorIsContentAdmin,
    bool TargetIsPublished,
    decimal TargetQualityScore,
    bool TargetRightsCleared);

public sealed record ReferenceImpactCounts(
    int VocabularySetCount,
    int ActiveLearningSessionCount,
    int SrsProgressCount,
    int ActiveBattleCount,
    int ActiveLeaderboardCount)
{
    public IReadOnlyList<int> Values =>
        [VocabularySetCount, ActiveLearningSessionCount, SrsProgressCount,
         ActiveBattleCount, ActiveLeaderboardCount];
}

public sealed record VocabularyLifecycleDecision(
    bool Allowed,
    string? IssueCode,
    string ImpactClassification,
    bool PreserveHistory,
    bool PhysicalDeleteAllowed,
    bool RequiresTransaction,
    bool RequiresCacheInvalidation,
    bool RequiresAudit);

public sealed record VocabularyProgressSnapshot(
    int CorrectAttempt,
    int TotalAttempt,
    double EasinessFactor,
    int Interval,
    int Repetition,
    decimal RetentionScore,
    DateTime NextReviewTime,
    DateTime? FirstLearnedAt,
    DateTime? MasteredAt);

public sealed record VocabularyProgressMerge(
    int CorrectAttempt,
    int TotalAttempt,
    double EasinessFactor,
    int Interval,
    int Repetition,
    decimal RetentionScore,
    DateTime NextReviewTime,
    DateTime? FirstLearnedAt,
    DateTime? MasteredAt);

public static class VocabularyAssetReplacementPolicy
{
    public const string Version = "M02-ASSET-REPLACEMENT-LIFECYCLE-1.0";

    public static AssetReplacementDecision Evaluate(AssetReplacementRequest request)
    {
        if (!request.ActorIsContentAdmin)
            return Denied("CONTENT_ADMIN_REQUIRED");
        if (string.IsNullOrWhiteSpace(request.NewAssetId) ||
            string.Equals(request.OldAssetId, request.NewAssetId, StringComparison.Ordinal))
            return Denied("INVALID_ASSET_REPLACEMENT");
        if (!request.RightsCleared || string.IsNullOrWhiteSpace(request.LicenseType))
            return Denied("ASSET_RIGHTS_NOT_CLEARED");
        if (request.CurrentRevision < 0 || request.CurrentQualityScore is < 0 or > 100)
            return Denied("INVALID_CURRENT_REVISION");

        var nextRevision = checked(request.CurrentRevision + 1);
        var quality = request.AssetType == LearningAssetType.Audio && request.AudioWasMissing
            ? Math.Min(100m, request.CurrentQualityScore + 25m)
            : request.CurrentQualityScore;
        var digestSource = string.Join('|', Version, request.CurrentRevisionDigest,
            request.AssetType, request.NewAssetId, nextRevision);
        var digest = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(digestSource))).ToLowerInvariant();

        return new(true, null, nextRevision, digest, quality,
            PinExistingSessions: true, IncrementNewAssetRefCount: true,
            DecrementOldAssetRefCount: !string.IsNullOrWhiteSpace(request.OldAssetId),
            RequiresCacheInvalidation: true, RequiresAudit: true);
    }

    private static AssetReplacementDecision Denied(string issueCode) => new(
        false, issueCode, 0, null, 0, PinExistingSessions: true,
        IncrementNewAssetRefCount: false, DecrementOldAssetRefCount: false,
        RequiresCacheInvalidation: false, RequiresAudit: true);
}

public enum LearningAssetType { Audio, Image }

public sealed record AssetReplacementRequest(
    LearningAssetType AssetType,
    string? OldAssetId,
    string NewAssetId,
    bool RightsCleared,
    string? LicenseType,
    bool ActorIsContentAdmin,
    int CurrentRevision,
    string CurrentRevisionDigest,
    decimal CurrentQualityScore,
    bool AudioWasMissing);

public sealed record AssetReplacementDecision(
    bool Allowed,
    string? IssueCode,
    int NewRevision,
    string? NewRevisionDigest,
    decimal NewQualityScore,
    bool PinExistingSessions,
    bool IncrementNewAssetRefCount,
    bool DecrementOldAssetRefCount,
    bool RequiresCacheInvalidation,
    bool RequiresAudit);

public static class ActiveSetChangeImpactPolicy
{
    public const string Version = "M02-ACTIVE-SET-CHANGE-IMPACT-A-1.0";

    public static ActiveSetChangeDecision Evaluate(ActiveSetChangeRequest request)
    {
        var recalled = request.NewStatus is VocabularySetLifecycleStatus.Archived
            or VocabularySetLifecycleStatus.Unpublished;
        return new(
            ExistingSessionUsesPinnedRevision: true,
            ExistingSessionRevisionDigest: request.PinnedRevisionDigest,
            NewSessionAllowed: !recalled,
            CompletionAllowed: true,
            RewardAllowed: !recalled,
            PreserveVocabularyProgress: true,
            InvalidateLessonPayload: true,
            PublishSetMutatedEvent: true,
            IssueCode: recalled ? "VOCABULARY_SET_RECALLED" : null);
    }
}

public enum VocabularySetLifecycleStatus { Published, Unpublished, Archived }

public sealed record ActiveSetChangeRequest(
    string PinnedRevisionDigest,
    string CurrentRevisionDigest,
    VocabularySetLifecycleStatus NewStatus);

public sealed record ActiveSetChangeDecision(
    bool ExistingSessionUsesPinnedRevision,
    string ExistingSessionRevisionDigest,
    bool NewSessionAllowed,
    bool CompletionAllowed,
    bool RewardAllowed,
    bool PreserveVocabularyProgress,
    bool InvalidateLessonPayload,
    bool PublishSetMutatedEvent,
    string? IssueCode);

public static class ContentDecisionAppealPolicy
{
    public const string Version = "M02-CONTENT-DECISION-APPEAL-1.0";
    public static readonly TimeSpan AppealWindow = TimeSpan.FromDays(14);
    public static readonly TimeSpan EvidenceWindow = TimeSpan.FromDays(7);

    public static AppealPolicyDecision ValidateSubmission(AppealSubmission request)
    {
        if (!request.ActorIsContentOwner)
            return Denied("CONTENT_OWNER_REQUIRED");
        if (request.SubmittedAtUtc < request.DecisionAtUtc ||
            request.SubmittedAtUtc - request.DecisionAtUtc > AppealWindow)
            return Denied("APPEAL_WINDOW_EXPIRED_14D");
        if (request.ExistingAppealForVersion)
            return Denied("MAX_APPEALS_PER_VERSION_REACHED");
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 30)
            return Denied("APPEAL_REASON_MIN_LENGTH_30");
        if (request.IsCopyrightDecision && string.IsNullOrWhiteSpace(request.RightsEvidenceId))
            return Denied("RIGHTS_EVIDENCE_REQUIRED_REL04");
        return new(true, null, ContentAppealState.Submitted, null, RequiresAudit: true);
    }

    public static AppealPolicyDecision AssignReviewer(
        ContentAppealState currentState, int originalModeratorId, int reviewerId)
    {
        if (currentState != ContentAppealState.Submitted)
            return Denied("INVALID_APPEAL_TRANSITION");
        if (reviewerId <= 0 || reviewerId == originalModeratorId)
            return Denied("INDEPENDENT_REVIEWER_REQUIRED");
        return new(true, null, ContentAppealState.UnderReview, null, RequiresAudit: true);
    }

    public static AppealPolicyDecision Decide(
        ContentAppealState currentState,
        bool reviewerIsPrivileged,
        int originalModeratorId,
        int reviewerId,
        string reviewerNotes,
        AppealResolution resolution,
        DateTime decidedAtUtc)
    {
        if (!reviewerIsPrivileged)
            return Denied("APPEAL_REVIEW_ROLE_REQUIRED");
        if (reviewerId == originalModeratorId)
            return Denied("INDEPENDENT_REVIEWER_REQUIRED");
        if (reviewerId <= 0)
            return Denied("INDEPENDENT_REVIEWER_REQUIRED");
        if (currentState is not (ContentAppealState.UnderReview or ContentAppealState.EvidenceRequested))
            return Denied("INVALID_APPEAL_TRANSITION");
        if (string.IsNullOrWhiteSpace(reviewerNotes) || reviewerNotes.Trim().Length < 20)
            return Denied("REVIEWER_NOTES_MIN_LENGTH_20");

        return resolution switch
        {
            AppealResolution.RequestEvidence when currentState == ContentAppealState.UnderReview => new(true, null,
                ContentAppealState.EvidenceRequested,
                decidedAtUtc.Add(EvidenceWindow), RequiresAudit: true),
            AppealResolution.RequestEvidence => Denied("EVIDENCE_ALREADY_REQUESTED"),
            AppealResolution.Approve => new(true, null,
                ContentAppealState.AppealApproved, null, RequiresAudit: true),
            AppealResolution.Reject => new(true, null,
                ContentAppealState.AppealRejected, null, RequiresAudit: true),
            _ => Denied("INVALID_APPEAL_RESOLUTION")
        };
    }

    private static AppealPolicyDecision Denied(string issueCode) =>
        new(false, issueCode, null, null, RequiresAudit: true);
}

public enum ContentAppealState
{
    Submitted,
    UnderReview,
    EvidenceRequested,
    AppealApproved,
    AppealRejected
}

public enum AppealResolution { RequestEvidence, Approve, Reject }

public sealed record AppealSubmission(
    bool ActorIsContentOwner,
    DateTime DecisionAtUtc,
    DateTime SubmittedAtUtc,
    bool ExistingAppealForVersion,
    string Reason,
    bool IsCopyrightDecision,
    string? RightsEvidenceId);

public sealed record AppealPolicyDecision(
    bool Allowed,
    string? IssueCode,
    ContentAppealState? NextState,
    DateTime? EvidenceDueAtUtc,
    bool RequiresAudit);
