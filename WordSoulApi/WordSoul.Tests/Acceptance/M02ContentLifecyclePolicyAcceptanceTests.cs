using FluentAssertions;
using WordSoul.Application.Policies;

namespace WordSoul.Tests.Acceptance;

[Trait("Suite", "M02CrossFunctional")]
public sealed class M02ContentLifecyclePolicyAcceptanceTests
{
    private static readonly DateTime Now =
        new(2026, 9, 28, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Replacement_requires_published_high_quality_rights_cleared_target_and_admin()
    {
        var valid = Request();

        VocabularyLifecyclePolicy.Evaluate(valid, NoImpact()).Allowed.Should().BeTrue();
        VocabularyLifecyclePolicy.Evaluate(valid with { ActorIsContentAdmin = false }, NoImpact())
            .IssueCode.Should().Be("CONTENT_ADMIN_REQUIRED");
        VocabularyLifecyclePolicy.Evaluate(valid with { TargetQualityScore = 79.99m }, NoImpact())
            .IssueCode.Should().Be("SUBSTANDARD_REPLACEMENT_HEADWORD");
        VocabularyLifecyclePolicy.Evaluate(valid with { TargetRightsCleared = false }, NoImpact())
            .IssueCode.Should().Be("ASSET_RIGHTS_NOT_CLEARED");
    }

    [Fact]
    public void Five_layer_impact_blocks_live_dependencies_and_never_allows_physical_delete()
    {
        var decision = VocabularyLifecyclePolicy.Evaluate(
            Request(), new ReferenceImpactCounts(2, 4, 30, 1, 0));

        decision.Allowed.Should().BeFalse();
        decision.ImpactClassification.Should().Be(VocabularyLifecyclePolicy.Blocked);
        decision.PhysicalDeleteAllowed.Should().BeFalse();
        decision.PreserveHistory.Should().BeTrue();
        decision.RequiresAudit.Should().BeTrue();
    }

    [Fact]
    public void Merge_progress_preserves_all_attempts_and_strongest_srs_state()
    {
        var source = Progress(3, 5, 2.2, 7, 3, 70, Now.AddDays(2), Now.AddDays(-20));
        var target = Progress(8, 10, 2.7, 12, 5, 90, Now.AddDays(5), Now.AddDays(-10));

        var merged = VocabularyLifecyclePolicy.MergeProgress(source, target);

        merged.CorrectAttempt.Should().Be(11);
        merged.TotalAttempt.Should().Be(15);
        merged.EasinessFactor.Should().Be(2.7);
        merged.Interval.Should().Be(12);
        merged.Repetition.Should().Be(5);
        merged.RetentionScore.Should().Be(90);
        merged.NextReviewTime.Should().Be(Now.AddDays(2));
        merged.FirstLearnedAt.Should().Be(Now.AddDays(-20));
    }

    [Fact]
    public void Asset_replacement_creates_deterministic_revision_and_restores_audio_quality_penalty()
    {
        var request = new AssetReplacementRequest(
            LearningAssetType.Audio, "old", "new", true, "CC-BY-4.0", true,
            7, new string('a', 64), 65m, AudioWasMissing: true);

        var first = VocabularyAssetReplacementPolicy.Evaluate(request);
        var replay = VocabularyAssetReplacementPolicy.Evaluate(request);

        first.Allowed.Should().BeTrue();
        first.NewRevision.Should().Be(8);
        first.NewQualityScore.Should().Be(90m);
        first.NewRevisionDigest.Should().Be(replay.NewRevisionDigest);
        first.NewRevisionDigest.Should().HaveLength(64);
        first.PinExistingSessions.Should().BeTrue();
        first.IncrementNewAssetRefCount.Should().BeTrue();
        first.DecrementOldAssetRefCount.Should().BeTrue();
    }

    [Theory]
    [InlineData(false, "CC-BY-4.0")]
    [InlineData(true, null)]
    [InlineData(true, "")]
    public void Asset_replacement_fails_closed_without_complete_rights(
        bool rightsCleared, string? license)
    {
        var decision = VocabularyAssetReplacementPolicy.Evaluate(
            new AssetReplacementRequest(
                LearningAssetType.Image, "old", "new", rightsCleared, license, true,
                1, "digest", 85m, AudioWasMissing: false));

        decision.Allowed.Should().BeFalse();
        decision.IssueCode.Should().Be("ASSET_RIGHTS_NOT_CLEARED");
        decision.IncrementNewAssetRefCount.Should().BeFalse();
    }

    [Theory]
    [InlineData(VocabularySetLifecycleStatus.Published, true, true)]
    [InlineData(VocabularySetLifecycleStatus.Unpublished, false, false)]
    [InlineData(VocabularySetLifecycleStatus.Archived, false, false)]
    public void Active_session_stays_pinned_while_new_session_and_reward_follow_current_status(
        VocabularySetLifecycleStatus status, bool newSessionAllowed, bool rewardAllowed)
    {
        var decision = ActiveSetChangeImpactPolicy.Evaluate(
            new ActiveSetChangeRequest("pinned-old", "current-new", status));

        decision.ExistingSessionUsesPinnedRevision.Should().BeTrue();
        decision.ExistingSessionRevisionDigest.Should().Be("pinned-old");
        decision.CompletionAllowed.Should().BeTrue();
        decision.NewSessionAllowed.Should().Be(newSessionAllowed);
        decision.RewardAllowed.Should().Be(rewardAllowed);
        decision.PreserveVocabularyProgress.Should().BeTrue();
        decision.InvalidateLessonPayload.Should().BeTrue();
        decision.PublishSetMutatedEvent.Should().BeTrue();
    }

    [Fact]
    public void Appeal_submission_enforces_window_single_appeal_reason_and_rights_evidence()
    {
        var valid = Submission();

        ContentDecisionAppealPolicy.ValidateSubmission(valid).NextState
            .Should().Be(ContentAppealState.Submitted);
        ContentDecisionAppealPolicy.ValidateSubmission(
                valid with { SubmittedAtUtc = Now.AddDays(15) }).IssueCode
            .Should().Be("APPEAL_WINDOW_EXPIRED_14D");
        ContentDecisionAppealPolicy.ValidateSubmission(
                valid with { ExistingAppealForVersion = true }).IssueCode
            .Should().Be("MAX_APPEALS_PER_VERSION_REACHED");
        ContentDecisionAppealPolicy.ValidateSubmission(
                valid with { RightsEvidenceId = null }).IssueCode
            .Should().Be("RIGHTS_EVIDENCE_REQUIRED_REL04");
    }

    [Fact]
    public void Appeal_requires_independent_privileged_reviewer_and_auditable_terminal_transition()
    {
        ContentDecisionAppealPolicy.AssignReviewer(
                ContentAppealState.Submitted, originalModeratorId: 7, reviewerId: 7)
            .IssueCode.Should().Be("INDEPENDENT_REVIEWER_REQUIRED");

        var assigned = ContentDecisionAppealPolicy.AssignReviewer(
            ContentAppealState.Submitted, originalModeratorId: 7, reviewerId: 8);
        var resolved = ContentDecisionAppealPolicy.Decide(
            assigned.NextState!.Value, reviewerIsPrivileged: true,
            originalModeratorId: 7, reviewerId: 8,
            reviewerNotes: "Evidence was independently verified.",
            AppealResolution.Approve, Now);

        resolved.Allowed.Should().BeTrue();
        resolved.NextState.Should().Be(ContentAppealState.AppealApproved);
        resolved.RequiresAudit.Should().BeTrue();
    }

    [Fact]
    public void Evidence_request_has_seven_day_deadline_and_cannot_bypass_terminal_state()
    {
        var requested = ContentDecisionAppealPolicy.Decide(
            ContentAppealState.UnderReview, true, 7, 8,
            "More licensing evidence is required.",
            AppealResolution.RequestEvidence, Now);
        var replayAfterTerminal = ContentDecisionAppealPolicy.Decide(
            ContentAppealState.AppealRejected, true, 7, 8,
            "Attempting to decide a terminal appeal.",
            AppealResolution.Approve, Now);

        requested.NextState.Should().Be(ContentAppealState.EvidenceRequested);
        requested.EvidenceDueAtUtc.Should().Be(Now.AddDays(7));
        replayAfterTerminal.IssueCode.Should().Be("INVALID_APPEAL_TRANSITION");
        ContentDecisionAppealPolicy.Decide(
                ContentAppealState.EvidenceRequested, true, 7, 8,
                "Trying to extend the evidence deadline.",
                AppealResolution.RequestEvidence, Now.AddDays(1)).IssueCode
            .Should().Be("EVIDENCE_ALREADY_REQUESTED");
    }

    [Fact]
    public void Reward_addition_rejects_duplicate_inactive_invalid_weight_and_missing_confirmation()
    {
        SetRewardConfigurationMutationPolicy.ValidateAddition(
                true, false, [], 7, true, 0.25)
            .Should().Be(SetRewardConfigurationMutationPolicy.HighImpactConfirmationRequired);
        SetRewardConfigurationMutationPolicy.ValidateAddition(
                true, true, [7], 7, true, 0.25)
            .Should().Be("DUPLICATE_OR_INVALID_PET");
        SetRewardConfigurationMutationPolicy.ValidateAddition(
                true, true, [], 7, false, 0.25)
            .Should().Be("PET_INACTIVE_OR_MISSING");
        SetRewardConfigurationMutationPolicy.ValidateAddition(
                true, true, [], 7, true, 0)
            .Should().Be("WEIGHT_OUT_OF_RANGE");
    }

    [Theory]
    [InlineData(0.25, 0.375, false, null)]
    [InlineData(0.25, 0.38, false, "HIGH_IMPACT_CONFIRMATION_REQUIRED")]
    [InlineData(0.25, 0.38, true, null)]
    public void Reward_update_requires_confirmation_only_above_fifty_percent(
        double current, double next, bool confirmed, string? issueCode)
    {
        SetRewardConfigurationMutationPolicy.ValidateUpdate(current, next, confirmed)
            .Should().Be(issueCode);
    }

    [Fact]
    public void Reward_removal_is_always_high_impact()
    {
        SetRewardConfigurationMutationPolicy.ValidateRemoval(false)
            .Should().Be(SetRewardConfigurationMutationPolicy.HighImpactConfirmationRequired);
        SetRewardConfigurationMutationPolicy.ValidateRemoval(true).Should().BeNull();
    }

    private static VocabularyLifecycleRequest Request() =>
        new(10, 20, true, true, 90m, true);

    private static ReferenceImpactCounts NoImpact() => new(0, 0, 0, 0, 0);

    private static VocabularyProgressSnapshot Progress(
        int correct, int total, double ease, int interval, int repetition,
        decimal retention, DateTime nextReview, DateTime firstLearned) =>
        new(correct, total, ease, interval, repetition, retention,
            nextReview, firstLearned, null);

    private static AppealSubmission Submission() => new(
        ActorIsContentOwner: true,
        DecisionAtUtc: Now,
        SubmittedAtUtc: Now.AddDays(5),
        ExistingAppealForVersion: false,
        Reason: "The licensed source and ownership evidence are attached.",
        IsCopyrightDecision: true,
        RightsEvidenceId: "rights-ledger-42");
}
