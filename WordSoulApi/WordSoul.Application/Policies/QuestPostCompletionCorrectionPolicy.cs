namespace WordSoul.Application.Policies;

public enum QuestCorrectionCause
{
    ConfirmedTechnicalError,
    ConfirmedAbuse
}

public enum QuestCorrectionRewardAction
{
    PreserveEntitlement,
    BlockUnclaimedEntitlement,
    RequestM06Reconciliation
}

public sealed record QuestPostCompletionCorrectionInput(
    Guid CorrectionId,
    int UserDailyQuestId,
    bool IsCompleted,
    bool IsClaimed,
    int RequestedByUserId,
    int ApprovedByUserId,
    bool ApproverHasPermission,
    QuestCorrectionCause Cause,
    string EvidenceReference,
    string Reason,
    DateTime RequestedAtUtc,
    DateTime ApprovedAtUtc);

public sealed record QuestPostCompletionCorrectionDecision(
    Guid CorrectionId,
    int UserDailyQuestId,
    QuestCorrectionCause Cause,
    QuestCorrectionRewardAction RewardAction,
    bool PreserveOriginalCompletionRecord,
    bool RequiresM06CompensationRequest,
    string ReconciliationState,
    string PolicyVersion,
    DateTime ApprovedAtUtc);

public static class QuestPostCompletionCorrectionPolicy
{
    public const string Version = "M07-POST-COMPLETION-CORRECTION-1.0";

    public static QuestPostCompletionCorrectionDecision Approve(QuestPostCompletionCorrectionInput input)
    {
        Validate(input);

        var rewardAction = input.Cause switch
        {
            QuestCorrectionCause.ConfirmedTechnicalError => QuestCorrectionRewardAction.PreserveEntitlement,
            QuestCorrectionCause.ConfirmedAbuse when input.IsClaimed =>
                QuestCorrectionRewardAction.RequestM06Reconciliation,
            QuestCorrectionCause.ConfirmedAbuse => QuestCorrectionRewardAction.BlockUnclaimedEntitlement,
            _ => throw new ArgumentOutOfRangeException(nameof(input), "Unsupported correction cause.")
        };

        return new QuestPostCompletionCorrectionDecision(
            input.CorrectionId,
            input.UserDailyQuestId,
            input.Cause,
            rewardAction,
            PreserveOriginalCompletionRecord: true,
            RequiresM06CompensationRequest:
                rewardAction == QuestCorrectionRewardAction.RequestM06Reconciliation,
            ReconciliationState: rewardAction == QuestCorrectionRewardAction.RequestM06Reconciliation
                ? "PENDING_M06_REVIEW"
                : "NOT_REQUIRED",
            Version,
            input.ApprovedAtUtc);
    }

    private static void Validate(QuestPostCompletionCorrectionInput input)
    {
        if (input.CorrectionId == Guid.Empty)
            throw new ArgumentException("Correction ID is required.", nameof(input));
        if (input.UserDailyQuestId <= 0)
            throw new ArgumentOutOfRangeException(nameof(input), "User quest ID must be positive.");
        if (!input.IsCompleted)
            throw new InvalidOperationException("Only completed quests use the post-completion correction flow.");
        if (input.RequestedByUserId <= 0 || input.ApprovedByUserId <= 0)
            throw new ArgumentException("Requester and approver identities are required.", nameof(input));
        if (!input.ApproverHasPermission)
            throw new UnauthorizedAccessException("Actor is not permitted to approve quest corrections.");
        if (input.RequestedByUserId == input.ApprovedByUserId)
            throw new InvalidOperationException("Requester cannot approve the same correction.");
        if (string.IsNullOrWhiteSpace(input.EvidenceReference) || input.EvidenceReference.Length > 200)
            throw new ArgumentException("A bounded evidence reference is required.", nameof(input));
        if (string.IsNullOrWhiteSpace(input.Reason) || input.Reason.Length > 500)
            throw new ArgumentException("A bounded correction reason is required.", nameof(input));
        if (input.RequestedAtUtc.Kind != DateTimeKind.Utc || input.ApprovedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Correction timestamps must be UTC.", nameof(input));
        if (input.ApprovedAtUtc < input.RequestedAtUtc)
            throw new ArgumentException("Approval cannot precede the request.", nameof(input));
    }
}
